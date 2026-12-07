namespace MoImport
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.tlpMain = new System.Windows.Forms.TableLayoutPanel();
            this.grpInput = new System.Windows.Forms.GroupBox();
            this.tlpInput = new System.Windows.Forms.TableLayoutPanel();
            this.lblMoTitle = new System.Windows.Forms.Label();
            this.flpMoRow = new System.Windows.Forms.FlowLayoutPanel();
            this.txtMoNo = new System.Windows.Forms.TextBox();
            this.lblRouteBadge = new System.Windows.Forms.Label();
            this.lblFileTitle = new System.Windows.Forms.Label();
            this.tlpFileRow = new System.Windows.Forms.TableLayoutPanel();
            this.txtFilePath = new System.Windows.Forms.TextBox();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.lblSheetTitle = new System.Windows.Forms.Label();
            this.cboSheet = new System.Windows.Forms.ComboBox();
            this.grpMoInfo = new System.Windows.Forms.GroupBox();
            this.tlpMoInfoOuter = new System.Windows.Forms.TableLayoutPanel();
            this.tlpMoInfoGrid = new System.Windows.Forms.TableLayoutPanel();
            this.lblTargetTableCap = new System.Windows.Forms.Label();
            this.lblTargetTableVal = new System.Windows.Forms.Label();
            this.lblMoNoCap = new System.Windows.Forms.Label();
            this.lblMoNoVal = new System.Windows.Forms.Label();
            this.lblValidCountCap = new System.Windows.Forms.Label();
            this.lblValidCountVal = new System.Windows.Forms.Label();
            this.lblModelCap = new System.Windows.Forms.Label();
            this.lblModelVal = new System.Windows.Forms.Label();
            this.lblPnCap = new System.Windows.Forms.Label();
            this.lblPnVal = new System.Windows.Forms.Label();
            this.lblScanDateCap = new System.Windows.Forms.Label();
            this.lblScanDateVal = new System.Windows.Forms.Label();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnValidate = new System.Windows.Forms.Button();
            this.btnImport = new System.Windows.Forms.Button();
            this.btnExportErrors = new System.Windows.Forms.Button();
            this.btnReset = new System.Windows.Forms.Button();
            this.pnlBanner = new System.Windows.Forms.Panel();
            this.lblBanner = new System.Windows.Forms.Label();
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tabPreview = new System.Windows.Forms.TabPage();
            this.dgvPreview = new System.Windows.Forms.DataGridView();
            this.tabErrors = new System.Windows.Forms.TabPage();
            this.dgvErrors = new System.Windows.Forms.DataGridView();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblDbServer = new System.Windows.Forms.ToolStripStatusLabel();
            this.progressBar = new System.Windows.Forms.ToolStripProgressBar();
            this.lblLastAction = new System.Windows.Forms.ToolStripStatusLabel();
            this.btnOpenLogDir = new System.Windows.Forms.ToolStripStatusLabel();
            this.tlpMain.SuspendLayout();
            this.grpInput.SuspendLayout();
            this.tlpInput.SuspendLayout();
            this.flpMoRow.SuspendLayout();
            this.tlpFileRow.SuspendLayout();
            this.grpMoInfo.SuspendLayout();
            this.tlpMoInfoOuter.SuspendLayout();
            this.tlpMoInfoGrid.SuspendLayout();
            this.flpActions.SuspendLayout();
            this.pnlBanner.SuspendLayout();
            this.tabMain.SuspendLayout();
            this.tabPreview.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPreview)).BeginInit();
            this.tabErrors.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvErrors)).BeginInit();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // tlpMain
            // 
            this.tlpMain.ColumnCount = 1;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Controls.Add(this.grpInput, 0, 0);
            this.tlpMain.Controls.Add(this.grpMoInfo, 0, 1);
            this.tlpMain.Controls.Add(this.pnlBanner, 0, 2);
            this.tlpMain.Controls.Add(this.tabMain, 0, 3);
            this.tlpMain.Controls.Add(this.statusStrip, 0, 4);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Location = new System.Drawing.Point(0, 0);
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.Padding = new System.Windows.Forms.Padding(10, 8, 10, 0);
            this.tlpMain.RowCount = 5;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.Size = new System.Drawing.Size(1064, 681);
            this.tlpMain.TabIndex = 0;
            // 
            // grpInput
            // 
            this.grpInput.AutoSize = true;
            this.grpInput.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.grpInput.Controls.Add(this.tlpInput);
            this.grpInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpInput.Location = new System.Drawing.Point(13, 11);
            this.grpInput.Margin = new System.Windows.Forms.Padding(3, 3, 3, 6);
            this.grpInput.Name = "grpInput";
            this.grpInput.Padding = new System.Windows.Forms.Padding(8, 6, 8, 8);
            this.grpInput.Size = new System.Drawing.Size(1038, 100);
            this.grpInput.TabIndex = 0;
            this.grpInput.TabStop = false;
            this.grpInput.Text = "1. 匯入條件設定";
            // 
            // tlpInput
            // 
            this.tlpInput.AutoSize = true;
            this.tlpInput.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.tlpInput.ColumnCount = 2;
            this.tlpInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpInput.Controls.Add(this.lblMoTitle, 0, 0);
            this.tlpInput.Controls.Add(this.flpMoRow, 1, 0);
            this.tlpInput.Controls.Add(this.lblFileTitle, 0, 1);
            this.tlpInput.Controls.Add(this.tlpFileRow, 1, 1);
            this.tlpInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpInput.Location = new System.Drawing.Point(8, 22);
            this.tlpInput.Name = "tlpInput";
            this.tlpInput.RowCount = 2;
            this.tlpInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpInput.Size = new System.Drawing.Size(1022, 70);
            this.tlpInput.TabIndex = 0;
            // 
            // lblMoTitle
            // 
            this.lblMoTitle.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblMoTitle.AutoSize = true;
            this.lblMoTitle.Location = new System.Drawing.Point(3, 9);
            this.lblMoTitle.Margin = new System.Windows.Forms.Padding(3, 6, 6, 6);
            this.lblMoTitle.Name = "lblMoTitle";
            this.lblMoTitle.Size = new System.Drawing.Size(75, 17);
            this.lblMoTitle.TabIndex = 0;
            this.lblMoTitle.Text = "虛擬工令：";
            // 
            // flpMoRow
            // 
            this.flpMoRow.AutoSize = true;
            this.flpMoRow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpMoRow.Controls.Add(this.txtMoNo);
            this.flpMoRow.Controls.Add(this.lblRouteBadge);
            this.flpMoRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpMoRow.Location = new System.Drawing.Point(84, 0);
            this.flpMoRow.Margin = new System.Windows.Forms.Padding(0);
            this.flpMoRow.Name = "flpMoRow";
            this.flpMoRow.Size = new System.Drawing.Size(938, 35);
            this.flpMoRow.TabIndex = 1;
            this.flpMoRow.WrapContents = false;
            // 
            // txtMoNo
            // 
            this.txtMoNo.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtMoNo.Location = new System.Drawing.Point(3, 5);
            this.txtMoNo.Margin = new System.Windows.Forms.Padding(3, 5, 10, 5);
            this.txtMoNo.MaxLength = 20;
            this.txtMoNo.Name = "txtMoNo";
            this.txtMoNo.Size = new System.Drawing.Size(220, 24);
            this.txtMoNo.TabIndex = 0;
            this.txtMoNo.TextChanged += new System.EventHandler(this.txtMoNo_TextChanged);
            // 
            // lblRouteBadge
            // 
            this.lblRouteBadge.AutoSize = true;
            this.lblRouteBadge.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(242)))), ((int)(((byte)(245)))));
            this.lblRouteBadge.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(110)))), ((int)(((byte)(125)))));
            this.lblRouteBadge.Location = new System.Drawing.Point(233, 5);
            this.lblRouteBadge.Margin = new System.Windows.Forms.Padding(0, 5, 3, 5);
            this.lblRouteBadge.Name = "lblRouteBadge";
            this.lblRouteBadge.Padding = new System.Windows.Forms.Padding(10, 4, 10, 4);
            this.lblRouteBadge.Size = new System.Drawing.Size(185, 25);
            this.lblRouteBadge.TabIndex = 1;
            this.lblRouteBadge.Text = "請輸入 A 或 B 開頭工令";
            // 
            // lblFileTitle
            // 
            this.lblFileTitle.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFileTitle.AutoSize = true;
            this.lblFileTitle.Location = new System.Drawing.Point(3, 44);
            this.lblFileTitle.Margin = new System.Windows.Forms.Padding(3, 6, 6, 6);
            this.lblFileTitle.Name = "lblFileTitle";
            this.lblFileTitle.Size = new System.Drawing.Size(75, 17);
            this.lblFileTitle.TabIndex = 2;
            this.lblFileTitle.Text = "序號檔案：";
            // 
            // tlpFileRow
            // 
            this.tlpFileRow.AutoSize = true;
            this.tlpFileRow.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.tlpFileRow.ColumnCount = 4;
            this.tlpFileRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFileRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 118F));
            this.tlpFileRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpFileRow.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 170F));
            this.tlpFileRow.Controls.Add(this.txtFilePath, 0, 0);
            this.tlpFileRow.Controls.Add(this.btnBrowse, 1, 0);
            this.tlpFileRow.Controls.Add(this.lblSheetTitle, 2, 0);
            this.tlpFileRow.Controls.Add(this.cboSheet, 3, 0);
            this.tlpFileRow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFileRow.Location = new System.Drawing.Point(84, 35);
            this.tlpFileRow.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFileRow.Name = "tlpFileRow";
            this.tlpFileRow.RowCount = 1;
            this.tlpFileRow.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpFileRow.Size = new System.Drawing.Size(938, 35);
            this.tlpFileRow.TabIndex = 3;
            // 
            // txtFilePath
            // 
            this.txtFilePath.AllowDrop = true;
            this.txtFilePath.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtFilePath.BackColor = System.Drawing.SystemColors.Window;
            this.txtFilePath.Location = new System.Drawing.Point(3, 5);
            this.txtFilePath.Margin = new System.Windows.Forms.Padding(3, 5, 6, 5);
            this.txtFilePath.Name = "txtFilePath";
            this.txtFilePath.ReadOnly = true;
            this.txtFilePath.Size = new System.Drawing.Size(577, 24);
            this.txtFilePath.TabIndex = 0;
            this.txtFilePath.DragDrop += new System.Windows.Forms.DragEventHandler(this.MainForm_DragDrop);
            this.txtFilePath.DragEnter += new System.Windows.Forms.DragEventHandler(this.MainForm_DragEnter);
            // 
            // btnBrowse
            // 
            this.btnBrowse.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.btnBrowse.Location = new System.Drawing.Point(589, 3);
            this.btnBrowse.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(110, 28);
            this.btnBrowse.TabIndex = 1;
            this.btnBrowse.Text = "瀏覽檔案...";
            this.btnBrowse.UseVisualStyleBackColor = true;
            this.btnBrowse.Click += new System.EventHandler(this.btnBrowse_Click);
            // 
            // lblSheetTitle
            // 
            this.lblSheetTitle.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblSheetTitle.AutoSize = true;
            this.lblSheetTitle.Location = new System.Drawing.Point(710, 9);
            this.lblSheetTitle.Margin = new System.Windows.Forms.Padding(6, 6, 3, 6);
            this.lblSheetTitle.Name = "lblSheetTitle";
            this.lblSheetTitle.Size = new System.Drawing.Size(61, 17);
            this.lblSheetTitle.TabIndex = 2;
            this.lblSheetTitle.Text = "工作表：";
            // 
            // cboSheet
            // 
            this.cboSheet.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.cboSheet.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSheet.Enabled = false;
            this.cboSheet.FormattingEnabled = true;
            this.cboSheet.Location = new System.Drawing.Point(777, 5);
            this.cboSheet.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            this.cboSheet.Name = "cboSheet";
            this.cboSheet.Size = new System.Drawing.Size(158, 25);
            this.cboSheet.TabIndex = 3;
            this.cboSheet.SelectedIndexChanged += new System.EventHandler(this.cboSheet_SelectedIndexChanged);
            // 
            // grpMoInfo
            // 
            this.grpMoInfo.AutoSize = true;
            this.grpMoInfo.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.grpMoInfo.Controls.Add(this.tlpMoInfoOuter);
            this.grpMoInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpMoInfo.Location = new System.Drawing.Point(13, 120);
            this.grpMoInfo.Margin = new System.Windows.Forms.Padding(3, 3, 3, 6);
            this.grpMoInfo.Name = "grpMoInfo";
            this.grpMoInfo.Padding = new System.Windows.Forms.Padding(8, 6, 8, 8);
            this.grpMoInfo.Size = new System.Drawing.Size(1038, 92);
            this.grpMoInfo.TabIndex = 1;
            this.grpMoInfo.TabStop = false;
            this.grpMoInfo.Text = "2. 工令主檔資訊與操作";
            // 
            // tlpMoInfoOuter
            // 
            this.tlpMoInfoOuter.AutoSize = true;
            this.tlpMoInfoOuter.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.tlpMoInfoOuter.ColumnCount = 2;
            this.tlpMoInfoOuter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMoInfoOuter.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoOuter.Controls.Add(this.tlpMoInfoGrid, 0, 0);
            this.tlpMoInfoOuter.Controls.Add(this.flpActions, 1, 0);
            this.tlpMoInfoOuter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMoInfoOuter.Location = new System.Drawing.Point(8, 22);
            this.tlpMoInfoOuter.Name = "tlpMoInfoOuter";
            this.tlpMoInfoOuter.RowCount = 1;
            this.tlpMoInfoOuter.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoOuter.Size = new System.Drawing.Size(1022, 62);
            this.tlpMoInfoOuter.TabIndex = 0;
            // 
            // tlpMoInfoGrid
            // 
            this.tlpMoInfoGrid.AutoSize = true;
            this.tlpMoInfoGrid.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.tlpMoInfoGrid.ColumnCount = 6;
            this.tlpMoInfoGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 36F));
            this.tlpMoInfoGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 34F));
            this.tlpMoInfoGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 30F));
            this.tlpMoInfoGrid.Controls.Add(this.lblTargetTableCap, 0, 0);
            this.tlpMoInfoGrid.Controls.Add(this.lblTargetTableVal, 1, 0);
            this.tlpMoInfoGrid.Controls.Add(this.lblMoNoCap, 2, 0);
            this.tlpMoInfoGrid.Controls.Add(this.lblMoNoVal, 3, 0);
            this.tlpMoInfoGrid.Controls.Add(this.lblValidCountCap, 4, 0);
            this.tlpMoInfoGrid.Controls.Add(this.lblValidCountVal, 5, 0);
            this.tlpMoInfoGrid.Controls.Add(this.lblModelCap, 0, 1);
            this.tlpMoInfoGrid.Controls.Add(this.lblModelVal, 1, 1);
            this.tlpMoInfoGrid.Controls.Add(this.lblPnCap, 2, 1);
            this.tlpMoInfoGrid.Controls.Add(this.lblPnVal, 3, 1);
            this.tlpMoInfoGrid.Controls.Add(this.lblScanDateCap, 4, 1);
            this.tlpMoInfoGrid.Controls.Add(this.lblScanDateVal, 5, 1);
            this.tlpMoInfoGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMoInfoGrid.Location = new System.Drawing.Point(0, 0);
            this.tlpMoInfoGrid.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.tlpMoInfoGrid.Name = "tlpMoInfoGrid";
            this.tlpMoInfoGrid.RowCount = 2;
            this.tlpMoInfoGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMoInfoGrid.Size = new System.Drawing.Size(486, 62);
            this.tlpMoInfoGrid.TabIndex = 0;
            // 
            // lblTargetTableCap
            // 
            this.lblTargetTableCap.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTargetTableCap.AutoSize = true;
            this.lblTargetTableCap.ForeColor = System.Drawing.Color.DimGray;
            this.lblTargetTableCap.Location = new System.Drawing.Point(3, 6);
            this.lblTargetTableCap.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblTargetTableCap.Name = "lblTargetTableCap";
            this.lblTargetTableCap.Size = new System.Drawing.Size(75, 17);
            this.lblTargetTableCap.TabIndex = 0;
            this.lblTargetTableCap.Text = "目標資料表：";
            // 
            // lblTargetTableVal
            // 
            this.lblTargetTableVal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTargetTableVal.AutoSize = true;
            this.lblTargetTableVal.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblTargetTableVal.Location = new System.Drawing.Point(84, 6);
            this.lblTargetTableVal.Margin = new System.Windows.Forms.Padding(3, 6, 10, 6);
            this.lblTargetTableVal.Name = "lblTargetTableVal";
            this.lblTargetTableVal.Size = new System.Drawing.Size(14, 17);
            this.lblTargetTableVal.TabIndex = 1;
            this.lblTargetTableVal.Text = "-";
            // 
            // lblMoNoCap
            // 
            this.lblMoNoCap.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblMoNoCap.AutoSize = true;
            this.lblMoNoCap.ForeColor = System.Drawing.Color.DimGray;
            this.lblMoNoCap.Location = new System.Drawing.Point(175, 6);
            this.lblMoNoCap.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblMoNoCap.Name = "lblMoNoCap";
            this.lblMoNoCap.Size = new System.Drawing.Size(75, 17);
            this.lblMoNoCap.TabIndex = 2;
            this.lblMoNoCap.Text = "標準工令：";
            // 
            // lblMoNoVal
            // 
            this.lblMoNoVal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblMoNoVal.AutoSize = true;
            this.lblMoNoVal.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblMoNoVal.Location = new System.Drawing.Point(256, 6);
            this.lblMoNoVal.Margin = new System.Windows.Forms.Padding(3, 6, 10, 6);
            this.lblMoNoVal.Name = "lblMoNoVal";
            this.lblMoNoVal.Size = new System.Drawing.Size(14, 17);
            this.lblMoNoVal.TabIndex = 3;
            this.lblMoNoVal.Text = "-";
            // 
            // lblValidCountCap
            // 
            this.lblValidCountCap.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblValidCountCap.AutoSize = true;
            this.lblValidCountCap.ForeColor = System.Drawing.Color.DimGray;
            this.lblValidCountCap.Location = new System.Drawing.Point(342, 6);
            this.lblValidCountCap.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblValidCountCap.Name = "lblValidCountCap";
            this.lblValidCountCap.Size = new System.Drawing.Size(75, 17);
            this.lblValidCountCap.TabIndex = 4;
            this.lblValidCountCap.Text = "有效筆數：";
            // 
            // lblValidCountVal
            // 
            this.lblValidCountVal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblValidCountVal.AutoSize = true;
            this.lblValidCountVal.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblValidCountVal.Location = new System.Drawing.Point(423, 6);
            this.lblValidCountVal.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblValidCountVal.Name = "lblValidCountVal";
            this.lblValidCountVal.Size = new System.Drawing.Size(14, 17);
            this.lblValidCountVal.TabIndex = 5;
            this.lblValidCountVal.Text = "-";
            // 
            // lblModelCap
            // 
            this.lblModelCap.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblModelCap.AutoSize = true;
            this.lblModelCap.ForeColor = System.Drawing.Color.DimGray;
            this.lblModelCap.Location = new System.Drawing.Point(3, 35);
            this.lblModelCap.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblModelCap.Name = "lblModelCap";
            this.lblModelCap.Size = new System.Drawing.Size(75, 17);
            this.lblModelCap.TabIndex = 6;
            this.lblModelCap.Text = "機種(model)：";
            // 
            // lblModelVal
            // 
            this.lblModelVal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblModelVal.AutoSize = true;
            this.lblModelVal.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblModelVal.Location = new System.Drawing.Point(84, 35);
            this.lblModelVal.Margin = new System.Windows.Forms.Padding(3, 6, 10, 6);
            this.lblModelVal.Name = "lblModelVal";
            this.lblModelVal.Size = new System.Drawing.Size(14, 17);
            this.lblModelVal.TabIndex = 7;
            this.lblModelVal.Text = "-";
            // 
            // lblPnCap
            // 
            this.lblPnCap.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblPnCap.AutoSize = true;
            this.lblPnCap.ForeColor = System.Drawing.Color.DimGray;
            this.lblPnCap.Location = new System.Drawing.Point(175, 35);
            this.lblPnCap.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblPnCap.Name = "lblPnCap";
            this.lblPnCap.Size = new System.Drawing.Size(75, 17);
            this.lblPnCap.TabIndex = 8;
            this.lblPnCap.Text = "料號(pn)：";
            // 
            // lblPnVal
            // 
            this.lblPnVal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblPnVal.AutoSize = true;
            this.lblPnVal.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblPnVal.Location = new System.Drawing.Point(256, 35);
            this.lblPnVal.Margin = new System.Windows.Forms.Padding(3, 6, 10, 6);
            this.lblPnVal.Name = "lblPnVal";
            this.lblPnVal.Size = new System.Drawing.Size(14, 17);
            this.lblPnVal.TabIndex = 9;
            this.lblPnVal.Text = "-";
            // 
            // lblScanDateCap
            // 
            this.lblScanDateCap.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblScanDateCap.AutoSize = true;
            this.lblScanDateCap.ForeColor = System.Drawing.Color.DimGray;
            this.lblScanDateCap.Location = new System.Drawing.Point(342, 35);
            this.lblScanDateCap.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblScanDateCap.Name = "lblScanDateCap";
            this.lblScanDateCap.Size = new System.Drawing.Size(75, 17);
            this.lblScanDateCap.TabIndex = 10;
            this.lblScanDateCap.Text = "建單時間：";
            // 
            // lblScanDateVal
            // 
            this.lblScanDateVal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblScanDateVal.AutoSize = true;
            this.lblScanDateVal.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.lblScanDateVal.Location = new System.Drawing.Point(423, 35);
            this.lblScanDateVal.Margin = new System.Windows.Forms.Padding(3, 6, 3, 6);
            this.lblScanDateVal.Name = "lblScanDateVal";
            this.lblScanDateVal.Size = new System.Drawing.Size(14, 17);
            this.lblScanDateVal.TabIndex = 11;
            this.lblScanDateVal.Text = "-";
            // 
            // flpActions
            // 
            this.flpActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.flpActions.AutoSize = true;
            this.flpActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpActions.Controls.Add(this.btnValidate);
            this.flpActions.Controls.Add(this.btnImport);
            this.flpActions.Controls.Add(this.btnExportErrors);
            this.flpActions.Controls.Add(this.btnReset);
            this.flpActions.Location = new System.Drawing.Point(496, 8);
            this.flpActions.Margin = new System.Windows.Forms.Padding(0, 6, 0, 6);
            this.flpActions.Name = "flpActions";
            this.flpActions.Size = new System.Drawing.Size(526, 46);
            this.flpActions.TabIndex = 1;
            this.flpActions.WrapContents = false;
            // 
            // btnValidate
            // 
            this.btnValidate.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(102)))), ((int)(((byte)(204)))));
            this.btnValidate.FlatAppearance.BorderSize = 0;
            this.btnValidate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnValidate.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnValidate.ForeColor = System.Drawing.Color.White;
            this.btnValidate.Location = new System.Drawing.Point(4, 4);
            this.btnValidate.Margin = new System.Windows.Forms.Padding(4);
            this.btnValidate.Name = "btnValidate";
            this.btnValidate.Size = new System.Drawing.Size(135, 38);
            this.btnValidate.TabIndex = 0;
            this.btnValidate.Text = "1. 預檢並預覽";
            this.btnValidate.UseVisualStyleBackColor = false;
            this.btnValidate.Click += new System.EventHandler(this.btnValidate_Click);
            // 
            // btnImport
            // 
            this.btnImport.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(135)))), ((int)(((byte)(84)))));
            this.btnImport.Enabled = false;
            this.btnImport.FlatAppearance.BorderSize = 0;
            this.btnImport.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnImport.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnImport.ForeColor = System.Drawing.Color.White;
            this.btnImport.Location = new System.Drawing.Point(147, 4);
            this.btnImport.Margin = new System.Windows.Forms.Padding(4);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(145, 38);
            this.btnImport.TabIndex = 1;
            this.btnImport.Text = "2. 確認匯入 WIP";
            this.btnImport.UseVisualStyleBackColor = false;
            this.btnImport.Click += new System.EventHandler(this.btnImport_Click);
            // 
            // btnExportErrors
            // 
            this.btnExportErrors.Enabled = false;
            this.btnExportErrors.Location = new System.Drawing.Point(300, 4);
            this.btnExportErrors.Margin = new System.Windows.Forms.Padding(4);
            this.btnExportErrors.Name = "btnExportErrors";
            this.btnExportErrors.Size = new System.Drawing.Size(115, 38);
            this.btnExportErrors.TabIndex = 2;
            this.btnExportErrors.Text = "匯出錯誤清單";
            this.btnExportErrors.UseVisualStyleBackColor = true;
            this.btnExportErrors.Click += new System.EventHandler(this.btnExportErrors_Click);
            // 
            // btnReset
            // 
            this.btnReset.Location = new System.Drawing.Point(423, 4);
            this.btnReset.Margin = new System.Windows.Forms.Padding(4);
            this.btnReset.Name = "btnReset";
            this.btnReset.Size = new System.Drawing.Size(95, 38);
            this.btnReset.TabIndex = 3;
            this.btnReset.Text = "清空重置";
            this.btnReset.UseVisualStyleBackColor = true;
            this.btnReset.Click += new System.EventHandler(this.btnReset_Click);
            // 
            // pnlBanner
            // 
            this.pnlBanner.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(240)))), ((int)(((byte)(254)))));
            this.pnlBanner.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlBanner.Controls.Add(this.lblBanner);
            this.pnlBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBanner.Location = new System.Drawing.Point(13, 218);
            this.pnlBanner.Margin = new System.Windows.Forms.Padding(3, 0, 3, 6);
            this.pnlBanner.Name = "pnlBanner";
            this.pnlBanner.Size = new System.Drawing.Size(1038, 40);
            this.pnlBanner.TabIndex = 2;
            // 
            // lblBanner
            // 
            this.lblBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblBanner.Font = new System.Drawing.Font("Microsoft JhengHei UI", 10.5F, System.Drawing.FontStyle.Bold);
            this.lblBanner.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(26)))), ((int)(((byte)(62)))), ((int)(((byte)(114)))));
            this.lblBanner.Location = new System.Drawing.Point(0, 0);
            this.lblBanner.Name = "lblBanner";
            this.lblBanner.Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            this.lblBanner.Size = new System.Drawing.Size(1036, 38);
            this.lblBanner.TabIndex = 0;
            this.lblBanner.Text = "請輸入虛擬工令並選擇序號檔案，點擊「1. 預檢並預覽」檢查資料完整性。";
            this.lblBanner.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // tabMain
            // 
            this.tabMain.Controls.Add(this.tabPreview);
            this.tabMain.Controls.Add(this.tabErrors);
            this.tabMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabMain.Location = new System.Drawing.Point(13, 267);
            this.tabMain.Margin = new System.Windows.Forms.Padding(3, 3, 3, 6);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(1038, 380);
            this.tabMain.TabIndex = 3;
            // 
            // tabPreview
            // 
            this.tabPreview.Controls.Add(this.dgvPreview);
            this.tabPreview.Location = new System.Drawing.Point(4, 26);
            this.tabPreview.Name = "tabPreview";
            this.tabPreview.Padding = new System.Windows.Forms.Padding(4);
            this.tabPreview.Size = new System.Drawing.Size(1030, 350);
            this.tabPreview.TabIndex = 0;
            this.tabPreview.Text = "待匯入資料預覽";
            this.tabPreview.UseVisualStyleBackColor = true;
            // 
            // dgvPreview
            // 
            this.dgvPreview.AllowUserToAddRows = false;
            this.dgvPreview.AllowUserToDeleteRows = false;
            this.dgvPreview.AllowUserToOrderColumns = false;
            this.dgvPreview.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.DisplayedCells;
            this.dgvPreview.BackgroundColor = System.Drawing.SystemColors.Window;
            this.dgvPreview.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.dgvPreview.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPreview.Location = new System.Drawing.Point(4, 4);
            this.dgvPreview.Name = "dgvPreview";
            this.dgvPreview.ReadOnly = true;
            this.dgvPreview.RowHeadersVisible = false;
            this.dgvPreview.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPreview.Size = new System.Drawing.Size(1022, 342);
            this.dgvPreview.TabIndex = 0;
            // 
            // tabErrors
            // 
            this.tabErrors.Controls.Add(this.dgvErrors);
            this.tabErrors.Location = new System.Drawing.Point(4, 26);
            this.tabErrors.Name = "tabErrors";
            this.tabErrors.Padding = new System.Windows.Forms.Padding(4);
            this.tabErrors.Size = new System.Drawing.Size(1030, 350);
            this.tabErrors.TabIndex = 1;
            this.tabErrors.Text = "問題定位明細";
            this.tabErrors.UseVisualStyleBackColor = true;
            // 
            // dgvErrors
            // 
            this.dgvErrors.AllowUserToAddRows = false;
            this.dgvErrors.AllowUserToDeleteRows = false;
            this.dgvErrors.AllowUserToOrderColumns = false;
            this.dgvErrors.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.DisplayedCells;
            this.dgvErrors.BackgroundColor = System.Drawing.SystemColors.Window;
            this.dgvErrors.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.dgvErrors.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvErrors.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvErrors.Location = new System.Drawing.Point(4, 4);
            this.dgvErrors.Name = "dgvErrors";
            this.dgvErrors.ReadOnly = true;
            this.dgvErrors.RowHeadersVisible = false;
            this.dgvErrors.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvErrors.Size = new System.Drawing.Size(1022, 342);
            this.dgvErrors.TabIndex = 0;
            // 
            // statusStrip
            // 
            this.statusStrip.Dock = System.Windows.Forms.DockStyle.Fill;
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblDbServer,
            this.progressBar,
            this.lblLastAction,
            this.btnOpenLogDir});
            this.statusStrip.Location = new System.Drawing.Point(10, 653);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(1044, 28);
            this.statusStrip.SizingGrip = false;
            this.statusStrip.TabIndex = 4;
            // 
            // lblDbServer
            // 
            this.lblDbServer.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Right;
            this.lblDbServer.Name = "lblDbServer";
            this.lblDbServer.Size = new System.Drawing.Size(120, 23);
            this.lblDbServer.Text = "資料庫：10.7.17.4";
            // 
            // progressBar
            // 
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(140, 22);
            this.progressBar.Style = System.Windows.Forms.ProgressBarStyle.Blocks;
            this.progressBar.Visible = false;
            // 
            // lblLastAction
            // 
            this.lblLastAction.Name = "lblLastAction";
            this.lblLastAction.Size = new System.Drawing.Size(674, 23);
            this.lblLastAction.Spring = true;
            this.lblLastAction.Text = "就緒";
            this.lblLastAction.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // btnOpenLogDir
            // 
            this.btnOpenLogDir.IsLink = true;
            this.btnOpenLogDir.Name = "btnOpenLogDir";
            this.btnOpenLogDir.Size = new System.Drawing.Size(100, 23);
            this.btnOpenLogDir.Text = "開啟日誌資料夾";
            this.btnOpenLogDir.Click += new System.EventHandler(this.btnOpenLogDir_Click);
            // 
            // MainForm
            // 
            this.AllowDrop = true;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1064, 681);
            this.Controls.Add(this.tlpMain);
            this.Font = new System.Drawing.Font("Microsoft JhengHei UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(136)));
            this.MinimumSize = new System.Drawing.Size(920, 620);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "虛擬工令序號匯入系統 v1.0";
            this.DragDrop += new System.Windows.Forms.DragEventHandler(this.MainForm_DragDrop);
            this.DragEnter += new System.Windows.Forms.DragEventHandler(this.MainForm_DragEnter);
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.tlpMain.ResumeLayout(false);
            this.tlpMain.PerformLayout();
            this.grpInput.ResumeLayout(false);
            this.grpInput.PerformLayout();
            this.tlpInput.ResumeLayout(false);
            this.tlpInput.PerformLayout();
            this.flpMoRow.ResumeLayout(false);
            this.flpMoRow.PerformLayout();
            this.tlpFileRow.ResumeLayout(false);
            this.tlpFileRow.PerformLayout();
            this.grpMoInfo.ResumeLayout(false);
            this.grpMoInfo.PerformLayout();
            this.tlpMoInfoOuter.ResumeLayout(false);
            this.tlpMoInfoOuter.PerformLayout();
            this.tlpMoInfoGrid.ResumeLayout(false);
            this.tlpMoInfoGrid.PerformLayout();
            this.flpActions.ResumeLayout(false);
            this.pnlBanner.ResumeLayout(false);
            this.tabMain.ResumeLayout(false);
            this.tabPreview.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPreview)).EndInit();
            this.tabErrors.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvErrors)).EndInit();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private System.Windows.Forms.GroupBox grpInput;
        private System.Windows.Forms.TableLayoutPanel tlpInput;
        private System.Windows.Forms.Label lblMoTitle;
        private System.Windows.Forms.FlowLayoutPanel flpMoRow;
        private System.Windows.Forms.TextBox txtMoNo;
        private System.Windows.Forms.Label lblRouteBadge;
        private System.Windows.Forms.Label lblFileTitle;
        private System.Windows.Forms.TableLayoutPanel tlpFileRow;
        private System.Windows.Forms.TextBox txtFilePath;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblSheetTitle;
        private System.Windows.Forms.ComboBox cboSheet;
        private System.Windows.Forms.GroupBox grpMoInfo;
        private System.Windows.Forms.TableLayoutPanel tlpMoInfoOuter;
        private System.Windows.Forms.TableLayoutPanel tlpMoInfoGrid;
        private System.Windows.Forms.Label lblTargetTableCap;
        private System.Windows.Forms.Label lblTargetTableVal;
        private System.Windows.Forms.Label lblMoNoCap;
        private System.Windows.Forms.Label lblMoNoVal;
        private System.Windows.Forms.Label lblValidCountCap;
        private System.Windows.Forms.Label lblValidCountVal;
        private System.Windows.Forms.Label lblModelCap;
        private System.Windows.Forms.Label lblModelVal;
        private System.Windows.Forms.Label lblPnCap;
        private System.Windows.Forms.Label lblPnVal;
        private System.Windows.Forms.Label lblScanDateCap;
        private System.Windows.Forms.Label lblScanDateVal;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnValidate;
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Button btnExportErrors;
        private System.Windows.Forms.Button btnReset;
        private System.Windows.Forms.Panel pnlBanner;
        private System.Windows.Forms.Label lblBanner;
        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tabPreview;
        private System.Windows.Forms.DataGridView dgvPreview;
        private System.Windows.Forms.TabPage tabErrors;
        private System.Windows.Forms.DataGridView dgvErrors;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblDbServer;
        private System.Windows.Forms.ToolStripProgressBar progressBar;
        private System.Windows.Forms.ToolStripStatusLabel lblLastAction;
        private System.Windows.Forms.ToolStripStatusLabel btnOpenLogDir;
    }
}
