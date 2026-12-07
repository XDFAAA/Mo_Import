using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MoImport.Models;

namespace MoImport.Services
{
    public sealed class ExistingWipRecord
    {
        public string SnNo { get; set; }

        public string MoNo { get; set; }

        public string SnStProp { get; set; }
    }

    public sealed class WipDatabaseException : Exception
    {
        public WipDatabaseException(string friendlyMessage, int? sqlErrorNumber = null, Exception innerException = null)
            : base(friendlyMessage, innerException)
        {
            FriendlyMessage = friendlyMessage;
            SqlErrorNumber = sqlErrorNumber;
        }

        public string FriendlyMessage { get; }

        public int? SqlErrorNumber { get; }
    }

    public interface IWipRepository
    {
        string GetConfiguredServerDisplay();

        Task<IReadOnlyList<MoMasterRecord>> QueryMoRecordsAsync(MoRouteMetadata route, string moNo, CancellationToken ct);

        Task<IReadOnlyDictionary<string, ExistingWipRecord>> FindExistingWipSnAsync(
            MoRouteMetadata route,
            IReadOnlyList<string> snList,
            IProgress<string> progress,
            CancellationToken ct);

        Task<int> BulkInsertWipAsync(MoRouteMetadata route, DataTable dataTable, CancellationToken ct);
    }

    public sealed class WipRepository : IWipRepository
    {
        private readonly AppLogger _logger;
        private readonly int _duplicateCheckBatchSize;
        private readonly int _bulkCopyBatchSize;
        private readonly int _bulkCopyTimeoutSeconds;

        public WipRepository(AppLogger logger)
        {
            _logger = logger ?? new AppLogger();
            _duplicateCheckBatchSize = ReadPositiveIntSetting("WipDuplicateCheckBatchSize", 500);
            _bulkCopyBatchSize = ReadPositiveIntSetting("BulkCopyBatchSize", 2000);
            _bulkCopyTimeoutSeconds = ReadPositiveIntSetting("BulkCopyTimeoutSeconds", 60);
        }

        public string GetConfiguredServerDisplay()
        {
            try
            {
                string connStr = GetConnectionString(MoRouteMetadata.Smt);
                var builder = new SqlConnectionStringBuilder(connStr);
                return string.IsNullOrWhiteSpace(builder.DataSource) ? "未設定" : builder.DataSource;
            }
            catch
            {
                return "未設定";
            }
        }

        public async Task<IReadOnlyList<MoMasterRecord>> QueryMoRecordsAsync(
            MoRouteMetadata route,
            string moNo,
            CancellationToken ct)
        {
            string connStr = GetConnectionString(route);
            string server = ExtractServerName(connStr);

            try
            {
                var results = new List<MoMasterRecord>();
                using (var conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync(ct).ConfigureAwait(false);
                    using (var cmd = new SqlCommand(
                        "SELECT mo_no, lot, model, Keyin_Date, FIC_Sku FROM dbo.MO WHERE mo_no = @mo_no",
                        conn))
                    {
                        cmd.CommandTimeout = 15;
                        cmd.Parameters.Add("@mo_no", SqlDbType.VarChar, 20).Value = moNo;

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                        {
                            while (await reader.ReadAsync(ct).ConfigureAwait(false))
                            {
                                results.Add(new MoMasterRecord
                                {
                                    MoNo = reader.IsDBNull(0) ? null : reader.GetString(0).Trim(),
                                    Lot = reader.IsDBNull(1) ? null : reader.GetString(1).Trim(),
                                    Model = reader.IsDBNull(2) ? null : reader.GetString(2).Trim(),
                                    KeyinDate = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3),
                                    FicSku = reader.IsDBNull(4) ? null : reader.GetString(4).Trim()
                                });
                            }
                        }
                    }
                }

                return results;
            }
            catch (SqlException ex)
            {
                _logger.Error("查詢 MO 主檔失敗：" + route.MoTableFullName + " / " + moNo, ex);
                throw TranslateReadSqlException(ex, server, route.DatabaseName);
            }
        }

        public async Task<IReadOnlyDictionary<string, ExistingWipRecord>> FindExistingWipSnAsync(
            MoRouteMetadata route,
            IReadOnlyList<string> snList,
            IProgress<string> progress,
            CancellationToken ct)
        {
            var existing = new Dictionary<string, ExistingWipRecord>(StringComparer.OrdinalIgnoreCase);
            if (snList == null || snList.Count == 0)
            {
                return existing;
            }

            string connStr = GetConnectionString(route);
            string server = ExtractServerName(connStr);

            try
            {
                using (var conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync(ct).ConfigureAwait(false);

                    int total = snList.Count;
                    int processed = 0;

                    for (int offset = 0; offset < total; offset += _duplicateCheckBatchSize)
                    {
                        ct.ThrowIfCancellationRequested();
                        int count = Math.Min(_duplicateCheckBatchSize, total - offset);

                        using (var cmd = new SqlCommand())
                        {
                            cmd.Connection = conn;
                            cmd.CommandTimeout = 30;

                            var sb = new StringBuilder("SELECT sn_no, mo_no, sn_st_prop FROM dbo.WIP WHERE sn_no IN (");
                            for (int i = 0; i < count; i++)
                            {
                                if (i > 0)
                                {
                                    sb.Append(',');
                                }

                                string paramName = "@p" + i;
                                sb.Append(paramName);
                                cmd.Parameters.Add(paramName, SqlDbType.VarChar, route.MaxSnLength).Value = snList[offset + i];
                            }

                            sb.Append(')');
                            cmd.CommandText = sb.ToString();

                            using (SqlDataReader reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
                            {
                                while (await reader.ReadAsync(ct).ConfigureAwait(false))
                                {
                                    string sn = reader.IsDBNull(0) ? string.Empty : reader.GetString(0).Trim();
                                    if (!string.IsNullOrEmpty(sn) && !existing.ContainsKey(sn))
                                    {
                                        existing[sn] = new ExistingWipRecord
                                        {
                                            SnNo = sn,
                                            MoNo = reader.IsDBNull(1) ? "(空)" : reader.GetString(1).Trim(),
                                            SnStProp = reader.IsDBNull(2) ? "(空)" : reader.GetString(2).Trim()
                                        };
                                    }
                                }
                            }
                        }

                        processed += count;
                        progress?.Report(string.Format("正在檢查 WIP 重複序號 ({0}/{1})...", processed, total));
                    }
                }

                return existing;
            }
            catch (SqlException ex)
            {
                _logger.Error("檢查 WIP 重複序號失敗：" + route.WipTableFullName, ex);
                throw TranslateReadSqlException(ex, server, route.DatabaseName);
            }
        }

        public async Task<int> BulkInsertWipAsync(MoRouteMetadata route, DataTable dataTable, CancellationToken ct)
        {
            if (dataTable == null || dataTable.Rows.Count == 0)
            {
                return 0;
            }

            string connStr = GetConnectionString(route);
            string server = ExtractServerName(connStr);

            using (var conn = new SqlConnection(connStr))
            {
                try
                {
                    await conn.OpenAsync(ct).ConfigureAwait(false);
                }
                catch (SqlException ex)
                {
                    _logger.Error("開啟寫入連線失敗：" + route.WipTableFullName, ex);
                    throw TranslateReadSqlException(ex, server, route.DatabaseName);
                }

                using (SqlTransaction tran = conn.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        using (var bulkCopy = new SqlBulkCopy(conn, SqlBulkCopyOptions.CheckConstraints, tran))
                        {
                            bulkCopy.DestinationTableName = "dbo.WIP";
                            bulkCopy.BatchSize = _bulkCopyBatchSize;
                            bulkCopy.BulkCopyTimeout = _bulkCopyTimeoutSeconds;

                            // 嚴格對照實庫 11 欄大小寫名稱映射
                            bulkCopy.ColumnMappings.Add("sn_st_prop", "sn_st_prop");
                            bulkCopy.ColumnMappings.Add("routefrom", "routefrom");
                            bulkCopy.ColumnMappings.Add("sn_no", "sn_no");
                            bulkCopy.ColumnMappings.Add("model", "model");
                            bulkCopy.ColumnMappings.Add("mo_no", "mo_no");
                            bulkCopy.ColumnMappings.Add("Lot", "Lot");
                            bulkCopy.ColumnMappings.Add("intput_datetime", "intput_datetime");
                            bulkCopy.ColumnMappings.Add("scan_datetime", "scan_datetime");
                            bulkCopy.ColumnMappings.Add("inv_loc_id", "inv_loc_id");
                            bulkCopy.ColumnMappings.Add("status", "status");
                            bulkCopy.ColumnMappings.Add("pn", "pn");

                            await bulkCopy.WriteToServerAsync(dataTable, ct).ConfigureAwait(false);
                        }

                        // 同一交易內核對實際寫入筆數，完全一致才 Commit
                        int verifiedCount = await CountInsertedRowsInTransactionAsync(conn, tran, route, dataTable, ct).ConfigureAwait(false);
                        if (verifiedCount != dataTable.Rows.Count)
                        {
                            SafeRollback(tran);
                            string mismatchMsg = string.Format(
                                "【匯入筆數核對不一致（已安全回滾）】預期寫入 {0} 筆，但交易內核對僅存在 {1} 筆，本次資料已全數回滾（0 筆寫入）。",
                                dataTable.Rows.Count,
                                verifiedCount);
                            _logger.Error(mismatchMsg);
                            throw new WipDatabaseException(mismatchMsg);
                        }

                        tran.Commit();
                        return verifiedCount;
                    }
                    catch (WipDatabaseException)
                    {
                        throw;
                    }
                    catch (SqlException ex)
                    {
                        SafeRollback(tran);
                        _logger.Error("批次寫入 WIP 發生 SQL 例外（已回滾）：" + route.WipTableFullName, ex);
                        throw TranslateWriteSqlException(ex, server, route);
                    }
                    catch (Exception ex)
                    {
                        SafeRollback(tran);
                        _logger.Error("批次寫入 WIP 發生未預期例外（已回滾）：" + route.WipTableFullName, ex);
                        string msg = string.Format(
                            "【匯入發生未預期異常（已安全回滾）】寫入 {0} 失敗（{1}），本次資料已全數回滾（0 筆寫入）。詳細紀錄請檢視日誌：{2}",
                            route.WipTableFullName,
                            ex.Message,
                            _logger.CurrentLogFilePath);
                        throw new WipDatabaseException(msg, null, ex);
                    }
                }
            }
        }

        private async Task<int> CountInsertedRowsInTransactionAsync(
            SqlConnection conn,
            SqlTransaction tran,
            MoRouteMetadata route,
            DataTable dataTable,
            CancellationToken ct)
        {
            int totalVerified = 0;
            int total = dataTable.Rows.Count;

            for (int offset = 0; offset < total; offset += _duplicateCheckBatchSize)
            {
                ct.ThrowIfCancellationRequested();
                int count = Math.Min(_duplicateCheckBatchSize, total - offset);

                using (var cmd = new SqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.Transaction = tran;
                    cmd.CommandTimeout = 30;

                    var sb = new StringBuilder("SELECT COUNT(*) FROM dbo.WIP WHERE sn_no IN (");
                    for (int i = 0; i < count; i++)
                    {
                        if (i > 0)
                        {
                            sb.Append(',');
                        }

                        string paramName = "@p" + i;
                        sb.Append(paramName);
                        string sn = Convert.ToString(dataTable.Rows[offset + i]["sn_no"]);
                        cmd.Parameters.Add(paramName, SqlDbType.VarChar, route.MaxSnLength).Value = sn;
                    }

                    sb.Append(')');
                    cmd.CommandText = sb.ToString();

                    object scalar = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
                    totalVerified += Convert.ToInt32(scalar);
                }
            }

            return totalVerified;
        }

        private static void SafeRollback(SqlTransaction tran)
        {
            try
            {
                if (tran != null && tran.Connection != null)
                {
                    tran.Rollback();
                }
            }
            catch
            {
                // 連線已中斷時 Rollback 可能再次拋出例外，SQL Server 會自動回滾未提交交易
            }
        }

        public static WipDatabaseException TranslateReadSqlException(SqlException ex, string server, string databaseName)
        {
            int num = ex.Number;
            if (IsConnectionSqlError(num))
            {
                return new WipDatabaseException(
                    string.Format("【資料庫連線失敗】無法連線至伺服器 {0}（錯誤碼：{1}），請檢查電腦是否接入廠區網路、網路線是否鬆動，或聯繫資訊人員。", server, num),
                    num,
                    ex);
            }

            if (IsPermissionSqlError(num))
            {
                return new WipDatabaseException(
                    string.Format("【資料庫權限異常】登入資料庫或存取 {0} 失敗（SQL 錯誤碼：{1}），請確認設定檔帳號密碼及資料表權限。", databaseName, num),
                    num,
                    ex);
            }

            return new WipDatabaseException(
                string.Format("【資料庫查詢異常】存取 {0} 發生錯誤（SQL 錯誤碼：{1}，訊息：{2}）。", databaseName, num, ex.Message),
                num,
                ex);
        }

        public static WipDatabaseException TranslateWriteSqlException(SqlException ex, string server, MoRouteMetadata route)
        {
            int num = ex.Number;
            if (num == 2627 || num == 2601)
            {
                return new WipDatabaseException(
                    string.Format("【匯入中止並已全數回滾】寫入期間偵測到序號在 {0} 發生重複主鍵衝突（本次實際寫入 0 筆）。請重新點擊「1. 預檢並預覽」定位具體衝突序號。", route.WipTableFullName),
                    num,
                    ex);
            }

            if (num == 1205 || num == -2)
            {
                return new WipDatabaseException(
                    string.Format("【資料庫忙碌逾時（已安全回滾）】寫入 {0} 時發生鎖定逾時或死結，本次資料已全數回滾（0 筆寫入），請稍候幾秒再重試。", route.WipTableFullName),
                    num,
                    ex);
            }

            if (num == 8152 || num == 2628)
            {
                return new WipDatabaseException(
                    string.Format("【欄位長度超限（已安全回滾）】寫入時發生欄位截斷錯誤（SQL 錯誤碼：{0}，訊息：{1}），本次 0 筆寫入。", num, ex.Message),
                    num,
                    ex);
            }

            if (IsConnectionSqlError(num))
            {
                return new WipDatabaseException(
                    string.Format("【資料庫連線失敗】無法連線至伺服器 {0}（錯誤碼：{1}），本次資料已全數回滾（0 筆寫入），請檢查電腦是否接入廠區網路、網路線是否鬆動，或聯繫資訊人員。", server, num),
                    num,
                    ex);
            }

            if (IsPermissionSqlError(num))
            {
                return new WipDatabaseException(
                    string.Format("【資料庫權限異常】登入資料庫或存取 {0} 失敗（SQL 錯誤碼：{1}），請確認設定檔帳號密碼及資料表權限。", route.DatabaseName, num),
                    num,
                    ex);
            }

            return new WipDatabaseException(
                string.Format("【匯入失敗（已安全回滾）】寫入 {0} 時發生 SQL 錯誤（錯誤碼：{1}，訊息：{2}），本次 0 筆寫入。", route.WipTableFullName, num, ex.Message),
                num,
                ex);
        }

        private static bool IsConnectionSqlError(int num)
        {
            return num == -2 || num == -1 || num == 2 || num == 53 || num == 64 || num == 258 || num == 10054 || num == 10060 || num == 10061;
        }

        private static bool IsPermissionSqlError(int num)
        {
            return num == 18456 || num == 4060 || num == 229 || num == 230 || num == 916;
        }

        private static string GetConnectionString(MoRouteMetadata route)
        {
            ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings[route.ConnectionStringName];
            if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
            {
                throw new WipDatabaseException(
                    string.Format("【設定檔缺失】App.config 找不到名為「{0}」的資料庫連線字串，請聯繫資訊人員補全設定。", route.ConnectionStringName));
            }

            return setting.ConnectionString;
        }

        private static string ExtractServerName(string connectionString)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                return string.IsNullOrWhiteSpace(builder.DataSource) ? "未知伺服器" : builder.DataSource;
            }
            catch
            {
                return "未知伺服器";
            }
        }

        private static int ReadPositiveIntSetting(string key, int defaultValue)
        {
            string raw = ConfigurationManager.AppSettings[key];
            if (int.TryParse(raw, out int value) && value > 0)
            {
                return value;
            }

            return defaultValue;
        }
    }
}
