using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using ExcelDataReader;
using ExcelDataReader.Exceptions;
using MoImport.Models;

namespace MoImport.Services
{
    public sealed class FileInspectionResult
    {
        public bool IsSuccess => Error == null;

        public bool IsExcel { get; set; }

        public List<string> SheetNames { get; } = new List<string>();

        public ValidationIssue Error { get; set; }
    }

    public sealed class SnFileParseResult
    {
        public bool IsSuccess => Error == null;

        public string ResolvedSheetName { get; set; }

        public bool HeaderSkipped { get; set; }

        public List<ParsedSnItem> Items { get; } = new List<ParsedSnItem>();

        public ValidationIssue Error { get; set; }
    }

    public sealed class SnFileParser
    {
        private static readonly HashSet<string> ExcelExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".xlsx", ".xls", ".xlsm", ".xlsb"
        };

        private static readonly HashSet<string> KnownUnsupportedBinaryExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".docx", ".doc", ".pptx", ".ppt", ".zip", ".rar", ".7z",
            ".exe", ".dll", ".msi", ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".ico", ".mp4", ".avi"
        };

        private static readonly HashSet<string> PrimarySnHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SN", "SN_NO", "SERIAL", "SERIAL_NO", "SERIALNUMBER", "BARCODE", "條碼", "条码"
        };

        private static readonly HashSet<string> SecondarySnHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "序號", "序号"
        };

        public FileInspectionResult InspectFile(string filePath)
        {
            var result = new FileInspectionResult();
            ValidationIssue basicIssue = ValidateFileBasics(filePath);
            if (basicIssue != null)
            {
                result.Error = basicIssue;
                return result;
            }

            string ext = Path.GetExtension(filePath) ?? string.Empty;
            if (!ExcelExtensions.Contains(ext))
            {
                result.IsExcel = false;
                result.SheetNames.Add("(文字檔)");
                return result;
            }

            try
            {
                using (var stream = OpenReadShared(filePath))
                {
                    try
                    {
                        using (IExcelDataReader reader = ExcelReaderFactory.CreateReader(stream))
                        {
                            result.IsExcel = true;
                            do
                            {
                                result.SheetNames.Add(string.IsNullOrWhiteSpace(reader.Name) ? "Sheet1" : reader.Name);
                            }
                            while (reader.NextResult());
                        }

                        if (result.SheetNames.Count == 0)
                        {
                            result.Error = new ValidationIssue(
                                null,
                                Path.GetFileName(filePath),
                                "檔案解析",
                                string.Format("【檔案內容為空】檔案「{0}」沒有任何有效工作表，請檢查檔案內容是否已儲存。", Path.GetFileName(filePath)));
                        }

                        return result;
                    }
                    catch (InvalidPasswordException)
                    {
                        result.Error = CreatePasswordProtectedIssue(filePath);
                        return result;
                    }
                    catch (Exception ex) when (IsExcelFormatException(ex))
                    {
                        if (TryDetectFallbackTextFile(filePath, out bool isHtml))
                        {
                            result.IsExcel = false;
                            result.SheetNames.Add("(文字檔)");
                            return result;
                        }

                        result.Error = CreateCorruptedExcelIssue(filePath, isHtml ? "偵測到 HTML 網頁表格格式偽裝為 Excel" : ex.Message);
                        return result;
                    }
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                result.Error = CreateIoFailureIssue(filePath, ex.Message);
                return result;
            }
        }

        public SnFileParseResult ParseFile(string filePath, string selectedSheetName = null)
        {
            var result = new SnFileParseResult();
            ValidationIssue basicIssue = ValidateFileBasics(filePath);
            if (basicIssue != null)
            {
                result.Error = basicIssue;
                return result;
            }

            string ext = Path.GetExtension(filePath) ?? string.Empty;
            if (ExcelExtensions.Contains(ext))
            {
                return ParseExcelWithFallback(filePath, selectedSheetName);
            }

            return ParseTextFile(filePath);
        }

        private ValidationIssue ValidateFileBasics(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return new ValidationIssue(null, string.Empty, "輸入參數", "【未選擇檔案】請先點擊「瀏覽檔案...」或拖曳序號檔案至視窗中。");
            }

            if (!File.Exists(filePath))
            {
                return new ValidationIssue(
                    null,
                    filePath,
                    "檔案解析",
                    string.Format("【找不到檔案】路徑「{0}」不存在，請確認檔案是否已被移動、重新命名或刪除。", filePath));
            }

            string ext = Path.GetExtension(filePath) ?? string.Empty;
            if (!string.IsNullOrEmpty(ext) && KnownUnsupportedBinaryExtensions.Contains(ext))
            {
                return new ValidationIssue(
                    null,
                    ext,
                    "檔案解析",
                    string.Format("【不支援的檔案格式】目前檔案為「{0}」，請提供 Excel（.xlsx / .xls / .xlsm / .xlsb）或文字檔（.txt / .csv / .tsv）。", ext));
            }

            try
            {
                var info = new FileInfo(filePath);
                if (info.Length == 0)
                {
                    return CreateEmptyFileIssue(filePath);
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                return CreateIoFailureIssue(filePath, ex.Message);
            }

            return null;
        }

        private SnFileParseResult ParseExcelWithFallback(string filePath, string selectedSheetName)
        {
            var result = new SnFileParseResult();
            try
            {
                using (var stream = OpenReadShared(filePath))
                {
                    try
                    {
                        using (IExcelDataReader reader = ExcelReaderFactory.CreateReader(stream))
                        {
                            DataSet dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
                            {
                                ConfigureDataTable = _ => new ExcelDataTableConfiguration
                                {
                                    UseHeaderRow = false
                                }
                            });

                            if (dataSet == null || dataSet.Tables.Count == 0)
                            {
                                result.Error = CreateEmptyFileIssue(filePath);
                                return result;
                            }

                            DataTable table = ResolveTargetSheet(dataSet, selectedSheetName);
                            result.ResolvedSheetName = table.TableName;

                            var rawRows = ExtractRowsFromDataTable(table);
                            bool hasAnyNonEmpty = rawRows.Any(r => r.Cells.Any(c => !string.IsNullOrWhiteSpace(c)));
                            if (!hasAnyNonEmpty)
                            {
                                result.Error = new ValidationIssue(
                                    null,
                                    table.TableName,
                                    "檔案解析",
                                    string.Format("【工作表為空】工作表「{0}」沒有任何資料，請在「工作表」下拉選單切換正確的工作表，或檢查檔案。", table.TableName));
                                return result;
                            }

                            PopulateSnItemsFromTableRows(filePath, rawRows, result);
                            return result;
                        }
                    }
                    catch (InvalidPasswordException)
                    {
                        result.Error = CreatePasswordProtectedIssue(filePath);
                        return result;
                    }
                    catch (Exception ex) when (IsExcelFormatException(ex))
                    {
                        if (TryDetectFallbackTextFile(filePath, out bool isHtml))
                        {
                            return ParseTextFile(filePath);
                        }

                        result.Error = CreateCorruptedExcelIssue(filePath, isHtml ? "偵測到 HTML 網頁表格格式偽裝為 Excel" : ex.Message);
                        return result;
                    }
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                result.Error = CreateIoFailureIssue(filePath, ex.Message);
                return result;
            }
        }

        private SnFileParseResult ParseTextFile(string filePath)
        {
            var result = new SnFileParseResult
            {
                ResolvedSheetName = "(文字檔)"
            };

            try
            {
                byte[] bytes;
                using (var stream = OpenReadShared(filePath))
                using (var ms = new MemoryStream())
                {
                    stream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                if (bytes.Length == 0)
                {
                    result.Error = CreateEmptyFileIssue(filePath);
                    return result;
                }

                if (IsBinaryContent(bytes))
                {
                    string ext = Path.GetExtension(filePath);
                    result.Error = new ValidationIssue(
                        null,
                        Path.GetFileName(filePath),
                        "檔案解析",
                        string.Format("【不支援的檔案格式】檔案「{0}」（{1}）為無法識別的二進位內容，請提供 Excel（.xlsx / .xls / .xlsm / .xlsb）或文字檔（.txt / .csv / .tsv）。",
                            Path.GetFileName(filePath),
                            string.IsNullOrEmpty(ext) ? "無副檔名" : ext));
                    return result;
                }

                string content = DecodeTextBytes(bytes);
                if (string.IsNullOrWhiteSpace(content))
                {
                    result.Error = CreateEmptyFileIssue(filePath);
                    return result;
                }

                List<string> lines = SplitLinesPreservingLineNumbers(content);
                char? delimiter = DetectDelimiter(filePath, lines);

                var rawRows = new List<RawTableRow>(lines.Count);
                for (int i = 0; i < lines.Count; i++)
                {
                    string line = lines[i];
                    List<string> cells = delimiter.HasValue
                        ? ParseDelimitedLine(line, delimiter.Value)
                        : new List<string> { line };
                    rawRows.Add(new RawTableRow(i + 1, cells));
                }

                PopulateSnItemsFromTableRows(filePath, rawRows, result);
                return result;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                result.Error = CreateIoFailureIssue(filePath, ex.Message);
                return result;
            }
        }

        private static DataTable ResolveTargetSheet(DataSet dataSet, string selectedSheetName)
        {
            if (!string.IsNullOrWhiteSpace(selectedSheetName))
            {
                foreach (DataTable table in dataSet.Tables)
                {
                    if (string.Equals(table.TableName, selectedSheetName, StringComparison.OrdinalIgnoreCase))
                    {
                        return table;
                    }
                }
            }

            return dataSet.Tables[0];
        }

        private static List<RawTableRow> ExtractRowsFromDataTable(DataTable table)
        {
            var rows = new List<RawTableRow>(table.Rows.Count);
            int colCount = table.Columns.Count;
            for (int r = 0; r < table.Rows.Count; r++)
            {
                DataRow dr = table.Rows[r];
                var cells = new List<string>(colCount);
                for (int c = 0; c < colCount; c++)
                {
                    object val = dr[c];
                    string text = val == null || val == DBNull.Value
                        ? string.Empty
                        : Convert.ToString(val, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
                    cells.Add(text);
                }

                rows.Add(new RawTableRow(r + 1, cells));
            }

            return rows;
        }

        private static void PopulateSnItemsFromTableRows(string filePath, List<RawTableRow> rawRows, SnFileParseResult result)
        {
            int lastNonBlankIndex = rawRows.Count - 1;
            while (lastNonBlankIndex >= 0 && IsRowBlank(rawRows[lastNonBlankIndex]))
            {
                lastNonBlankIndex--;
            }

            if (lastNonBlankIndex < 0)
            {
                result.Error = CreateEmptyFileIssue(filePath);
                return;
            }

            int firstNonBlankIndex = 0;
            while (firstNonBlankIndex <= lastNonBlankIndex && IsRowBlank(rawRows[firstNonBlankIndex]))
            {
                firstNonBlankIndex++;
            }

            // 找出整個有效資料區域中，所有出現過非空值的欄位索引
            var activeColumns = new SortedSet<int>();
            for (int i = firstNonBlankIndex; i <= lastNonBlankIndex; i++)
            {
                var cells = rawRows[i].Cells;
                for (int c = 0; c < cells.Count; c++)
                {
                    if (!string.IsNullOrWhiteSpace(cells[c]))
                    {
                        activeColumns.Add(c);
                    }
                }
            }

            if (activeColumns.Count == 0)
            {
                result.Error = CreateEmptyFileIssue(filePath);
                return;
            }

            int targetColumnIndex;
            bool skipHeader;

            if (activeColumns.Count == 1)
            {
                targetColumnIndex = activeColumns.First();
                string firstCell = GetCellTrimmed(rawRows[firstNonBlankIndex], targetColumnIndex);
                skipHeader = IsAnySnHeader(firstCell);
            }
            else
            {
                RawTableRow headerCandidateRow = rawRows[firstNonBlankIndex];
                var primaryMatches = new List<int>();
                var secondaryMatches = new List<int>();

                foreach (int colIdx in activeColumns)
                {
                    string headerVal = GetCellTrimmed(headerCandidateRow, colIdx);
                    if (PrimarySnHeaders.Contains(headerVal))
                    {
                        primaryMatches.Add(colIdx);
                    }
                    else if (SecondarySnHeaders.Contains(headerVal))
                    {
                        secondaryMatches.Add(colIdx);
                    }
                }

                if (primaryMatches.Count == 1)
                {
                    targetColumnIndex = primaryMatches[0];
                    skipHeader = true;
                }
                else if (primaryMatches.Count == 0 && secondaryMatches.Count == 1)
                {
                    int candidateCol = secondaryMatches[0];
                    // 防呆：若僅有「序號」欄且下一非空列的值為純數字流水號 1（如項次 1,2,3），則視為歧義
                    int nextNonBlankIdx = FindNextNonBlankIndex(rawRows, firstNonBlankIndex + 1, lastNonBlankIndex);
                    if (nextNonBlankIdx >= 0)
                    {
                        string sampleVal = GetCellTrimmed(rawRows[nextNonBlankIdx], candidateCol);
                        if (int.TryParse(sampleVal, out int seqNum) && seqNum == 1)
                        {
                            result.Error = CreateAmbiguousColumnIssue(filePath);
                            return;
                        }
                    }

                    targetColumnIndex = candidateCol;
                    skipHeader = true;
                }
                else
                {
                    result.Error = CreateAmbiguousColumnIssue(filePath);
                    return;
                }
            }

            result.HeaderSkipped = skipHeader;
            int dataStartIndex = skipHeader ? firstNonBlankIndex + 1 : firstNonBlankIndex;

            // 檢查資料起始位置後是否仍有有效列
            int firstDataRowIndex = dataStartIndex;
            while (firstDataRowIndex <= lastNonBlankIndex && IsRowBlank(rawRows[firstDataRowIndex]))
            {
                // 若表頭與第一筆資料間有空白列，仍視為中間空白列回報（若後面確實還有資料）
                break;
            }

            bool hasAnyData = false;
            for (int i = dataStartIndex; i <= lastNonBlankIndex; i++)
            {
                string cellVal = GetCellRaw(rawRows[i], targetColumnIndex);
                if (!string.IsNullOrWhiteSpace(cellVal))
                {
                    hasAnyData = true;
                    break;
                }
            }

            if (!hasAnyData)
            {
                result.Error = CreateEmptyFileIssue(filePath);
                return;
            }

            // 重新修剪目標欄尾端空白列（多欄情況下，其他欄有資料但目標欄末尾空白時也只掃描到目標欄最後一筆）
            int lastTargetNonBlankIndex = lastNonBlankIndex;
            while (lastTargetNonBlankIndex >= dataStartIndex &&
                   string.IsNullOrWhiteSpace(GetCellRaw(rawRows[lastTargetNonBlankIndex], targetColumnIndex)))
            {
                lastTargetNonBlankIndex--;
            }

            for (int i = dataStartIndex; i <= lastTargetNonBlankIndex; i++)
            {
                RawTableRow row = rawRows[i];
                string rawVal = GetCellRaw(row, targetColumnIndex);
                string trimmed = rawVal.Trim();
                bool isBlank = string.IsNullOrEmpty(trimmed);
                result.Items.Add(new ParsedSnItem(row.LineNumber, rawVal, trimmed, isBlank));
            }
        }

        private static int FindNextNonBlankIndex(List<RawTableRow> rows, int startIndex, int endIndex)
        {
            for (int i = startIndex; i <= endIndex; i++)
            {
                if (!IsRowBlank(rows[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool IsAnySnHeader(string text)
        {
            return PrimarySnHeaders.Contains(text) || SecondarySnHeaders.Contains(text);
        }

        private static bool IsRowBlank(RawTableRow row)
        {
            for (int i = 0; i < row.Cells.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(row.Cells[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetCellRaw(RawTableRow row, int colIndex)
        {
            if (colIndex < 0 || colIndex >= row.Cells.Count)
            {
                return string.Empty;
            }

            return row.Cells[colIndex] ?? string.Empty;
        }

        private static string GetCellTrimmed(RawTableRow row, int colIndex)
        {
            return GetCellRaw(row, colIndex).Trim();
        }

        private static FileStream OpenReadShared(string filePath)
        {
            return new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }

        private static bool IsExcelFormatException(Exception ex)
        {
            return ex is HeaderException
                || ex is ExcelReaderException
                || ex is InvalidDataException
                || ex is EndOfStreamException;
        }

        private static bool TryDetectFallbackTextFile(string filePath, out bool isHtml)
        {
            isHtml = false;
            byte[] sample;
            using (var stream = OpenReadShared(filePath))
            {
                int toRead = (int)Math.Min(8192, stream.Length);
                sample = new byte[toRead];
                int read = stream.Read(sample, 0, toRead);
                if (read < toRead)
                {
                    Array.Resize(ref sample, read);
                }
            }

            if (sample.Length == 0 || IsBinaryContent(sample))
            {
                return false;
            }

            string text = DecodeTextBytes(sample).TrimStart();
            if (text.StartsWith("<html", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("<!doctype", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("<table", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase))
            {
                isHtml = true;
                return false;
            }

            return true;
        }

        private static bool IsBinaryContent(byte[] bytes)
        {
            if (bytes.Length >= 2)
            {
                // UTF-16 LE/BE BOM 允許包含 0x00 位元組
                if ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF))
                {
                    return false;
                }
            }

            int checkLen = Math.Min(bytes.Length, 8192);
            for (int i = 0; i < checkLen; i++)
            {
                if (bytes[i] == 0x00)
                {
                    return true;
                }
            }

            return false;
        }

        public static string DecodeTextBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return string.Empty;
            }

            // 1. 檢查 BOM
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }

            // 2. 嚴格 UTF-8 嘗試
            try
            {
                var strictUtf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
                return strictUtf8.GetString(bytes);
            }
            catch (DecoderFallbackException)
            {
                // 非合法 UTF-8，回退至中文編碼
            }

            // 3. 繁體 Big5 (950)
            try
            {
                Encoding big5 = Encoding.GetEncoding(950, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                return big5.GetString(bytes);
            }
            catch
            {
                // 忽略並嘗試 GB18030
            }

            // 4. 簡體 GB18030 (54936)
            try
            {
                Encoding gb18030 = Encoding.GetEncoding(54936);
                return gb18030.GetString(bytes);
            }
            catch
            {
                return Encoding.Default.GetString(bytes);
            }
        }

        private static List<string> SplitLinesPreservingLineNumbers(string content)
        {
            var lines = new List<string>();
            using (var reader = new StringReader(content))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    lines.Add(line);
                }
            }

            return lines;
        }

        private static char? DetectDelimiter(string filePath, List<string> lines)
        {
            string ext = Path.GetExtension(filePath) ?? string.Empty;
            if (ext.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return ',';
            }

            if (ext.Equals(".tsv", StringComparison.OrdinalIgnoreCase))
            {
                return '\t';
            }

            // 對 .txt 或偽裝 .xls 偵測是否為 Tab 或逗號分隔的多欄資料
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (line.IndexOf('\t') >= 0)
                {
                    return '\t';
                }

                if (line.IndexOf(',') >= 0)
                {
                    return ',';
                }

                break;
            }

            return null;
        }

        private static List<string> ParseDelimitedLine(string line, char delimiter)
        {
            var fields = new List<string>();
            if (string.IsNullOrEmpty(line))
            {
                fields.Add(string.Empty);
                return fields;
            }

            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"' && current.Length == 0)
                    {
                        inQuotes = true;
                    }
                    else if (ch == delimiter)
                    {
                        fields.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
            }

            fields.Add(current.ToString());
            return fields;
        }

        private static ValidationIssue CreateEmptyFileIssue(string filePath)
        {
            string fileName = Path.GetFileName(filePath);
            return new ValidationIssue(
                null,
                fileName,
                "檔案解析",
                string.Format("【檔案內容為空】檔案「{0}」沒有任何有效序號資料（若略過表頭後為 0 筆亦同），請檢查檔案內容是否已儲存。", fileName));
        }

        private static ValidationIssue CreatePasswordProtectedIssue(string filePath)
        {
            return new ValidationIssue(
                null,
                Path.GetFileName(filePath),
                "檔案解析",
                "【檔案受密碼保護】無法讀取加密的 Excel 檔案，請先在 Excel 中取消密碼保護或另存為無密碼檔案後再試。");
        }

        private static ValidationIssue CreateCorruptedExcelIssue(string filePath, string detail)
        {
            return new ValidationIssue(
                null,
                Path.GetFileName(filePath),
                "檔案解析",
                string.Format("【檔案損毀或格式不符】無法解析 Excel 結構（原因：{0}）。若為系統匯出之網頁格式偽裝 .xls，請用 Excel 打開後「另存新檔」為標準 .xlsx 或 .txt。", detail));
        }

        private static ValidationIssue CreateIoFailureIssue(string filePath, string detail)
        {
            return new ValidationIssue(
                null,
                Path.GetFileName(filePath),
                "檔案解析",
                string.Format("【檔案讀取失敗】無法存取檔案（原因：{0}），請確認是否有讀取權限或網路芳鄰/共享磁碟連線是否正常。", detail));
        }

        private static ValidationIssue CreateAmbiguousColumnIssue(string filePath)
        {
            return new ValidationIssue(
                null,
                Path.GetFileName(filePath),
                "檔案解析",
                "【欄位無法唯一識別】偵測到多個資料欄，無法確定哪一欄為序號。請僅保留單一序號欄，或將序號欄第一行標題設為「SN」或「序號」。");
        }

        private sealed class RawTableRow
        {
            public RawTableRow(int lineNumber, List<string> cells)
            {
                LineNumber = lineNumber;
                Cells = cells;
            }

            public int LineNumber { get; }

            public List<string> Cells { get; }
        }
    }
}
