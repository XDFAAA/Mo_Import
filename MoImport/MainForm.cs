using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MoImport.Models;
using MoImport.Services;

namespace MoImport
{
    public partial class MainForm : Form
    {
        private AppLogger _logger;
        private MoImportService _importService;
        private PrecheckResult _currentPrecheck;
        private List<ValidationIssue> _currentIssues = new List<ValidationIssue>();
        private bool _isBusy;
        private bool _suppressInvalidation;

        public MainForm()
        {
            InitializeComponent();

            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            _logger = new AppLogger();
            var parser = new SnFileParser();
            var repository = new WipRepository(_logger);
            _importService = new MoImportService(parser, repository, _logger);

            ConfigureDataGridViews();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            if (DesignMode || _importService == null)
            {
                return;
            }

            lblDbServer.Text = "資料庫：" + _importService.GetConfiguredServerDisplay();
            UpdateRouteBadge();
            SetBannerInfo("請輸入虛擬工令並選擇序號檔案，點擊「1. 預檢並預覽」檢查資料完整性。");
            UpdateLastAction("系統已就緒");
            txtMoNo.Focus();
        }

        private void ConfigureDataGridViews()
        {
            EnableDoubleBuffered(dgvPreview);
            EnableDoubleBuffered(dgvErrors);

            dgvPreview.AutoGenerateColumns = false;
            dgvPreview.Columns.Clear();
            dgvPreview.Columns.Add(CreateTextColumn("RowIndex", "列號", 60));
            dgvPreview.Columns.Add(CreateTextColumn("SnStProp", "sn_st_prop", 95));
            dgvPreview.Columns.Add(CreateTextColumn("RouteFromDisplay", "routefrom", 85));
            dgvPreview.Columns.Add(CreateTextColumn("SnNo", "sn_no", 150));
            dgvPreview.Columns.Add(CreateTextColumn("Model", "model", 130));
            dgvPreview.Columns.Add(CreateTextColumn("MoNo", "mo_no", 105));
            dgvPreview.Columns.Add(CreateTextColumn("Lot", "Lot", 55));
            dgvPreview.Columns.Add(CreateTextColumn("IntputDatetimeDisplay", "intput_datetime", 120));
            dgvPreview.Columns.Add(CreateTextColumn("ScanDatetimeDisplay", "scan_datetime", 170));
            dgvPreview.Columns.Add(CreateTextColumn("InvLocId", "inv_loc_id", 85));
            dgvPreview.Columns.Add(CreateTextColumn("Status", "status", 65));
            dgvPreview.Columns.Add(CreateTextColumn("Pn", "pn", 180));

            dgvErrors.AutoGenerateColumns = false;
            dgvErrors.Columns.Clear();
            dgvErrors.Columns.Add(CreateTextColumn("Index", "項次", 60));
            dgvErrors.Columns.Add(CreateTextColumn("LineNumberDisplay", "檔案行號", 85));
            dgvErrors.Columns.Add(CreateTextColumn("Content", "問題序號 / 內容", 180));
            dgvErrors.Columns.Add(CreateTextColumn("Category", "錯誤分類", 110));
            var msgCol = CreateTextColumn("Message", "詳細問題說明與處理建議", 500);
            msgCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgvErrors.Columns.Add(msgCol);
        }

        private static DataGridViewTextBoxColumn CreateTextColumn(string dataPropertyName, string headerText, int minWidth)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = dataPropertyName,
                HeaderText = headerText,
                MinimumWidth = minWidth,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
        }

        private static void EnableDoubleBuffered(DataGridView dgv)
        {
            PropertyInfo prop = typeof(DataGridView).GetProperty(
                "DoubleBuffered",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (prop != null)
            {
                prop.SetValue(dgv, true, null);
            }
        }

        private void txtMoNo_TextChanged(object sender, EventArgs e)
        {
            if (_suppressInvalidation)
            {
                return;
            }

            // 貼上時自動清除換行符與首尾空白
            string raw = txtMoNo.Text;
            string cleaned = raw.Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
            if (!string.Equals(raw, cleaned, StringComparison.Ordinal))
            {
                _suppressInvalidation = true;
                int selStart = Math.Min(txtMoNo.SelectionStart, cleaned.Length);
                txtMoNo.Text = cleaned;
                txtMoNo.SelectionStart = selStart;
                _suppressInvalidation = false;
            }

            UpdateRouteBadge();
            InvalidatePrecheckIfNeeded("工令條件已變更，請重新點擊「1. 預檢並預覽」。");
        }

        private void cboSheet_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressInvalidation)
            {
                return;
            }

            InvalidatePrecheckIfNeeded("工作表已切換，請重新點擊「1. 預檢並預覽」。");
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            if (_isBusy)
            {
                return;
            }

            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "選擇序號清單檔案";
                dlg.Filter = "支援的序號檔案 (*.xlsx;*.xls;*.xlsm;*.xlsb;*.txt;*.csv;*.tsv)|*.xlsx;*.xls;*.xlsm;*.xlsb;*.txt;*.csv;*.tsv|Excel 檔案 (*.xlsx;*.xls;*.xlsm;*.xlsb)|*.xlsx;*.xls;*.xlsm;*.xlsb|文字與分隔檔 (*.txt;*.csv;*.tsv)|*.txt;*.csv;*.tsv|所有檔案 (*.*)|*.*";
                dlg.CheckFileExists = true;
                dlg.Multiselect = false;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadSelectedFile(dlg.FileName);
                }
            }
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (_isBusy)
            {
                e.Effect = DragDropEffects.None;
                return;
            }

            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (_isBusy || e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return;
            }

            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0 && !string.IsNullOrWhiteSpace(files[0]))
            {
                LoadSelectedFile(files[0]);
            }
        }

        private void LoadSelectedFile(string filePath)
        {
            _suppressInvalidation = true;
            try
            {
                txtFilePath.Text = filePath;
                cboSheet.Items.Clear();

                FileInspectionResult inspection = _importService.InspectFile(filePath);
                if (!inspection.IsSuccess)
                {
                    cboSheet.Items.Add("(無法讀取)");
                    cboSheet.SelectedIndex = 0;
                    cboSheet.Enabled = false;

                    _currentPrecheck = null;
                    _currentIssues = new List<ValidationIssue> { inspection.Error };
                    _currentIssues[0].Index = 1;
                    BindIssues(_currentIssues);
                    BindPreview(new List<WipImportRow>());
                    ClearMoMasterDisplay();
                    btnImport.Enabled = false;
                    SetBannerError("✖ 檔案讀取異常：" + inspection.Error.Message);
                    tabMain.SelectedTab = tabErrors;
                    UpdateLastAction("檔案讀取失敗");
                    return;
                }

                foreach (string sheet in inspection.SheetNames)
                {
                    cboSheet.Items.Add(sheet);
                }

                if (cboSheet.Items.Count > 0)
                {
                    cboSheet.SelectedIndex = 0;
                }

                cboSheet.Enabled = inspection.IsExcel;
            }
            finally
            {
                _suppressInvalidation = false;
            }

            InvalidatePrecheck("已載入檔案，請點擊「1. 預檢並預覽」進行資料檢查。");
            UpdateLastAction("已選擇檔案：" + Path.GetFileName(filePath));
        }

        private async void btnValidate_Click(object sender, EventArgs e)
        {
            await RunPrecheckWorkflowAsync();
        }

        private async Task RunPrecheckWorkflowAsync()
        {
            if (_isBusy)
            {
                return;
            }

            SetBusyState(true, "正在執行預檢...");
            _currentPrecheck = null;
            _currentIssues = new List<ValidationIssue>();
            btnImport.Enabled = false;
            btnExportErrors.Enabled = false;
            ClearMoMasterDisplay();
            BindPreview(new List<WipImportRow>());
            BindIssues(_currentIssues);

            string rawMoNo = txtMoNo.Text;
            string filePath = txtFilePath.Text;
            string sheetName = cboSheet.Enabled && cboSheet.SelectedItem != null
                ? cboSheet.SelectedItem.ToString()
                : null;

            var progress = new Progress<string>(msg =>
            {
                SetBannerRunning(msg);
                UpdateLastAction(msg);
            });

            try
            {
                PrecheckResult result = await _importService.RunPrecheckAsync(
                    rawMoNo,
                    filePath,
                    sheetName,
                    progress,
                    CancellationToken.None);

                _currentPrecheck = result;
                _currentIssues = result.Issues;

                DisplayMoMasterInfo(result);
                BindPreview(result.PreviewRows);
                BindIssues(result.Issues);

                if (result.IsSuccess)
                {
                    btnImport.Enabled = true;
                    tabMain.SelectedTab = tabPreview;
                    SetBannerSuccess(string.Format(
                        "✔ 預檢通過！共 {0} 筆序號可安全匯入 {1}，請核對下方預覽資料後點擊「2. 確認匯入 WIP」。",
                        result.PreviewRows.Count,
                        result.Route.WipTableFullName));
                    UpdateLastAction(string.Format("預檢通過（{0} 筆待匯入）", result.PreviewRows.Count));
                }
                else
                {
                    btnImport.Enabled = false;
                    tabMain.SelectedTab = tabErrors;
                    SetBannerError(string.Format(
                        "✖ 預檢未通過：共發現 {0} 項問題（詳見下方「問題定位明細」頁籤），已攔截匯入！",
                        result.Issues.Count));
                    UpdateLastAction(string.Format("預檢未通過（發現 {0} 項問題）", result.Issues.Count));
                }
            }
            catch (Exception ex)
            {
                _logger.Error("預檢過程發生未預期例外", ex);
                var issue = new ValidationIssue(
                    null,
                    rawMoNo,
                    "系統異常",
                    string.Format("【預檢發生未預期異常】{0}（詳細資訊請檢視日誌：{1}）", ex.Message, _logger.CurrentLogFilePath))
                {
                    Index = 1
                };
                _currentIssues = new List<ValidationIssue> { issue };
                BindIssues(_currentIssues);
                tabMain.SelectedTab = tabErrors;
                SetBannerError("✖ 預檢發生未預期異常，已中止操作。");
                UpdateLastAction("預檢失敗");
            }
            finally
            {
                SetBusyState(false, null);
                btnImport.Enabled = _currentPrecheck != null && _currentPrecheck.IsSuccess;
                btnExportErrors.Enabled = _currentIssues != null && _currentIssues.Count > 0;
            }
        }

        private async void btnImport_Click(object sender, EventArgs e)
        {
            await RunImportWorkflowAsync();
        }

        private async Task RunImportWorkflowAsync()
        {
            if (_isBusy || _currentPrecheck == null || !_currentPrecheck.IsSuccess)
            {
                return;
            }

            PrecheckResult precheck = _currentPrecheck;
            WipImportRow firstRow = precheck.PreviewRows[0];

            string confirmText = string.Format(
                "請再次核對以下匯入資訊，確認無誤後將以單一交易批次寫入資料庫：\r\n\r\n" +
                "• 目標資料表：{0}\r\n" +
                "• 虛擬工令：{1}\r\n" +
                "• 機種 (model)：{2}\r\n" +
                "• 料號 (pn)：{3}\r\n" +
                "• 掃描時間 (scan_datetime)：{4}\r\n" +
                "• 固定欄位：sn_st_prop = {5}, Lot = {6}, inv_loc_id = {7}, status = {8}, routefrom = NULL, intput_datetime = NULL\r\n" +
                "• 即將匯入總筆數：{9} 筆\r\n\r\n" +
                "是否確定立即匯入？",
                precheck.Route.WipTableFullName,
                precheck.MoRecord.MoNo,
                precheck.MoRecord.Model,
                precheck.MoRecord.FicSku,
                firstRow.ScanDatetimeDisplay,
                firstRow.SnStProp,
                firstRow.Lot,
                firstRow.InvLocId,
                firstRow.Status,
                precheck.PreviewRows.Count);

            DialogResult confirm = MessageBox.Show(
                this,
                confirmText,
                "確認匯入 WIP",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            SetBusyState(true, "正在執行資料庫交易寫入...");
            SetBannerRunning("正在執行資料庫交易寫入，請勿關閉程式...");

            try
            {
                int insertedCount = await _importService.ExecuteImportAsync(precheck, CancellationToken.None);

                // 匯入成功後立即使舊預檢結果失效，防止誤觸重複匯入
                _currentPrecheck = null;
                btnImport.Enabled = false;

                string successMsg = string.Format(
                    "✔ 匯入成功！已安全寫入 {0} 筆序號至 {1}（工令：{2}）。",
                    insertedCount,
                    precheck.Route.WipTableFullName,
                    precheck.MoRecord.MoNo);

                SetBannerSuccess(successMsg);
                UpdateLastAction(string.Format("匯入成功：{0} 筆 → {1}", insertedCount, precheck.Route.WipTableFullName));

                MessageBox.Show(
                    this,
                    string.Format(
                        "匯入作業已完成！\r\n\r\n" +
                        "• 目標資料表：{0}\r\n" +
                        "• 虛擬工令：{1}\r\n" +
                        "• 機種：{2}\r\n" +
                        "• 料號：{3}\r\n" +
                        "• 實際成功寫入：{4} 筆",
                        precheck.Route.WipTableFullName,
                        precheck.MoRecord.MoNo,
                        precheck.MoRecord.Model,
                        precheck.MoRecord.FicSku,
                        insertedCount),
                    "匯入成功回執",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (WipDatabaseException ex)
            {
                _currentPrecheck = null;
                btnImport.Enabled = false;

                var issue = new ValidationIssue(null, precheck.MoRecord.MoNo, "匯入寫入失敗", ex.FriendlyMessage)
                {
                    Index = 1
                };
                _currentIssues = new List<ValidationIssue> { issue };
                BindIssues(_currentIssues);
                tabMain.SelectedTab = tabErrors;

                SetBannerError("✖ " + ex.FriendlyMessage);
                UpdateLastAction("匯入失敗（已安全回滾）");

                MessageBox.Show(
                    this,
                    ex.FriendlyMessage,
                    "匯入失敗（已回滾）",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _logger.Error("匯入流程發生未預期錯誤", ex);
                _currentPrecheck = null;
                btnImport.Enabled = false;

                string errMsg = string.Format(
                    "【匯入發生未預期異常】{0}\r\n詳細資訊請檢視日誌檔：{1}",
                    ex.Message,
                    _logger.CurrentLogFilePath);

                SetBannerError("✖ 匯入發生未預期異常，請檢視錯誤訊息與日誌。");
                UpdateLastAction("匯入異常");

                MessageBox.Show(this, errMsg, "匯入異常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusyState(false, null);
                btnImport.Enabled = _currentPrecheck != null && _currentPrecheck.IsSuccess;
                btnExportErrors.Enabled = _currentIssues != null && _currentIssues.Count > 0;
            }
        }

        private void btnExportErrors_Click(object sender, EventArgs e)
        {
            if (_currentIssues == null || _currentIssues.Count == 0)
            {
                return;
            }

            using (var dlg = new SaveFileDialog())
            {
                dlg.Title = "匯出錯誤清單";
                dlg.Filter = "CSV 檔案 (*.csv)|*.csv";
                dlg.FileName = string.Format("匯入錯誤明細_{0:yyyyMMdd_HHmmss}.csv", DateTime.Now);

                if (dlg.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("項次,檔案行號,問題序號/內容,錯誤分類,詳細問題說明與處理建議");
                    foreach (ValidationIssue issue in _currentIssues)
                    {
                        sb.Append(issue.Index).Append(',')
                          .Append(EscapeCsv(issue.LineNumberDisplay)).Append(',')
                          .Append(EscapeCsv(issue.Content)).Append(',')
                          .Append(EscapeCsv(issue.Category)).Append(',')
                          .Append(EscapeCsv(issue.Message)).AppendLine();
                    }

                    // 使用 UTF-8 BOM 確保 Excel 直接點擊開啟繁體中文不亂碼
                    File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                    UpdateLastAction("已匯出錯誤清單：" + Path.GetFileName(dlg.FileName));
                    MessageBox.Show(
                        this,
                        "錯誤清單已成功匯出至：\r\n" + dlg.FileName,
                        "匯出完成",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    _logger.Error("匯出錯誤清單失敗", ex);
                    MessageBox.Show(
                        this,
                        "【匯出失敗】無法儲存檔案：" + ex.Message,
                        "匯出失敗",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            if (_isBusy)
            {
                return;
            }

            _suppressInvalidation = true;
            try
            {
                txtMoNo.Clear();
                txtFilePath.Clear();
                cboSheet.Items.Clear();
                cboSheet.Enabled = false;
            }
            finally
            {
                _suppressInvalidation = false;
            }

            _currentPrecheck = null;
            _currentIssues = new List<ValidationIssue>();
            btnImport.Enabled = false;
            btnExportErrors.Enabled = false;
            ClearMoMasterDisplay();
            BindPreview(new List<WipImportRow>());
            BindIssues(_currentIssues);
            UpdateRouteBadge();
            tabMain.SelectedTab = tabPreview;
            SetBannerInfo("已清空重置。請輸入虛擬工令並選擇序號檔案，點擊「1. 預檢並預覽」。");
            UpdateLastAction("已清空重置");
            txtMoNo.Focus();
        }

        private void btnOpenLogDir_Click(object sender, EventArgs e)
        {
            if (_logger == null)
            {
                return;
            }

            try
            {
                if (!Directory.Exists(_logger.LogDirectory))
                {
                    Directory.CreateDirectory(_logger.LogDirectory);
                }

                Process.Start("explorer.exe", _logger.LogDirectory);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "無法開啟日誌資料夾：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateRouteBadge()
        {
            string mo = MoRouteResolver.NormalizeMoNo(txtMoNo.Text);
            if (string.IsNullOrEmpty(mo))
            {
                lblRouteBadge.Text = "請輸入 A 或 B 開頭工令";
                lblRouteBadge.BackColor = Color.FromArgb(240, 242, 245);
                lblRouteBadge.ForeColor = Color.FromArgb(100, 110, 125);
                return;
            }

            if (MoRouteResolver.TryResolve(mo, out MoRouteMetadata route))
            {
                if (route.RouteType == MoRouteType.Smt)
                {
                    lblRouteBadge.Text = "SMT 工令 → 目標庫：FIC_SMT_DB";
                    lblRouteBadge.BackColor = Color.FromArgb(13, 110, 253);
                    lblRouteBadge.ForeColor = Color.White;
                }
                else
                {
                    lblRouteBadge.Text = "MI 工令 → 目標庫：FIC_MI_DB";
                    lblRouteBadge.BackColor = Color.FromArgb(13, 148, 136);
                    lblRouteBadge.ForeColor = Color.White;
                }
            }
            else
            {
                lblRouteBadge.Text = "前綴錯誤（僅限 A 或 B 開頭）";
                lblRouteBadge.BackColor = Color.FromArgb(220, 53, 69);
                lblRouteBadge.ForeColor = Color.White;
            }
        }

        private void InvalidatePrecheckIfNeeded(string message)
        {
            if (_currentPrecheck != null || (_currentIssues != null && _currentIssues.Count > 0))
            {
                InvalidatePrecheck(message);
            }
        }

        private void InvalidatePrecheck(string message)
        {
            _currentPrecheck = null;
            btnImport.Enabled = false;
            SetBannerInfo(message);
        }

        private void DisplayMoMasterInfo(PrecheckResult result)
        {
            SetInfoLabelValue(lblTargetTableVal, result.Route != null ? result.Route.WipTableFullName : "-");
            SetInfoLabelValue(lblValidCountVal, result.IsSuccess ? result.PreviewRows.Count.ToString("N0", CultureInfo.InvariantCulture) + " 筆" : "0 筆");

            if (result.MoRecord != null)
            {
                SetInfoLabelValue(lblMoNoVal, result.MoRecord.MoNo ?? "-");
                SetInfoLabelValue(lblModelVal, result.MoRecord.Model ?? "-");
                SetInfoLabelValue(lblPnVal, result.MoRecord.FicSku ?? "-");
                SetInfoLabelValue(
                    lblScanDateVal,
                    result.MoRecord.KeyinDate.HasValue
                        ? result.MoRecord.KeyinDate.Value.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                        : "-");
            }
            else
            {
                SetInfoLabelValue(lblMoNoVal, "-");
                SetInfoLabelValue(lblModelVal, "-");
                SetInfoLabelValue(lblPnVal, "-");
                SetInfoLabelValue(lblScanDateVal, "-");
            }
        }

        private void ClearMoMasterDisplay()
        {
            SetInfoLabelValue(lblTargetTableVal, "-");
            SetInfoLabelValue(lblMoNoVal, "-");
            SetInfoLabelValue(lblValidCountVal, "-");
            SetInfoLabelValue(lblModelVal, "-");
            SetInfoLabelValue(lblPnVal, "-");
            SetInfoLabelValue(lblScanDateVal, "-");
        }

        private void SetInfoLabelValue(Label label, string text)
        {
            string value = string.IsNullOrEmpty(text) ? "-" : text;
            label.Text = value;
            if (toolTipMain != null)
            {
                toolTipMain.SetToolTip(label, value == "-" ? string.Empty : value);
            }
        }

        private void BindPreview(List<WipImportRow> rows)
        {
            dgvPreview.DataSource = null;
            dgvPreview.DataSource = rows;
            tabPreview.Text = rows.Count > 0
                ? string.Format("待匯入資料預覽 ({0})", rows.Count)
                : "待匯入資料預覽";
        }

        private void BindIssues(List<ValidationIssue> issues)
        {
            dgvErrors.DataSource = null;
            dgvErrors.DataSource = issues;
            tabErrors.Text = issues.Count > 0
                ? string.Format("問題定位明細 ({0})", issues.Count)
                : "問題定位明細";
            btnExportErrors.Enabled = issues.Count > 0;
        }

        private void SetBusyState(bool busy, string statusText)
        {
            _isBusy = busy;
            txtMoNo.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            cboSheet.Enabled = !busy && cboSheet.Items.Count > 0 && !string.Equals(cboSheet.Items[0].ToString(), "(文字檔)", StringComparison.Ordinal) && !string.Equals(cboSheet.Items[0].ToString(), "(無法讀取)", StringComparison.Ordinal);
            btnValidate.Enabled = !busy;
            btnReset.Enabled = !busy;
            if (busy)
            {
                btnImport.Enabled = false;
                btnExportErrors.Enabled = false;
            }

            progressBar.Visible = busy;
            progressBar.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;

            if (!string.IsNullOrEmpty(statusText))
            {
                UpdateLastAction(statusText);
            }
        }

        private void SetBannerInfo(string text)
        {
            pnlBanner.BackColor = Color.FromArgb(232, 240, 254);
            lblBanner.ForeColor = Color.FromArgb(26, 62, 114);
            lblBanner.Text = text;
            SetBannerToolTip(text);
        }

        private void SetBannerRunning(string text)
        {
            pnlBanner.BackColor = Color.FromArgb(255, 243, 205);
            lblBanner.ForeColor = Color.FromArgb(133, 100, 4);
            lblBanner.Text = text;
            SetBannerToolTip(text);
        }

        private void SetBannerSuccess(string text)
        {
            pnlBanner.BackColor = Color.FromArgb(209, 231, 221);
            lblBanner.ForeColor = Color.FromArgb(15, 81, 50);
            lblBanner.Text = text;
            SetBannerToolTip(text);
        }

        private void SetBannerError(string text)
        {
            pnlBanner.BackColor = Color.FromArgb(248, 215, 218);
            lblBanner.ForeColor = Color.FromArgb(132, 32, 41);
            lblBanner.Text = text;
            SetBannerToolTip(text);
        }

        private void SetBannerToolTip(string text)
        {
            if (toolTipMain != null)
            {
                toolTipMain.SetToolTip(lblBanner, text ?? string.Empty);
            }
        }

        private void UpdateLastAction(string summary)
        {
            lblLastAction.Text = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, summary);
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            bool mustQuote = value.IndexOf(',') >= 0
                || value.IndexOf('"') >= 0
                || value.IndexOf('\r') >= 0
                || value.IndexOf('\n') >= 0;

            if (!mustQuote)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
