# 虛擬工令序號匯入系統（Mo_Import）

基於 C# Windows Forms（`.NET Framework 4.7.2` / `AnyCPU`）開發的產線虛擬工令序號批次預檢與安全匯入工具。全介面、錯誤定位明細、報表與日誌均採用繁體中文（`zh-TW`），無需安裝 Microsoft Office 即可解析各類 Excel 與純文字序號清單。

---

## 主要功能

1. **工令自動路由**：
   - `A` 開頭（SMT 工令）→ 查詢 `FIC_SMT_DB.dbo.MO`，查重並寫入 `FIC_SMT_DB.dbo.WIP`（`sn_no` 上限 40 碼、`pn` 上限 30 碼）。
   - `B` 開頭（MI 工令）→ 查詢 `FIC_MI_DB.dbo.MO`，查重並寫入 `FIC_MI_DB.dbo.WIP`（`sn_no` 上限 60 碼、`pn` 上限 50 碼）。
   - 其他字元開頭或空值由前端直接攔截提示。

2. **多格式檔案解析（免安裝 Office）**：
   - 支援 `.xlsx`、`.xls`、`.xlsm`、`.xlsb`（透過 `ExcelDataReader`）及 `.txt`、`.csv`、`.tsv`。
   - 以 `FileShare.ReadWrite` 唯讀共享開啟，即使檔案正由 Excel 或記事本開啟中仍可正常讀取。
   - 支援偽裝 `.xls` 純文字自動回退、HTML 偽裝檔攔截、UTF-8 / Big5 / GB18030 編碼自動識別、表頭自動判斷與多欄歧義防呆。
   - 保留每筆序號的原始 1-based 行號，自動略過檔尾空白列並精準標出夾在資料中間的空白列。

3. **五階段全量預檢與防呆狀態機**：
   - 依序檢核輸入參數、檔案格式、序號字元/長度/檔案內重複（不分大小寫）/誤填工令號、工令主檔完整性與所屬 `WIP` 表批次查重（每批 500 筆參數化查詢）。
   - 預檢未通過時全部錯誤寫入「問題定位明細」頁籤，並支援匯出 UTF-8 BOM 格式 `.csv` 錯誤清單。
   - 變更工令、檔案或工作表時立即使既有預檢失效，強制重新預檢後方可匯入。

4. **單一交易原子寫入**：
   - 匯入前顯示完整欄位與筆數二次確認視窗。
   - 透過單一 `SqlTransaction` + `SqlBulkCopy(CheckConstraints)` 寫入 11 欄資料，並在交易內核對實際寫入筆數，完全一致才 `Commit`，任何異常全數 `Rollback` 並轉譯為繁體中文提示。

---

## `WIP` 表 11 欄寫入映射

| 序號 | 欄位名稱 | 寫入值 / 來源 | 備註 |
| :---: | :--- | :--- | :--- |
| 1 | `sn_st_prop` | `CA$SG` | 固定常數（可於 `App.config` 配置） |
| 2 | `routefrom` | `NULL` | 寫入 `DBNull.Value` |
| 3 | `sn_no` | 匯入檔案序號 | 去除首尾空白，主鍵 `PK_WIP` |
| 4 | `model` | `MO.model` | 強制非空且 ≤ 50 碼 |
| 5 | `mo_no` | `MO.mo_no` | 回填工令主檔標準值（≤ 10 碼） |
| 6 | `Lot` | `A` | 固定常數 |
| 7 | `intput_datetime` | `NULL` | 實庫欄位名確為 `intput_datetime` |
| 8 | `scan_datetime` | `MO.Keyin_Date` | 強制非空 |
| 9 | `inv_loc_id` | `A1` | 固定常數 |
| 10 | `status` | `0` | 固定常數 |
| 11 | `pn` | `MO.FIC_Sku` | 強制非空（SMT ≤ 30 碼、MI ≤ 50 碼） |

---

## 專案結構

```text
Mo_import/
├── DESIGN_PLAN.md                  # 系統定稿設計與實施交接文件
├── MoImport.sln                    # Visual Studio 解決方案檔
├── MoImport/                       # WinForms 主程式（net472, AnyCPU）
│   ├── App.config                  # 資料庫連線字串與固定欄位設定
│   ├── Program.cs                  # 程式進入點與全域例外日誌掛載
│   ├── MainForm.cs                 # 主畫面流程控制與狀態機
│   ├── MainForm.Designer.cs        # 視覺化設計器佈局
│   ├── Models/                     # 路由元資料、MO/WIP 模型與錯誤明細模型
│   └── Services/                   # 檔案解析、資料庫存取、預檢編排與脫敏日誌
└── MoImport.Tests/                 # xUnit 單元測試專案（net472）
    ├── SnFileParserTests.cs        # 多格式解析、編碼、共享開啟與異常測試
    └── MoImportValidatorTests.cs   # 路由、長度上限、查重與 11 欄組裝測試
```

---

## 建置與測試

### 環境需求
- Windows 作業系統與 `.NET Framework 4.7.2`（或 `4.8` / `4.8.1`）執行環境
- `.NET SDK`（或 Visual Studio 2022 含 `.NET Framework 4.7.2` Targeting Pack）

### 常用指令

```powershell
# 建置解決方案
dotnet build MoImport.sln --nologo

# 執行單元測試（不連接正式庫寫入）
dotnet test MoImport.sln --nologo
```

### 設定與日誌
- 資料庫連線與固定欄位設定位於 `MoImport\App.config`（建置後為 `MoImport.exe.config`），部署前請確認 `<connectionStrings>` 中的 `SmtDb` 與 `MiDb` 連線參數。
- 執行日誌自動記錄於程式執行目錄下的 `Logs\yyyy-MM-dd.log`，所有密碼參數均自動脫敏處理。
