using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MoImport.Models;
using MoImport.Services;
using Xunit;

namespace MoImport.Tests
{
    public sealed class MoImportValidatorTests : IDisposable
    {
        private readonly string _tempDir;

        public MoImportValidatorTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "MoImportValTests_" + Guid.NewGuid().ToString("N"));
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

        [Theory]
        [InlineData("A2600001", true, MoRouteType.Smt, "FIC_SMT_DB")]
        [InlineData("b26aqm02-3", true, MoRouteType.Mi, "FIC_MI_DB")]
        [InlineData("C2600001", false, MoRouteType.Smt, "")]
        [InlineData("", false, MoRouteType.Smt, "")]
        public void MoRouteResolver_RoutesPrefixCorrectly(string rawMo, bool expectedOk, MoRouteType expectedType, string expectedDb)
        {
            string normalized = MoRouteResolver.NormalizeMoNo(rawMo);
            bool ok = MoRouteResolver.TryResolve(normalized, out MoRouteMetadata meta);

            Assert.Equal(expectedOk, ok);
            if (expectedOk)
            {
                Assert.Equal(expectedType, meta.RouteType);
                Assert.Equal(expectedDb, meta.DatabaseName);
            }
        }

        [Fact]
        public void ValidateInputParameters_DetectsPrefixLengthAndWhitespaceErrors()
        {
            var issues = new List<ValidationIssue>();
            MoImportService.ValidateInputParameters("C12345678901", "", out _, out _, issues);

            Assert.Contains(issues, i => i.Message.Contains("工令前綴錯誤"));
            Assert.Contains(issues, i => i.Message.Contains("工令長度超限"));
            Assert.Contains(issues, i => i.Message.Contains("未選擇檔案"));
        }

        [Fact]
        public void ValidateSnItems_RespectsSmt40AndMi60Limits()
        {
            string sn41 = new string('A', 41);
            string sn60 = new string('B', 60);
            string sn61 = new string('C', 61);

            var smtIssues = new List<ValidationIssue>();
            MoImportService.ValidateSnItems(
                MoRouteMetadata.Smt,
                "A2600001",
                new[] { new ParsedSnItem(2, sn41, sn41, false) },
                smtIssues);
            Assert.Single(smtIssues);
            Assert.Contains("上限（40 碼）", smtIssues[0].Message);

            var miIssues = new List<ValidationIssue>();
            List<ParsedSnItem> miValid = MoImportService.ValidateSnItems(
                MoRouteMetadata.Mi,
                "B2600001",
                new[]
                {
                    new ParsedSnItem(2, sn60, sn60, false),
                    new ParsedSnItem(3, sn61, sn61, false)
                },
                miIssues);
            Assert.Single(miValid);
            Assert.Equal(sn60, miValid[0].SnNo);
            Assert.Single(miIssues);
            Assert.Contains("上限（60 碼）", miIssues[0].Message);
        }

        [Fact]
        public void ValidateSnItems_DetectsCaseInsensitiveDuplicateBlankChineseAndMoMistake()
        {
            var items = new[]
            {
                new ParsedSnItem(2, "SN001", "SN001", false),
                new ParsedSnItem(3, "", "", true),
                new ParsedSnItem(4, "sn001", "sn001", false),
                new ParsedSnItem(5, "B26AQM02-3", "B26AQM02-3", false),
                new ParsedSnItem(6, "SN 中文", "SN 中文", false)
            };

            var issues = new List<ValidationIssue>();
            List<ParsedSnItem> valid = MoImportService.ValidateSnItems(MoRouteMetadata.Mi, "B26AQM02-3", items, issues);

            Assert.Single(valid);
            Assert.Equal("SN001", valid[0].SnNo);
            Assert.Equal(4, issues.Count);
            Assert.Contains(issues, i => i.LineNumber == 3 && i.Message.Contains("中間空白列"));
            Assert.Contains(issues, i => i.LineNumber == 4 && i.Message.Contains("檔案內序號重複") && i.Message.Contains("第 2 行"));
            Assert.Contains(issues, i => i.LineNumber == 5 && i.Message.Contains("疑似誤填工令號"));
            Assert.Contains(issues, i => i.LineNumber == 6 && i.Message.Contains("序號字元異常"));
        }

        [Fact]
        public void SelectAndValidateMoMaster_HandlesMissingFieldsAndLotConflicts()
        {
            var issuesNotFound = new List<ValidationIssue>();
            Assert.Null(MoImportService.SelectAndValidateMoMaster(MoRouteMetadata.Mi, "B999", new MoMasterRecord[0], issuesNotFound));
            Assert.Contains(issuesNotFound, i => i.Message.Contains("工令不存在"));

            var issuesConflict = new List<ValidationIssue>();
            var conflicting = new[]
            {
                new MoMasterRecord { MoNo = "B1", Lot = "A", Model = "M1", KeyinDate = DateTime.Now, FicSku = "PN1" },
                new MoMasterRecord { MoNo = "B1", Lot = "B", Model = "M2", KeyinDate = DateTime.Now, FicSku = "PN1" }
            };
            Assert.Null(MoImportService.SelectAndValidateMoMaster(MoRouteMetadata.Mi, "B1", conflicting, issuesConflict));
            Assert.Contains(issuesConflict, i => i.Message.Contains("工令主檔歧義"));

            var issuesMissing = new List<ValidationIssue>();
            var incomplete = new[]
            {
                new MoMasterRecord { MoNo = "A1", Lot = "A", Model = "", KeyinDate = null, FicSku = new string('X', 31) }
            };
            Assert.Null(MoImportService.SelectAndValidateMoMaster(MoRouteMetadata.Smt, "A1", incomplete, issuesMissing));
            Assert.Contains(issuesMissing, i => i.Message.Contains("機種（model）為空"));
            Assert.Contains(issuesMissing, i => i.Message.Contains("建單時間（Keyin_Date）為空"));
            Assert.Contains(issuesMissing, i => i.Message.Contains("工令料號超長"));
        }

        [Fact]
        public async Task RunPrecheckAsync_HappyPath_AssemblesExact11ColumnWipDataTable()
        {
            string filePath = Path.Combine(_tempDir, "valid.txt");
            File.WriteAllText(filePath, "序号\r\nB902645CY188\r\nB902645CY189\r\n", new UTF8Encoding(false));

            var expectedDate = new DateTime(2026, 11, 4, 15, 50, 29, 353);
            var fakeRepo = new FakeWipRepository
            {
                MoRecords = new[]
                {
                    new MoMasterRecord
                    {
                        MoNo = "B26AQM02-3",
                        Lot = "A",
                        Model = "05-001-02516",
                        KeyinDate = expectedDate,
                        FicSku = "FS-40-30500102516A03"
                    }
                }
            };

            var service = new MoImportService(new SnFileParser(), fakeRepo, new AppLogger(_tempDir), new WipFixedDefaults());
            PrecheckResult result = await service.RunPrecheckAsync("b26aqm02-3", filePath, null, null, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.PreviewRows.Count);
            Assert.NotNull(result.ImportDataTable);
            Assert.Equal(11, result.ImportDataTable.Columns.Count);

            string[] expectedCols =
            {
                "sn_st_prop", "routefrom", "sn_no", "model", "mo_no", "Lot",
                "intput_datetime", "scan_datetime", "inv_loc_id", "status", "pn"
            };
            for (int i = 0; i < expectedCols.Length; i++)
            {
                Assert.Equal(expectedCols[i], result.ImportDataTable.Columns[i].ColumnName);
            }

            DataRow row0 = result.ImportDataTable.Rows[0];
            Assert.Equal("CA$SG", row0["sn_st_prop"]);
            Assert.Equal(DBNull.Value, row0["routefrom"]);
            Assert.Equal("B902645CY188", row0["sn_no"]);
            Assert.Equal("05-001-02516", row0["model"]);
            Assert.Equal("B26AQM02-3", row0["mo_no"]);
            Assert.Equal("A", row0["Lot"]);
            Assert.Equal(DBNull.Value, row0["intput_datetime"]);
            Assert.Equal(expectedDate, row0["scan_datetime"]);
            Assert.Equal("A1", row0["inv_loc_id"]);
            Assert.Equal("0", row0["status"]);
            Assert.Equal("FS-40-30500102516A03", row0["pn"]);
        }

        [Fact]
        public async Task RunPrecheckAsync_WipDuplicateSn_MapsBackToOriginalLineNumber()
        {
            string filePath = Path.Combine(_tempDir, "dup_wip.txt");
            File.WriteAllText(filePath, "SN\r\nSN_OK_01\r\nSN_EXIST_02\r\n", new UTF8Encoding(false));

            var fakeRepo = new FakeWipRepository
            {
                MoRecords = new[]
                {
                    new MoMasterRecord
                    {
                        MoNo = "B26AQM02-3",
                        Lot = "A",
                        Model = "M1",
                        KeyinDate = DateTime.Now,
                        FicSku = "PN1"
                    }
                },
                ExistingWip = new Dictionary<string, ExistingWipRecord>(StringComparer.OrdinalIgnoreCase)
                {
                    {
                        "SN_EXIST_02",
                        new ExistingWipRecord { SnNo = "SN_EXIST_02", MoNo = "B26OLD01", SnStProp = "CA$SG" }
                    }
                }
            };

            var service = new MoImportService(new SnFileParser(), fakeRepo, new AppLogger(_tempDir), new WipFixedDefaults());
            PrecheckResult result = await service.RunPrecheckAsync("B26AQM02-3", filePath, null, null, CancellationToken.None);

            Assert.False(result.IsSuccess);
            Assert.Single(result.Issues);
            Assert.Equal(3, result.Issues[0].LineNumber);
            Assert.Contains("WIP 已存在此序號", result.Issues[0].Message);
            Assert.Contains("B26OLD01", result.Issues[0].Message);
        }

        [Fact]
        public void AppLogger_Sanitize_MasksDatabasePassword()
        {
            string raw = "data source=10.7.17.4;user id=fic_nbc;password=super_secret;Connect Timeout=8";
            string safe = AppLogger.Sanitize(raw);

            Assert.DoesNotContain("super_secret", safe);
            Assert.Contains("password=***", safe);
        }

        private sealed class FakeWipRepository : IWipRepository
        {
            public IReadOnlyList<MoMasterRecord> MoRecords { get; set; } = new MoMasterRecord[0];

            public Dictionary<string, ExistingWipRecord> ExistingWip { get; set; } =
                new Dictionary<string, ExistingWipRecord>(StringComparer.OrdinalIgnoreCase);

            public string GetConfiguredServerDisplay() => "10.7.17.4";

            public Task<IReadOnlyList<MoMasterRecord>> QueryMoRecordsAsync(MoRouteMetadata route, string moNo, CancellationToken ct)
            {
                return Task.FromResult(MoRecords);
            }

            public Task<IReadOnlyDictionary<string, ExistingWipRecord>> FindExistingWipSnAsync(
                MoRouteMetadata route,
                IReadOnlyList<string> snList,
                IProgress<string> progress,
                CancellationToken ct)
            {
                return Task.FromResult<IReadOnlyDictionary<string, ExistingWipRecord>>(ExistingWip);
            }

            public Task<int> BulkInsertWipAsync(MoRouteMetadata route, DataTable dataTable, CancellationToken ct)
            {
                return Task.FromResult(dataTable.Rows.Count);
            }
        }
    }
}
