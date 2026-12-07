# 虛擬工令序號匯入系統（Mo_import）定稿設計與實施交接方案

> **交接狀態**：設計已定稿，待新對話執行專案初始化、程式碼實作與單元測試驗證。  
> **工作區路徑**：`c:\XDF\project\Mo_import`  
> **目標語系**：**全繁體中文（zh-TW）**（所有介面文字、狀態橫幅、對話框彈窗、錯誤明細、匯出報表與日誌均須使用繁體中文）。

---

## 1. 專案目標與技術規格

1. **業務背景**：使用者選擇一份包含序號（SN，Serial Number）清單的檔案（Excel 或純文字檔等），並輸入一個「虛擬工令號碼（MO，Manufacturing Order）」。點擊預檢與匯入後，依工令首字母自動從對應資料庫的 `MO` 表帶出主檔欄位，組裝成與序號數量一致的 11 欄資料，安全原子寫入對應資料庫的 `WIP`（Work In Process，在製品）表。
2. **技術棧與相容性要求**：
   - **開發語言與框架**：C# Windows Forms（WinForms），目標框架 **`.NET Framework 4.7.2`**（於 `App.config` 配置支援 `4.7.2` / `4.8` / `4.8.1`，確保在 `.NET Framework 4.8` 環境 100% 原生執行且向下相容舊版產線系統）。
   - **平台目標**：`AnyCPU`，純託管依賴，**嚴禁使用 `Microsoft.ACE.OLEDB` 或 `Office.Interop`**（避免產線電腦未安裝 Office 或 32/64 位元驅動衝突）。
   - **Excel 解析套件**：NuGet 套件 `ExcelDataReader` 與 `ExcelDataReader.DataSet`（原生支援 `.xls` 97-2003 二進位格式及 `.xlsx` / `.xlsm` / `.xlsb` OpenXML 格式）。
   - **資料庫連線來源**：複用參考專案 `C:\XDF\project\通用\DR-NBC2022\Scan_Main.vb` 第 1303–1306 行 `Connect_DataBase()` 中的 SQL Server 連線參數（伺服器 `10.7.17.4`，分別對應 `FIC_SMT_DB` 與 `FIC_MI_DB`），將連線字串配置於 `App.config` 的 `<connectionStrings>` 中（附加 `Connect Timeout=8`），**實作時請直接從該參考檔案讀取連線參數寫入 `App.config`，勿硬編碼於 C# 原始碼中**。

---

## 2. 實庫結構核實結果與欄位映射規範（已唯讀實測核對）

### 2.1 工令路由規則
- 工令輸入框設定 `CharacterCasing = CharacterCasing.Upper`，並在輸入/貼上時自動去除首尾空白與換行符。
- **`A` 開頭（SMT 工令）**：
  - 查詢主檔：`FIC_SMT_DB.dbo.MO`
  - 查重與寫入目標：`FIC_SMT_DB.dbo.WIP`（僅檢查 `FIC_SMT_DB.dbo.WIP`，不跨庫查重）
- **`B` 開頭（MI 工令）**：
  - 查詢主檔：`FIC_MI_DB.dbo.MO`
  - 查重與寫入目標：`FIC_MI_DB.dbo.WIP`（僅檢查 `FIC_MI_DB.dbo.WIP`，不跨庫查重）
- **其他字元開頭或空值**：前端直接攔截報錯。

### 2.2 `MO` 表查詢規範（關鍵實測發現）
- **實測關鍵事實**：`FIC_SMT_DB.dbo.MO` 與 `FIC_MI_DB.dbo.MO` 表中**不存在名為 `pn` 的欄位**，料號實際存放在 **`FIC_Sku`** 欄位（例如工令 `B26AQM02-3` 在 `FIC_MI_DB.dbo.MO` 中的實測值：`model = '05-001-02516'`、`Keyin_Date = '2026-11-04 15:50:29.353'`、`FIC_Sku = 'FS-40-30500102516A03'`）。
- **主鍵結構**：`MO` 表主鍵 `PK_MO` 為複合主鍵 `(mo_no, lot)`。
  - 查詢 SQL：`SELECT mo_no, lot, model, Keyin_Date, FIC_Sku FROM dbo.MO WHERE mo_no = @mo_no`
  - 多筆處理：若同一 `mo_no` 返回多筆記錄，若各筆的 `(model, Keyin_Date, FIC_Sku)` 一致或存在唯一 `lot = 'A'` 則優先取 `lot = 'A'`；若多筆記錄的 `model` 或 `FIC_Sku` 互相衝突，則報錯提示人工確認。
- **工令數量與固定 SN 長度限制**：目前無需校驗 `mo_qty` 工令數量上限，亦不限制固定 12 碼 SN 長度（僅受資料庫欄位物理上限約束）。

### 2.3 `WIP` 表 11 欄結構與精確映射表
> **注意大小寫**：`SqlBulkCopy.ColumnMappings` 必須嚴格按照下表實庫欄位大小寫映射（尤其 `Lot` 首字母大寫、第 7 欄真實名稱確為 **`intput_datetime`**）。

| 序號 | `WIP` 實庫欄位名 | `FIC_SMT_DB..WIP` 型別 | `FIC_MI_DB..WIP` 型別 | 寫入值 / 來源 | 約束與預檢規則 |
| :---: | :--- | :--- | :--- | :--- | :--- |
| 1 | `sn_st_prop` | `varchar(5) NOT NULL` | `varchar(5) NULL` | 固定常數 `` `CA$SG` `` | SMT 與 MI 一致（可於 `App.config` 配置預設值，介面不開放手改） |
| 2 | `routefrom` | `varchar(5) NULL` | `varchar(5) NULL` | `DBNull.Value` (`NULL`) | 寫入資料庫 `NULL` |
| 3 | `sn_no` | `varchar(40) NOT NULL` | `varchar(60) NOT NULL` | 匯入檔案逐行序號（`Trim` 後） | 主鍵 `PK_WIP`；預檢檢查非空、無空白/中文/控制字元、SMT ≤ 40 碼、MI ≤ 60 碼 |
| 4 | `model` | `varchar(50) NOT NULL` | `varchar(50) NULL` | `MO.model` | 預檢強制非空且 ≤ 50 碼 |
| 5 | `mo_no` | `varchar(10) NOT NULL` | `varchar(10) NULL` | `MO.mo_no`（回填主檔標準值） | 預檢強制非空且 ≤ 10 碼 |
| 6 | `Lot` | `varchar(1) NULL` | `varchar(1) NULL` | 固定常數 `'A'` | SMT 與 MI 一致 |
| 7 | `intput_datetime` | `datetime NULL` | `datetime NULL` | `DBNull.Value` (`NULL`) | 真實欄位名為 `intput_datetime`，寫入資料庫 `NULL` |
| 8 | `scan_datetime` | `datetime NOT NULL` | `datetime NULL` | `MO.Keyin_Date` | SMT 為 `NOT NULL`，預檢強制 `MO.Keyin_Date` 不可為 `NULL` |
| 9 | `inv_loc_id` | `varchar(2) NOT NULL` | `varchar(2) NULL` | 固定常數 `'A1'` | SMT 與 MI 一致 |
| 10 | `status` | `varchar(1) NOT NULL` | `varchar(1) NULL` | 固定常數 `'0'` | SMT 與 MI 一致 |
| 11 | `pn` | `varchar(30) NULL` | `varchar(50) NULL` | `MO.FIC_Sku` | 預檢強制非空，且檢查長度（SMT ≤ 30 碼、MI ≤ 50 碼） |

**觸發器核實說明**：已核實 `FIC_SMT_DB..WIP` 無觸發器，`FIC_MI_DB..WIP` 僅有 `AFTER UPDATE` 觸發器（無 `INSERT` 觸發器），使用 `SqlBulkCopy`（預設不開啟 `FireTriggers` 亦可，且必須包在 `SqlTransaction` 內並開啟 `SqlBulkCopyOptions.CheckConstraints`）安全可靠。

---

## 3. 多格式檔案相容與解析規範 (`SnFileParser`)

1. **支援檔案類型**：
   - 試算表：`.xlsx`、`.xls`、`.xlsm`、`.xlsb`
   - 文字與分隔檔：`.txt`、`.csv`、`.tsv`（檔案對話框亦提供 `所有檔案 (*.*)` 選項，對未知純文字副檔名嘗試按文字檔解析；對明確二進位非支援格式如 `.pdf`、`.docx`、`.zip`、`.exe` 明確攔截提示）。
2. **唯讀共享開啟**：一律使用 `new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)`，確保使用者在未關閉 Excel 或記事本的情況下仍能正常讀取，不拋出檔案佔用錯誤。
3. **偽裝 `.xls` 容錯**：產線部分舊系統匯出的 `.xls` 實為 Tab 分隔純文字或 CSV，若 `ExcelReaderFactory.CreateReader` 拋出格式/標頭例外，自動探測是否為純文字內容（不含 `\0` 二進位控制碼）；若是則回退至文字解析器讀取，若為 HTML 表格或損毀二進位則給出精確繁中提示。
4. **字元編碼自動識別（文字檔）**：
   - 優先讀取 BOM（UTF-8 BOM / UTF-16 LE / UTF-16 BE）；
   - 無 BOM 時先以嚴格模式 `new UTF8Encoding(false, throwOnInvalidBytes: true)` 嘗試解碼；失敗則依序相容繁體 Big5（`Encoding.GetEncoding(950)`）與 GB18030（`Encoding.GetEncoding(54936)` / 系統預設 ANSI），確保中文表頭（如 `序號` / `序号`）不亂碼。
5. **表頭與欄位識別規則**：
   - 常見表頭關鍵詞集合（忽略大小寫與首尾空白）：`序號`、`序号`、`SN`、`SN_NO`、`SERIAL`、`SERIAL_NO`、`SERIALNUMBER`、`BARCODE`、`條碼`、`条码`。
   - **單欄情況**（如附件格式：第 1 行 `序号`，第 2 行起每行一個序號 `B902645CY188`）：
     - 若第 1 個非空列命中上述表頭關鍵詞，自動略過第 1 行，資料從第 2 行起算；
     - 若第 1 行未命中表頭關鍵詞，視為無表頭清單，從第 1 行起算。
   - **多欄情況**：
     - 若首行存在唯一命中的序號表頭欄（注意：若同時存在「項次/序號(內容為 1,2,3)」與「SN/條碼」，優先取 `SN`/`SN_NO`/`條碼`；若僅有「序號」且第 2 行內容為純數字流水號 `1` 並伴隨其他未命名欄位，則視為欄位歧義）；
     - 凡無法 100% 唯一確定哪一欄為序號時，**嚴禁盲猜**，直接報錯提示：`【欄位無法唯一識別】檔案包含多個資料欄，請僅保留單一序號欄，或將序號欄標題明確命名為「SN」或「序號」。`
6. **保留原始行號**：每一筆解析出的序號項目必須記錄其在原始 Excel 工作表或文字檔中的**真實 1-based 行號**，以便後續任何報錯都能精確指出「第 X 行」。檔案末尾連續空白列自動忽略；**夾在有效資料中間的空白列**必須記錄行號並作為錯誤報出。

---

## 4. 單頁標準介面規格（WinForms 繁體中文佈局）

遵循 `winforms-expert` 與 `winforms-wpf-ui-flow` 規範：
- `MainForm.Designer.cs` 僅保留純粹的視覺化設計器序列化語句（類別層級控制項欄位、具名事件委派、`SuspendLayout`/`ResumeLayout` 成對平衡，禁止寫業務邏輯或 Lambda），確保 Visual Studio Designer 可正常開啟編輯。
- 字型：`Microsoft JhengHei UI`（微軟正黑體），基礎字級 `9.5pt`；`AutoScaleMode = AutoScaleMode.Font`。
- 視窗預設大小 `1080 × 720`，`MinimumSize = 920 × 620`，`StartPosition = CenterScreen`，標題：`虛擬工令序號匯入系統 v1.0`。

### 主佈局結構（`tlpMain`: `TableLayoutPanel`, 1 欄 × 5 列, `Dock = Fill`, `Padding = 10`）

1. **第 1 列（`SizeType.AutoSize`）— `grpInput`「1. 匯入條件設定」**
   - 內建 `TableLayoutPanel`（2 列）：
     - **第 1 列**：
       - `lblMoTitle`：「虛擬工令：」
       - `txtMoNo`：寬度約 220px，`CharacterCasing = Upper`，`MaxLength = 20`（允許貼上後觸發超長檢查提示）
       - `lblRouteBadge`：動態顯示當前識別結果（未輸入：`請輸入 A 或 B 開頭工令` 灰字；`A` 開頭：`SMT 工令 → 目標庫：FIC_SMT_DB` 藍底白字；`B` 開頭：`MI 工令 → 目標庫：FIC_MI_DB` 綠/青底白字；其他開頭：`前綴錯誤（僅限 A 或 B 開頭）` 紅底白字）
     - **第 2 列**：
       - `lblFileTitle`：「序號檔案：」
       - `txtFilePath`：`Dock = Fill`，`ReadOnly = true`（支援整個視窗與文字框 `AllowDrop = true` 拖曳檔案放入）
       - `btnBrowse`：「瀏覽檔案...」（固定寬度 110px）
       - `lblSheetTitle`：「工作表：」
       - `cboSheet`：`DropDownStyle = DropDownList`（寬度 160px；選擇 Excel 時載入所有工作表名稱，選擇 `.txt`/`.csv` 時顯示 `(文字檔)` 並停用）
2. **第 2 列（`SizeType.AutoSize`）— `grpMoInfo`「2. 工令主檔資訊與操作」**
   - 左側（`Percent 100%`）：2 列 × 3 欄唯讀資訊展示區（標籤 + 加粗數值）：
     - `目標資料表`（如 `FIC_MI_DB.dbo.WIP`） | `標準工令 (mo_no)` | `有效序號筆數`
     - `機種 (model)` | `料號 (pn / FIC_Sku)` | `建單時間 (scan_datetime)`
   - 右側（`AutoSize`）：操作按鈕列（`FlowLayoutPanel`）：
     - `btnValidate`：**「1. 預檢並預覽」**（主按鈕，寬 135 高 38）
     - `btnImport`：**「2. 確認匯入 WIP」**（預設 `Enabled = false`；僅當預檢通過且條件未變動時啟用，寬 145 高 38）
     - `btnExportErrors`：**「匯出錯誤清單」**（預設 `Enabled = false`；當錯誤清單 > 0 筆時啟用，支援另存 `.csv` UTF-8 BOM 方便 Excel 直接打開不亂碼）
     - `btnReset`：**「清空重置」**（寬 95 高 38）
3. **第 3 列（`SizeType.Absolute`, 高度 `44px`）— `pnlBanner` 醒目狀態橫幅**
   - 內含 `lblBanner`（`Dock = Fill`, `TextAlign = MiddleLeft`, `Font = 10.5pt Bold`, 左側留 `Padding`）：
     - **待命狀態**：淺灰藍底，顯示操作指引；
     - **執行中狀態**：淺黃底，顯示目前執行步驟（如 `正在解析檔案...`、`正在查詢工令主檔...`、`正在檢查 WIP 重複序號 (500/800)...`、`正在執行資料庫交易寫入...`）；
     - **預檢通過**：淺綠底深綠字，顯示 `✔ 預檢通過！共 N 筆序號可安全匯入 [目標表]，請核對下方預覽資料後點擊「2. 確認匯入 WIP」。`；
     - **預檢失敗 / 異常**：淺紅底深紅字，顯示 `✖ 預檢未通過：共發現 M 項問題（詳見下方「問題定位明細」頁籤），已攔截匯入！`；
     - **匯入成功**：深綠/亮綠提示 + 彈窗回執。
4. **第 4 列（`SizeType.Percent`, `100%`）— `tabMain` 明細表格區**
   - `tabPreview`「待匯入資料預覽」：`dgvPreview`（`DataGridView`，開啟 `DoubleBuffered` 防止滾動閃爍，唯讀，顯示列號 + `WIP` 完整 11 欄：`sn_st_prop`, `routefrom`, `sn_no`, `model`, `mo_no`, `Lot`, `intput_datetime`, `scan_datetime`, `inv_loc_id`, `status`, `pn`，其中 `NULL` 顯示為 `<NULL>`，`scan_datetime` 格式化為 `yyyy-MM-dd HH:mm:ss.fff`）。
   - `tabErrors`「問題定位明細」：`dgvErrors`（欄位：`項次`、`檔案行號`、`問題序號 / 內容`、`錯誤分類`、`詳細問題說明與處理建議`；支援 Ctrl+C 複製選取列）。
   - 預檢有錯時自動切換至 `tabErrors` 並在標題顯示筆數 `問題定位明細 (M)`；預檢無錯時自動切換至 `tabPreview` 並顯示 `待匯入資料預覽 (N)`。
5. **第 5 列（`SizeType.AutoSize`）— `statusStrip` 底部狀態列**
   - `lblDbServer`：顯示目標資料庫位址（如 `資料庫：10.7.17.4`）
   - `progressBar`：`ToolStripProgressBar`
   - `lblLastAction`：最近操作時間與摘要
   - `btnOpenLogDir`：`ToolStripStatusLabel`（連結樣式 `IsLink = true`，「開啟日誌資料夾」）

### 關鍵防呆互動狀態機
- **變更即失效**：只要 `txtMoNo.TextChanged`、`txtFilePath` 變更或 `cboSheet.SelectedIndexChanged` 觸發，立即將當前預檢結果標記為失效，`btnImport.Enabled = false`，橫幅提示「條件已變更，請重新點擊『1. 預檢並預覽』」，徹底杜絕預檢後偷換工令或檔案直接匯入。

---

## 5. 全鏈路錯誤檢查與繁體中文提示清單（必須全部實作）

所有錯誤均不得直接拋出未處理英文堆栈，須轉譯為明確的繁體中文訊息：

### 5.1 輸入參數級（立即攔截）
1. **未輸入工令** → `【工令未輸入】請先輸入虛擬工令號碼（A 開頭對應 SMT，B 開頭對應 MI）。`
2. **工令前綴錯誤** → `【工令前綴錯誤】目前輸入「{mo}」，工令必須以 A（SMT 工令）或 B（MI 工令）開頭。`
3. **工令長度超過 10 碼** → `【工令長度超限】目前輸入「{mo}」共 {len} 碼，超過資料庫 mo_no 欄位上限（10 碼），請檢查是否輸入有誤。`
4. **工令含空白或控制字元** → `【工令格式異常】工令「{mo}」內部包含空白或非法字元，請重新確認。`
5. **未選擇檔案** → `【未選擇檔案】請先點擊「瀏覽檔案...」或拖曳序號檔案至視窗中。`

### 5.2 檔案解析級
6. **檔案不存在** → `【找不到檔案】路徑「{path}」不存在，請確認檔案是否已被移動、重新命名或刪除。`
7. **副檔名明確不支援** → `【不支援的檔案格式】目前檔案為「{ext}」，請提供 Excel（.xlsx / .xls / .xlsm / .xlsb）或文字檔（.txt / .csv / .tsv）。`
8. **0 Byte 空檔或全空內容** → `【檔案內容為空】檔案「{fileName}」沒有任何有效序號資料（若略過表頭後為 0 筆亦同），請檢查檔案內容是否已儲存。`
9. **Excel 加密保護**（捕獲 `ExcelDataReader.Exceptions.InvalidPasswordException` 等） → `【檔案受密碼保護】無法讀取加密的 Excel 檔案，請先在 Excel 中取消密碼保護或另存為無密碼檔案後再試。`
10. **Excel 結構損毀或 HTML 偽裝** → `【檔案損毀或格式不符】無法解析 Excel 結構（原因：{detail}）。若為系統匯出之網頁格式偽裝 .xls，請用 Excel 打開後「另存新檔」為標準 .xlsx 或 .txt。`
11. **權限不足 / 網路磁碟斷線**（`UnauthorizedAccessException` / `IOException`） → `【檔案讀取失敗】無法存取檔案（原因：{detail}），請確認是否有讀取權限或網路芳鄰/共享磁碟連線是否正常。`
12. **所選工作表無資料** → `【工作表為空】工作表「{sheet}」沒有任何資料，請在「工作表」下拉選單切換正確的工作表，或檢查檔案。`
13. **多欄位歧義** → `【欄位無法唯一識別】偵測到多個資料欄，無法確定哪一欄為序號。請僅保留單一序號欄，或將序號欄第一行標題設為「SN」或「序號」。`

### 5.3 序號明細級（全量掃描，不中斷，全部寫入 `dgvErrors`）
14. **中間空白列** → 行號 `{line}`：`【中間空白列】第 {line} 行為空白列，請檢查是否漏填序號或移除多餘空白列。`
15. **含空白、中文或不可見控制字元**（僅允許 ASCII 可見非空白字元 `0x21..0x7E`） → 行號 `{line}`：`【序號字元異常】「{sn}」包含空白、全形/中文字元或不可見控制字元，請修正。`
16. **序號長度超過目標表上限**（SMT > 40 碼，MI > 60 碼） → 行號 `{line}`：`【序號長度超限】「{sn}」長度為 {len} 碼，超過目標表 {db}..WIP.sn_no 上限（{maxLen} 碼）。`
17. **誤填工令號為序號**（`sn.Equals(moNo, OrdinalIgnoreCase)`） → 行號 `{line}`：`【疑似誤填工令號】第 {line} 行內容「{sn}」與輸入的工令號碼完全相同，請確認是否填錯資料。`
18. **檔案內部重複序號**（忽略大小寫比對 `StringComparer.OrdinalIgnoreCase`，因 SQL Server 預設定序不區分大小寫，`PK_WIP` 會視為重複！） → 行號 `{line}`：`【檔案內序號重複】序號「{sn}」與本檔案第 {firstLine} 行重複（資料庫不區分大小寫），請移除重複項。`

### 5.4 資料庫連線與工令主檔級
19. **SQL 連線逾時 / 伺服器無法連線**（`SqlException` Number `-2`, `2`, `53`, `258`, `10060` 等） → `【資料庫連線失敗】無法連線至伺服器 {server}（錯誤碼：{num}），請檢查電腦是否接入廠區網路、網路線是否鬆動，或聯繫資訊人員。`
20. **SQL 登入驗證失敗 / 無權限**（`SqlException` Number `18456`, `4060`, `229`, `230`） → `【資料庫權限異常】登入資料庫或存取 {db} 失敗（SQL 錯誤碼：{num}），請確認設定檔帳號密碼及資料表權限。`
21. **查無此工令** → `【工令不存在】在 {db}.dbo.MO 中查無工令「{mo}」，請核對工令號碼是否輸入正確，或確認生管是否已建立該工令。`
22. **工令多筆 `lot` 資料衝突** → `【工令主檔歧義】工令「{mo}」在 {db}.dbo.MO 存在多筆不同機種或料號的記錄，無法自動判斷，請聯繫相關人員核實。`
23. **工令關鍵欄位為空**：
    - `model` 為空/空白 → `【工令資料缺失】工令「{mo}」在 {db}.dbo.MO 中的機種（model）為空，無法匯入。`
    - `Keyin_Date` 為 `NULL` → `【工令資料缺失】工令「{mo}」在 {db}.dbo.MO 中的建單時間（Keyin_Date）為空，無法產生 scan_datetime，請先補全工令資料。`
    - `FIC_Sku` 為空/空白 → `【工令資料缺失】工令「{mo}」在 {db}.dbo.MO 中的料號（FIC_Sku）為空，無法寫入 WIP.pn，請先補全工令資料。`
24. **工令料號長度超限**（罕見防禦：若 `MO.FIC_Sku` 長度超過 `WIP.pn` 長度） → `【工令料號超長】工令「{mo}」的料號「{sku}」（{len} 碼）超過 {db}..WIP.pn 欄位上限（{maxPnLen} 碼）。`

### 5.5 WIP 衝突預檢與交易寫入級
25. **所屬 `WIP` 已存在重複序號**：
    - 預檢階段將檔案內所有去重後的有效序號按 **每批 500 筆** 參數化查詢（`SELECT sn_no, mo_no, sn_st_prop FROM dbo.WIP WHERE sn_no IN (@p0, @p1, ...)`，注意 SQL Server 單條命令參數上限為 2100，每批 500 絕對安全且走 `PK_WIP` 主鍵索引極速查詢）。
    - 凡查出已存在者，逐一對照回檔案原始行號列入 `dgvErrors`：
      行號 `{line}`：`【WIP 已存在此序號】序號「{sn}」已存在於 {db}.dbo.WIP（目前所屬工令：{existMo}，站位：{existSt}），禁止重複匯入。`
26. **二次確認與原子交易寫入**：
    - 點擊【2. 確認匯入 WIP】時，先彈出繁體中文確認對話框，明確列出：
      - 目標資料表：`{db}.dbo.WIP`
      - 虛擬工令：`{mo_no}`
      - 機種 (`model`)：`{model}`
      - 料號 (`pn`)：`{pn}`
      - 掃描時間 (`scan_datetime`)：`{scan_datetime:yyyy-MM-dd HH:mm:ss.fff}`
      - 固定欄位：`sn_st_prop = CA$SG`, `Lot = A`, `inv_loc_id = A1`, `status = 0`, `routefrom = NULL`, `intput_datetime = NULL`
      - 即將匯入總筆數：**`{count} 筆`**
    - 確認後開啟 `SqlConnection` → `BeginTransaction(IsolationLevel.ReadCommitted)` → 使用 `SqlBulkCopy(conn, SqlBulkCopyOptions.CheckConstraints, tran)`（`BatchSize = 2000`, `BulkCopyTimeout = 60`）寫入記憶體組裝好的 11 欄 `DataTable` → 寫入後在同一交易內核對實際寫入筆數，完全一致才 `tran.Commit()`。
    - **交易異常全量回滾翻譯**：
      - `SqlException` `2627` / `2601`（主鍵/唯一索引衝突，例如預檢後至點擊匯入期間其他電腦剛寫入同批 SN）→ `Rollback` 後提示：`【匯入中止並已全數回滾】寫入期間偵測到序號在 {db}.dbo.WIP 發生重複主鍵衝突（本次實際寫入 0 筆）。請重新點擊「1. 預檢並預覽」定位具體衝突序號。`
      - `SqlException` `1205`（死結）/ `-2`（執行逾時）→ `Rollback` 後提示：`【資料庫忙碌逾時（已安全回滾）】寫入 {db}.dbo.WIP 時發生鎖定逾時或死結，本次資料已全數回滾（0 筆寫入），請稍候幾秒再重試。`
      - `SqlException` `8152` / `2628`（字串截斷）→ `Rollback` 後提示：`【欄位長度超限（已安全回滾）】寫入時發生欄位截斷錯誤（SQL 錯誤碼：{num}，訊息：{msg}），本次 0 筆寫入。`
      - 其他任何未預期例外 → 確保 `Rollback`，顯示繁體中文錯誤摘要、SQL 錯誤碼與本地日誌檔路徑。

---

## 6. 專案結構與跨對話實施步驟清單

新對話接手實施時，請按以下順序執行：

1. **建立解決方案與專案結構**：
   ```text
   c:\XDF\project\Mo_import\
   ├── DESIGN_PLAN.md                    # 本設計交接文件
   ├── MoImport.sln                      # 解決方案檔
   ├── MoImport\                         # WinForms 主專案 (net472, AnyCPU)
   │   ├── MoImport.csproj               # SDK-style 或標準專案檔 (<TargetFramework>net472</TargetFramework>, <UseWindowsForms>true</UseWindowsForms>)
   │   ├── App.config                    # 讀取 DR-NBC2022\Scan_Main.vb 填入 SMT/MI 連線字串與固定欄位常數
   │   ├── Program.cs                    # 程式進入點、繁體中文文化特性設定、全域例外日誌記錄
   │   ├── MainForm.cs                   # 主視窗互動、非同步預檢/匯入控制與狀態機
   │   ├── MainForm.Designer.cs          # 純 Designer 安全序列化佈局（嚴守 winforms-expert 規範）
   │   ├── Models\
   │   │   ├── MoRouteType.cs            # Smt / Mi 路由列舉與庫表元資料（上限長度等）
   │   │   ├── MoMasterRecord.cs         # MO 表查詢結果模型
   │   │   ├── ParsedSnItem.cs           # 解析出的單筆序號與原始行號
   │   │   ├── WipImportRow.cs           # 對應 WIP 11 欄預覽與匯入模型
   │   │   └── ValidationIssue.cs        # 錯誤定位明細（行號、內容、分類、詳細建議）
   │   └── Services\
   │       ├── SnFileParser.cs           # 多格式檔案解析（ExcelDataReader + 多編碼文字檔 + 偽裝 .xls 容錯）
   │       ├── WipRepository.cs          # MO 查詢、WIP 每批 500 筆查重、SqlBulkCopy 單交易寫入、SqlException 繁中轉譯
   │       ├── MoImportService.cs        # 五階段預檢編排與 DataTable 組裝服務
   │       └── AppLogger.cs              # 本地 Logs\yyyy-MM-dd.log 記錄器（注意脫敏，嚴禁記錄資料庫密碼）
   └── MoImport.Tests\                   # 單元測試專案（驗證解析器與校驗邏輯）
       ├── MoImport.Tests.csproj
       ├── SnFileParserTests.cs          # 測試 .xlsx/.csv/.txt、有無表頭、中間空列、多欄歧義、Big5/UTF-8 編碼、共享鎖定開啟
       └── MoImportValidatorTests.cs     # 測試 A/B 路由、長度上限(40 vs 60)、大小寫不敏感重號、誤填工令、MO 缺漏欄位等
   ```
2. **注意 SDK-Style `net472` 專案編碼細節**：
   - 在 `.NET Framework 4.7.2` 使用 `ExcelDataReader` 解析舊版 `.xls` 與 Big5/GBK 編碼時，`Encoding.GetEncoding(950)` 在 `.NET Framework` 原生支援；若測試專案跑在現代 `.NET` 則需註冊 `System.Text.Encoding.CodePages`，建議測試專案同樣針對 `net472` 或註冊 `CodePagesEncodingProvider.Instance`。
3. **驗證門禁（嚴禁寫入正式庫測試髒資料！）**：
   - 執行 `dotnet build` 確認 0 Error、0 關鍵 Warning；
   - 執行 `dotnet test` 通過所有檔案解析、異常分支與資料組裝單元測試；
   - **資料庫安全紅線**：切勿向 `10.7.17.4` 正式庫的 `WIP` 表插入任何測試假資料！資料庫層驗證僅限唯讀連線與現有工令（如 `B26AQM02-3`）預檢查詢驗證，寫入邏輯透過單元測試與程式碼靜態審查驗證。
