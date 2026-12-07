using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Text;
using MoImport.Services;
using Xunit;

namespace MoImport.Tests
{
    public sealed class SnFileParserTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly SnFileParser _parser = new SnFileParser();

        public SnFileParserTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "MoImportTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_tempDir))
                {
                    Directory.Delete(_tempDir, true);
                }
            }
            catch
            {
                // 忽略暫存清理錯誤
            }
        }

        [Fact]
        public void ParseFile_SingleColumnTxtWithHeaderAndTrailingBlanks_SkipsHeaderAndPreservesLineNumbers()
        {
            string path = CreateTempFile("sn.txt", "序号\r\nB902645CY188\r\nB902645CY189\r\n\r\n");

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.True(result.IsSuccess);
            Assert.True(result.HeaderSkipped);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(2, result.Items[0].LineNumber);
            Assert.Equal("B902645CY188", result.Items[0].SnNo);
            Assert.Equal(3, result.Items[1].LineNumber);
            Assert.Equal("B902645CY189", result.Items[1].SnNo);
        }

        [Fact]
        public void ParseFile_SingleColumnWithoutHeader_StartsFromLineOne()
        {
            string path = CreateTempFile("no_header.txt", "SN10001\r\nSN10002\r\n");

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.True(result.IsSuccess);
            Assert.False(result.HeaderSkipped);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(1, result.Items[0].LineNumber);
            Assert.Equal("SN10001", result.Items[0].SnNo);
        }

        [Fact]
        public void ParseFile_MiddleBlankLine_RecordedWithExactLineNumber()
        {
            string path = CreateTempFile("middle_blank.txt", "SN\r\nSN001\r\n\r\nSN002\r\n");

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.True(result.IsSuccess);
            Assert.Equal(3, result.Items.Count);
            Assert.False(result.Items[0].IsBlankLine);
            Assert.Equal(2, result.Items[0].LineNumber);
            Assert.True(result.Items[1].IsBlankLine);
            Assert.Equal(3, result.Items[1].LineNumber);
            Assert.False(result.Items[2].IsBlankLine);
            Assert.Equal(4, result.Items[2].LineNumber);
        }

        [Fact]
        public void ParseFile_MultiColumnCsvWithSeqAndSn_PrefersSnColumn()
        {
            string path = CreateTempFile("multi_sn.csv", "序號,SN,備註\r\n1,B902645CY188,OK\r\n2,B902645CY189,OK\r\n");

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal("B902645CY188", result.Items[0].SnNo);
            Assert.Equal("B902645CY189", result.Items[1].SnNo);
        }

        [Fact]
        public void ParseFile_MultiColumnCsvAmbiguous_ReturnsError()
        {
            string path = CreateTempFile("ambiguous.csv", "序號,未知欄\r\n1,B902645CY188\r\n2,B902645CY189\r\n");

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.False(result.IsSuccess);
            Assert.Contains("欄位無法唯一識別", result.Error.Message);
        }

        [Fact]
        public void ParseFile_Big5EncodedChineseHeader_DecodesWithoutGarbling()
        {
            string path = Path.Combine(_tempDir, "big5.txt");
            byte[] big5Bytes = Encoding.GetEncoding(950).GetBytes("序號\r\nSN_BIG5_01\r\n");
            File.WriteAllBytes(path, big5Bytes);

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.True(result.IsSuccess);
            Assert.True(result.HeaderSkipped);
            Assert.Single(result.Items);
            Assert.Equal("SN_BIG5_01", result.Items[0].SnNo);
        }

        [Fact]
        public void ParseFile_FakeXlsTabSeparatedText_FallsBackToTextParser()
        {
            string path = CreateTempFile("fake.xls", "項次\tSN\r\n1\tSN_FAKE_XLS_01\r\n2\tSN_FAKE_XLS_02\r\n");

            FileInspectionResult inspect = _parser.InspectFile(path);
            SnFileParseResult parse = _parser.ParseFile(path);

            Assert.True(inspect.IsSuccess);
            Assert.False(inspect.IsExcel);
            Assert.True(parse.IsSuccess);
            Assert.Equal(2, parse.Items.Count);
            Assert.Equal("SN_FAKE_XLS_01", parse.Items[0].SnNo);
        }

        [Fact]
        public void ParseFile_HtmlDisguisedAsXls_ReturnsCorruptedExcelError()
        {
            string path = CreateTempFile("html.xls", "<html><body><table><tr><td>SN</td></tr></table></body></html>");

            SnFileParseResult result = _parser.ParseFile(path);

            Assert.False(result.IsSuccess);
            Assert.Contains("檔案損毀或格式不符", result.Error.Message);
        }

        [Fact]
        public void ParseFile_RealXlsxMultipleSheets_InspectsAndReadsSelectedSheet()
        {
            string path = Path.Combine(_tempDir, "sample.xlsx");
            CreateMinimalXlsx(path, new Dictionary<string, string[][]>
            {
                {
                    "EmptySheet",
                    new string[0][]
                },
                {
                    "DataSheet",
                    new[]
                    {
                        new[] { "序號" },
                        new[] { "XLSX_SN_001" },
                        new[] { "XLSX_SN_002" }
                    }
                }
            });

            FileInspectionResult inspect = _parser.InspectFile(path);
            Assert.True(inspect.IsSuccess);
            Assert.True(inspect.IsExcel);
            Assert.Equal(new[] { "EmptySheet", "DataSheet" }, inspect.SheetNames);

            SnFileParseResult emptyRes = _parser.ParseFile(path, "EmptySheet");
            Assert.False(emptyRes.IsSuccess);
            Assert.Contains("工作表為空", emptyRes.Error.Message);

            SnFileParseResult dataRes = _parser.ParseFile(path, "DataSheet");
            Assert.True(dataRes.IsSuccess);
            Assert.True(dataRes.HeaderSkipped);
            Assert.Equal(2, dataRes.Items.Count);
            Assert.Equal("XLSX_SN_001", dataRes.Items[0].SnNo);
            Assert.Equal(2, dataRes.Items[0].LineNumber);
        }

        [Fact]
        public void ParseFile_WhenLockedByWriterWithReadWriteShare_StillReadsSuccessfully()
        {
            string path = CreateTempFile("locked.txt", "SN\r\nSN_SHARED_01\r\n");

            using (var writerLock = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                SnFileParseResult result = _parser.ParseFile(path);
                Assert.True(result.IsSuccess);
                Assert.Single(result.Items);
                Assert.Equal("SN_SHARED_01", result.Items[0].SnNo);
            }
        }

        [Fact]
        public void ParseFile_UnsupportedExtensionOrEmptyFile_ReturnsFriendlyError()
        {
            string pdfPath = CreateTempFile("doc.pdf", "%PDF-1.4");
            SnFileParseResult pdfRes = _parser.ParseFile(pdfPath);
            Assert.False(pdfRes.IsSuccess);
            Assert.Contains("不支援的檔案格式", pdfRes.Error.Message);

            string emptyPath = CreateTempFile("empty.txt", string.Empty);
            SnFileParseResult emptyRes = _parser.ParseFile(emptyPath);
            Assert.False(emptyRes.IsSuccess);
            Assert.Contains("檔案內容為空", emptyRes.Error.Message);
        }

        private string CreateTempFile(string fileName, string content)
        {
            string path = Path.Combine(_tempDir, fileName);
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return path;
        }

        private static void CreateMinimalXlsx(string path, Dictionary<string, string[][]> sheets)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.ReadWrite))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var contentTypes = new StringBuilder();
                contentTypes.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
                contentTypes.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
                contentTypes.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
                contentTypes.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
                contentTypes.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");

                var workbookXml = new StringBuilder();
                workbookXml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
                workbookXml.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
                workbookXml.Append("<sheets>");

                var wbRelsXml = new StringBuilder();
                wbRelsXml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
                wbRelsXml.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");

                int idx = 1;
                foreach (KeyValuePair<string, string[][]> kv in sheets)
                {
                    string sheetPath = "xl/worksheets/sheet" + idx + ".xml";
                    contentTypes.AppendFormat("<Override PartName=\"/{0}\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>", sheetPath);
                    workbookXml.AppendFormat("<sheet name=\"{0}\" sheetId=\"{1}\" r:id=\"rId{1}\"/>", SecurityElement.Escape(kv.Key), idx);
                    wbRelsXml.AppendFormat("<Relationship Id=\"rId{0}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{0}.xml\"/>", idx);

                    var sheetXml = new StringBuilder();
                    sheetXml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
                    sheetXml.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
                    for (int r = 0; r < kv.Value.Length; r++)
                    {
                        sheetXml.AppendFormat("<row r=\"{0}\">", r + 1);
                        for (int c = 0; c < kv.Value[r].Length; c++)
                        {
                            string cellRef = ((char)('A' + c)).ToString() + (r + 1);
                            string val = SecurityElement.Escape(kv.Value[r][c] ?? string.Empty);
                            sheetXml.AppendFormat("<c r=\"{0}\" t=\"inlineStr\"><is><t>{1}</t></is></c>", cellRef, val);
                        }
                        sheetXml.Append("</row>");
                    }
                    sheetXml.Append("</sheetData></worksheet>");
                    WriteZipEntry(archive, sheetPath, sheetXml.ToString());
                    idx++;
                }

                contentTypes.Append("</Types>");
                workbookXml.Append("</sheets></workbook>");
                wbRelsXml.Append("</Relationships>");

                WriteZipEntry(archive, "[Content_Types].xml", contentTypes.ToString());
                WriteZipEntry(archive, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                    "</Relationships>");
                WriteZipEntry(archive, "xl/workbook.xml", workbookXml.ToString());
                WriteZipEntry(archive, "xl/_rels/workbook.xml.rels", wbRelsXml.ToString());
            }
        }

        private static void WriteZipEntry(ZipArchive archive, string entryName, string content)
        {
            ZipArchiveEntry entry = archive.CreateEntry(entryName);
            using (var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            {
                writer.Write(content);
            }
        }
    }
}
