using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MoImport.Models;

namespace MoImport.Services
{
    public sealed class WipFixedDefaults
    {
        public string SnStProp { get; set; } = "CA$SG";

        public string Lot { get; set; } = "A";

        public string InvLocId { get; set; } = "A1";

        public string Status { get; set; } = "0";

        public static WipFixedDefaults LoadFromConfig()
        {
            return new WipFixedDefaults
            {
                SnStProp = ReadOrDefault("DefaultSnStProp", "CA$SG"),
                Lot = ReadOrDefault("DefaultLot", "A"),
                InvLocId = ReadOrDefault("DefaultInvLocId", "A1"),
                Status = ReadOrDefault("DefaultStatus", "0")
            };
        }

        private static string ReadOrDefault(string key, string fallback)
        {
            string value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }

    public sealed class PrecheckResult
    {
        public bool IsSuccess => Issues.Count == 0 && PreviewRows.Count > 0 && MoRecord != null && Route != null;

        public string NormalizedMoNo { get; set; }

        public MoRouteMetadata Route { get; set; }

        public MoMasterRecord MoRecord { get; set; }

        public string FilePath { get; set; }

        public string ResolvedSheetName { get; set; }

        public List<WipImportRow> PreviewRows { get; } = new List<WipImportRow>();

        public List<ValidationIssue> Issues { get; } = new List<ValidationIssue>();

        public DataTable ImportDataTable { get; set; }
    }

    public sealed class MoImportService
    {
        private readonly SnFileParser _fileParser;
        private readonly IWipRepository _repository;
        private readonly AppLogger _logger;
        private readonly WipFixedDefaults _defaults;

        public MoImportService(
            SnFileParser fileParser,
            IWipRepository repository,
            AppLogger logger,
            WipFixedDefaults defaults = null)
        {
            _fileParser = fileParser ?? throw new ArgumentNullException(nameof(fileParser));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger ?? new AppLogger();
            _defaults = defaults ?? WipFixedDefaults.LoadFromConfig();
        }

        public string GetConfiguredServerDisplay()
        {
            return _repository.GetConfiguredServerDisplay();
        }

        public FileInspectionResult InspectFile(string filePath)
        {
            return _fileParser.InspectFile(filePath);
        }

        public async Task<PrecheckResult> RunPrecheckAsync(
            string rawMoNo,
            string filePath,
            string selectedSheetName,
            IProgress<string> progress,
            CancellationToken ct)
        {
            var result = new PrecheckResult
            {
                FilePath = filePath
            };

            // 階段 1：輸入參數檢核
            ValidateInputParameters(rawMoNo, filePath, out string normalizedMo, out MoRouteMetadata route, result.Issues);
            result.NormalizedMoNo = normalizedMo;
            result.Route = route;

            if (result.Issues.Count > 0)
            {
                AssignIssueIndexes(result.Issues);
                return result;
            }

            // 階段 2：檔案解析
            progress?.Report("正在解析檔案...");
            SnFileParseResult parseResult = await Task.Run(() => _fileParser.ParseFile(filePath, selectedSheetName), ct).ConfigureAwait(false);
            result.ResolvedSheetName = parseResult.ResolvedSheetName;

            if (!parseResult.IsSuccess)
            {
                result.Issues.Add(parseResult.Error);
                AssignIssueIndexes(result.Issues);
                return result;
            }

            // 階段 3：序號明細全量掃描（不中斷）
            progress?.Report(string.Format("正在檢查序號格式與檔案內重複項（共 {0} 筆）...", parseResult.Items.Count));
            List<ParsedSnItem> validItems = ValidateSnItems(route, normalizedMo, parseResult.Items, result.Issues);

            // 階段 4：查詢工令主檔
            progress?.Report("正在查詢工令主檔...");
            try
            {
                IReadOnlyList<MoMasterRecord> moRecords = await _repository.QueryMoRecordsAsync(route, normalizedMo, ct).ConfigureAwait(false);
                result.MoRecord = SelectAndValidateMoMaster(route, normalizedMo, moRecords, result.Issues);
            }
            catch (WipDatabaseException ex)
            {
                result.Issues.Add(new ValidationIssue(null, normalizedMo, "資料庫查詢", ex.FriendlyMessage));
                AssignIssueIndexes(result.Issues);
                return result;
            }

            // 階段 5：檢查所屬 WIP 表是否已存在重複序號（對所有格式合法的序號進行查重）
            if (validItems.Count > 0)
            {
                progress?.Report(string.Format("正在檢查 WIP 重複序號 (0/{0})...", validItems.Count));
                try
                {
                    List<string> snList = validItems.Select(x => x.SnNo).ToList();
                    IReadOnlyDictionary<string, ExistingWipRecord> existingMap =
                        await _repository.FindExistingWipSnAsync(route, snList, progress, ct).ConfigureAwait(false);

                    foreach (ParsedSnItem item in validItems)
                    {
                        if (existingMap.TryGetValue(item.SnNo, out ExistingWipRecord exist))
                        {
                            result.Issues.Add(new ValidationIssue(
                                item.LineNumber,
                                item.SnNo,
                                "WIP 重複",
                                string.Format("【WIP 已存在此序號】序號「{0}」已存在於 {1}（目前所屬工令：{2}，站位：{3}），禁止重複匯入。",
                                    item.SnNo,
                                    route.WipTableFullName,
                                    exist.MoNo,
                                    exist.SnStProp)));
                        }
                    }
                }
                catch (WipDatabaseException ex)
                {
                    result.Issues.Add(new ValidationIssue(null, route.WipTableFullName, "資料庫查詢", ex.FriendlyMessage));
                    AssignIssueIndexes(result.Issues);
                    return result;
                }
            }

            AssignIssueIndexes(result.Issues);

            // 若完全無誤，組裝預覽清單與 11 欄 DataTable
            if (result.Issues.Count == 0 && result.MoRecord != null)
            {
                DateTime scanDatetime = result.MoRecord.KeyinDate.Value;
                for (int i = 0; i < validItems.Count; i++)
                {
                    ParsedSnItem item = validItems[i];
                    result.PreviewRows.Add(new WipImportRow
                    {
                        RowIndex = i + 1,
                        SourceLineNumber = item.LineNumber,
                        SnStProp = _defaults.SnStProp,
                        RouteFrom = null,
                        SnNo = item.SnNo,
                        Model = result.MoRecord.Model,
                        MoNo = result.MoRecord.MoNo,
                        Lot = _defaults.Lot,
                        IntputDatetime = null,
                        ScanDatetime = scanDatetime,
                        InvLocId = _defaults.InvLocId,
                        Status = _defaults.Status,
                        Pn = result.MoRecord.FicSku
                    });
                }

                result.ImportDataTable = BuildWipDataTable(result.PreviewRows);
            }

            _logger.Info(string.Format(
                "預檢完成：工令={0}, 目標表={1}, 檔案={2}, 合法序號={3}, 錯誤數={4}",
                normalizedMo,
                route.WipTableFullName,
                filePath,
                validItems.Count,
                result.Issues.Count));

            return result;
        }

        public async Task<int> ExecuteImportAsync(PrecheckResult precheck, CancellationToken ct)
        {
            if (precheck == null || !precheck.IsSuccess || precheck.ImportDataTable == null)
            {
                throw new InvalidOperationException("預檢未通過或已失效，無法執行匯入。");
            }

            _logger.Info(string.Format(
                "開始匯入 WIP：目標表={0}, 工令={1}, 機種={2}, 料號={3}, 筆數={4}",
                precheck.Route.WipTableFullName,
                precheck.MoRecord.MoNo,
                precheck.MoRecord.Model,
                precheck.MoRecord.FicSku,
                precheck.ImportDataTable.Rows.Count));

            int inserted = await _repository.BulkInsertWipAsync(precheck.Route, precheck.ImportDataTable, ct).ConfigureAwait(false);

            _logger.Info(string.Format(
                "匯入 WIP 成功：目標表={0}, 工令={1}, 實際寫入={2} 筆",
                precheck.Route.WipTableFullName,
                precheck.MoRecord.MoNo,
                inserted));

            return inserted;
        }

        public static void ValidateInputParameters(
            string rawMoNo,
            string filePath,
            out string normalizedMo,
            out MoRouteMetadata route,
            List<ValidationIssue> issues)
        {
            normalizedMo = MoRouteResolver.NormalizeMoNo(rawMoNo);
            route = null;

            if (string.IsNullOrEmpty(normalizedMo))
            {
                issues.Add(new ValidationIssue(
                    null,
                    string.Empty,
                    "輸入參數",
                    "【工令未輸入】請先輸入虛擬工令號碼（A 開頭對應 SMT，B 開頭對應 MI）。"));
            }
            else
            {
                if (!MoRouteResolver.TryResolve(normalizedMo, out route))
                {
                    issues.Add(new ValidationIssue(
                        null,
                        normalizedMo,
                        "輸入參數",
                        string.Format("【工令前綴錯誤】目前輸入「{0}」，工令必須以 A（SMT 工令）或 B（MI 工令）開頭。", normalizedMo)));
                }

                if (normalizedMo.Length > 10)
                {
                    issues.Add(new ValidationIssue(
                        null,
                        normalizedMo,
                        "輸入參數",
                        string.Format("【工令長度超限】目前輸入「{0}」共 {1} 碼，超過資料庫 mo_no 欄位上限（10 碼），請檢查是否輸入有誤。",
                            normalizedMo,
                            normalizedMo.Length)));
                }

                if (!IsAsciiPrintableWithoutWhitespace(normalizedMo))
                {
                    issues.Add(new ValidationIssue(
                        null,
                        normalizedMo,
                        "輸入參數",
                        string.Format("【工令格式異常】工令「{0}」內部包含空白或非法字元，請重新確認。", normalizedMo)));
                }
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                issues.Add(new ValidationIssue(
                    null,
                    string.Empty,
                    "輸入參數",
                    "【未選擇檔案】請先點擊「瀏覽檔案...」或拖曳序號檔案至視窗中。"));
            }
        }

        public static List<ParsedSnItem> ValidateSnItems(
            MoRouteMetadata route,
            string normalizedMo,
            IReadOnlyList<ParsedSnItem> parsedItems,
            List<ValidationIssue> issues)
        {
            var validItems = new List<ParsedSnItem>(parsedItems.Count);
            var seenLines = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (ParsedSnItem item in parsedItems)
            {
                if (item.IsBlankLine)
                {
                    issues.Add(new ValidationIssue(
                        item.LineNumber,
                        "(空白列)",
                        "中間空白列",
                        string.Format("【中間空白列】第 {0} 行為空白列，請檢查是否漏填序號或移除多餘空白列。", item.LineNumber)));
                    continue;
                }

                bool hasItemError = false;
                string sn = item.SnNo;

                if (!IsAsciiPrintableWithoutWhitespace(sn))
                {
                    issues.Add(new ValidationIssue(
                        item.LineNumber,
                        sn,
                        "序號格式",
                        string.Format("【序號字元異常】「{0}」包含空白、全形/中文字元或不可見控制字元，請修正。", sn)));
                    hasItemError = true;
                }

                if (sn.Length > route.MaxSnLength)
                {
                    issues.Add(new ValidationIssue(
                        item.LineNumber,
                        sn,
                        "序號長度",
                        string.Format("【序號長度超限】「{0}」長度為 {1} 碼，超過目標表 {2}..WIP.sn_no 上限（{3} 碼）。",
                            sn,
                            sn.Length,
                            route.DatabaseName,
                            route.MaxSnLength)));
                    hasItemError = true;
                }

                if (string.Equals(sn, normalizedMo, StringComparison.OrdinalIgnoreCase))
                {
                    issues.Add(new ValidationIssue(
                        item.LineNumber,
                        sn,
                        "疑似誤填工令",
                        string.Format("【疑似誤填工令號】第 {0} 行內容「{1}」與輸入的工令號碼完全相同，請確認是否填錯資料。",
                            item.LineNumber,
                            sn)));
                    hasItemError = true;
                }

                if (seenLines.TryGetValue(sn, out int firstLine))
                {
                    issues.Add(new ValidationIssue(
                        item.LineNumber,
                        sn,
                        "檔案內重複",
                        string.Format("【檔案內序號重複】序號「{0}」與本檔案第 {1} 行重複（資料庫不區分大小寫），請移除重複項。",
                            sn,
                            firstLine)));
                    hasItemError = true;
                }
                else
                {
                    seenLines[sn] = item.LineNumber;
                }

                if (!hasItemError)
                {
                    validItems.Add(item);
                }
            }

            return validItems;
        }

        public static MoMasterRecord SelectAndValidateMoMaster(
            MoRouteMetadata route,
            string moNo,
            IReadOnlyList<MoMasterRecord> records,
            List<ValidationIssue> issues)
        {
            if (records == null || records.Count == 0)
            {
                issues.Add(new ValidationIssue(
                    null,
                    moNo,
                    "工令主檔",
                    string.Format("【工令不存在】在 {0} 中查無工令「{1}」，請核對工令號碼是否輸入正確，或確認生管是否已建立該工令。",
                        route.MoTableFullName,
                        moNo)));
                return null;
            }

            MoMasterRecord selected;
            if (records.Count == 1)
            {
                selected = records[0];
            }
            else
            {
                MoMasterRecord baseline = records[0];
                bool hasConflict = records.Any(r =>
                    !string.Equals(r.Model ?? string.Empty, baseline.Model ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                    || !string.Equals(r.FicSku ?? string.Empty, baseline.FicSku ?? string.Empty, StringComparison.OrdinalIgnoreCase));

                if (hasConflict)
                {
                    issues.Add(new ValidationIssue(
                        null,
                        moNo,
                        "工令主檔",
                        string.Format("【工令主檔歧義】工令「{0}」在 {1} 存在多筆不同機種或料號的記錄，無法自動判斷，請聯繫相關人員核實。",
                            moNo,
                            route.MoTableFullName)));
                    return null;
                }

                List<MoMasterRecord> lotARecords = records
                    .Where(r => string.Equals(r.Lot, "A", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                selected = lotARecords.Count == 1 ? lotARecords[0] : baseline;
            }

            bool hasMasterError = false;

            if (string.IsNullOrWhiteSpace(selected.Model))
            {
                issues.Add(new ValidationIssue(
                    null,
                    moNo,
                    "工令主檔",
                    string.Format("【工令資料缺失】工令「{0}」在 {1} 中的機種（model）為空，無法匯入。",
                        moNo,
                        route.MoTableFullName)));
                hasMasterError = true;
            }
            else if (selected.Model.Length > route.MaxModelLength)
            {
                issues.Add(new ValidationIssue(
                    null,
                    selected.Model,
                    "工令主檔",
                    string.Format("【工令機種超長】工令「{0}」的機種「{1}」（{2} 碼）超過 {3}..WIP.model 欄位上限（{4} 碼）。",
                        moNo,
                        selected.Model,
                        selected.Model.Length,
                        route.DatabaseName,
                        route.MaxModelLength)));
                hasMasterError = true;
            }

            if (!selected.KeyinDate.HasValue)
            {
                issues.Add(new ValidationIssue(
                    null,
                    moNo,
                    "工令主檔",
                    string.Format("【工令資料缺失】工令「{0}」在 {1} 中的建單時間（Keyin_Date）為空，無法產生 scan_datetime，請先補全工令資料。",
                        moNo,
                        route.MoTableFullName)));
                hasMasterError = true;
            }

            if (string.IsNullOrWhiteSpace(selected.FicSku))
            {
                issues.Add(new ValidationIssue(
                    null,
                    moNo,
                    "工令主檔",
                    string.Format("【工令資料缺失】工令「{0}」在 {1} 中的料號（FIC_Sku）為空，無法寫入 WIP.pn，請先補全工令資料。",
                        moNo,
                        route.MoTableFullName)));
                hasMasterError = true;
            }
            else if (selected.FicSku.Length > route.MaxPnLength)
            {
                issues.Add(new ValidationIssue(
                    null,
                    selected.FicSku,
                    "工令主檔",
                    string.Format("【工令料號超長】工令「{0}」的料號「{1}」（{2} 碼）超過 {3}..WIP.pn 欄位上限（{4} 碼）。",
                        moNo,
                        selected.FicSku,
                        selected.FicSku.Length,
                        route.DatabaseName,
                        route.MaxPnLength)));
                hasMasterError = true;
            }

            return hasMasterError ? null : selected;
        }

        public static DataTable BuildWipDataTable(IReadOnlyList<WipImportRow> rows)
        {
            var table = new DataTable("WIP");
            table.Columns.Add("sn_st_prop", typeof(string));
            table.Columns.Add("routefrom", typeof(string));
            table.Columns.Add("sn_no", typeof(string));
            table.Columns.Add("model", typeof(string));
            table.Columns.Add("mo_no", typeof(string));
            table.Columns.Add("Lot", typeof(string));
            table.Columns.Add("intput_datetime", typeof(DateTime));
            table.Columns.Add("scan_datetime", typeof(DateTime));
            table.Columns.Add("inv_loc_id", typeof(string));
            table.Columns.Add("status", typeof(string));
            table.Columns.Add("pn", typeof(string));

            foreach (WipImportRow row in rows)
            {
                DataRow dr = table.NewRow();
                dr["sn_st_prop"] = row.SnStProp;
                dr["routefrom"] = row.RouteFrom == null ? (object)DBNull.Value : row.RouteFrom;
                dr["sn_no"] = row.SnNo;
                dr["model"] = row.Model;
                dr["mo_no"] = row.MoNo;
                dr["Lot"] = row.Lot;
                dr["intput_datetime"] = row.IntputDatetime.HasValue ? (object)row.IntputDatetime.Value : DBNull.Value;
                dr["scan_datetime"] = row.ScanDatetime;
                dr["inv_loc_id"] = row.InvLocId;
                dr["status"] = row.Status;
                dr["pn"] = row.Pn;
                table.Rows.Add(dr);
            }

            return table;
        }

        public static bool IsAsciiPrintableWithoutWhitespace(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (ch < 0x21 || ch > 0x7E)
                {
                    return false;
                }
            }

            return true;
        }

        private static void AssignIssueIndexes(List<ValidationIssue> issues)
        {
            for (int i = 0; i < issues.Count; i++)
            {
                issues[i].Index = i + 1;
            }
        }
    }
}
