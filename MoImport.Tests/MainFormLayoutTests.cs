using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using MoImport.Models;
using MoImport.Services;
using Xunit;

namespace MoImport.Tests
{
    public sealed class MainFormLayoutTests
    {
        [Fact]
        public void MainForm_AfterRealPrecheckData_ActionButtonsAndInfoLabelsAreNotClippedOrOverlapping()
        {
            RunOnSta(() =>
            {
                using (var form = CreateOffscreenForm())
                {
                    form.Show();
                    Application.DoEvents();

                    // 1. 初始態檢查（預設尺寸 1080x720）
                    AssertAllCoreControlsVisibleAndUnclipped(form, "初始態(預設尺寸)");

                    // 2. 模擬預檢通過，灌入實庫真實長度資料（B26AQM02-3）
                    PrecheckResult realResult = CreateFakePrecheckResult(
                        MoRouteMetadata.Mi,
                        "B26AQM02-3",
                        "05-001-02516",
                        "FS-40-30500102516A03",
                        new DateTime(2026, 11, 4, 15, 50, 29, 353),
                        500);

                    InvokePrivateMethod(form, "DisplayMoMasterInfo", realResult);
                    GetControl<Button>(form, "btnImport").Enabled = true;
                    Application.DoEvents();

                    AssertAllCoreControlsVisibleAndUnclipped(form, "預檢通過(真實資料-預設尺寸)");

                    // 3. 灌入極限超長字串（驗證 AutoEllipsis 與防撐爆）
                    PrecheckResult extremeResult = CreateFakePrecheckResult(
                        MoRouteMetadata.Mi,
                        "B26AQM02-9",
                        "MODEL-EXTREME-LONG-NAME-1234567890-ABCDEFGHIJ",
                        "PN-EXTREME-LONG-SKU-1234567890-ABCDEFGHIJKLMNOPQR",
                        new DateTime(2026, 12, 31, 23, 59, 59, 997),
                        123456);

                    InvokePrivateMethod(form, "DisplayMoMasterInfo", extremeResult);
                    Application.DoEvents();

                    ToolTip tip = GetComponent<ToolTip>(form, "toolTipMain");
                    Label lblPn = GetControl<Label>(form, "lblPnVal");
                    Assert.Equal("PN-EXTREME-LONG-SKU-1234567890-ABCDEFGHIJKLMNOPQR", tip.GetToolTip(lblPn));
                    Assert.True(lblPn.AutoEllipsis);

                    AssertAllCoreControlsVisibleAndUnclipped(form, "預檢通過(極限超長資料-預設尺寸)");

                    // 4. 縮小至 MinimumSize (920x620) 驗證仍無任何裁切或重疊
                    form.Size = form.MinimumSize;
                    Application.DoEvents();

                    AssertAllCoreControlsVisibleAndUnclipped(form, "預檢通過(極限超長資料-最小視窗920x620)");

                    form.Close();
                }
            });
        }

        [Fact]
        public void MainForm_StateTransitions_InvalidateImportButtonAndKeepLayoutIntact()
        {
            RunOnSta(() =>
            {
                using (var form = CreateOffscreenForm())
                {
                    form.Show();
                    Application.DoEvents();

                    var txtMoNo = GetControl<TextBox>(form, "txtMoNo");
                    var btnImport = GetControl<Button>(form, "btnImport");
                    var btnExportErrors = GetControl<Button>(form, "btnExportErrors");
                    var btnReset = GetControl<Button>(form, "btnReset");

                    // 模擬預檢通過狀態
                    PrecheckResult okResult = CreateFakePrecheckResult(
                        MoRouteMetadata.Smt,
                        "A2600001",
                        "MODEL-SMT-01",
                        "FS-SMT-PN-001",
                        new DateTime(2026, 11, 5, 9, 30, 0, 123),
                        10);
                    SetPrivateField(form, "_currentPrecheck", okResult);
                    InvokePrivateMethod(form, "DisplayMoMasterInfo", okResult);
                    btnImport.Enabled = true;
                    Application.DoEvents();

                    Assert.True(btnImport.Enabled);
                    AssertAllCoreControlsVisibleAndUnclipped(form, "SMT預檢通過");

                    // 變更工令 → 必須立即失效 btnImport
                    txtMoNo.Text = "A2600002";
                    Application.DoEvents();

                    Assert.False(btnImport.Enabled);
                    AssertAllCoreControlsVisibleAndUnclipped(form, "變更條件失效後");

                    // 模擬預檢失敗顯示錯誤明細
                    var issues = new List<ValidationIssue>
                    {
                        new ValidationIssue(2, "BAD SN", "序號格式", "【序號字元異常】包含空白") { Index = 1 }
                    };
                    InvokePrivateMethod(form, "BindIssues", issues);
                    Application.DoEvents();

                    Assert.True(btnExportErrors.Enabled);
                    AssertAllCoreControlsVisibleAndUnclipped(form, "預檢失敗顯示錯誤明細");

                    // 點擊重置按鈕
                    btnReset.PerformClick();
                    Application.DoEvents();

                    Assert.False(btnImport.Enabled);
                    Assert.False(btnExportErrors.Enabled);
                    Assert.Equal(string.Empty, txtMoNo.Text);
                    AssertAllCoreControlsVisibleAndUnclipped(form, "重置後");

                    form.Close();
                }
            });
        }

        private static MainForm CreateOffscreenForm()
        {
            var form = new MainForm
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                ShowInTaskbar = false
            };
            return form;
        }

        private static void AssertAllCoreControlsVisibleAndUnclipped(MainForm form, string scenario)
        {
            string[] actionButtons = { "btnValidate", "btnImport", "btnExportErrors", "btnReset" };
            var buttonRectsInForm = new List<KeyValuePair<string, Rectangle>>();

            foreach (string name in actionButtons)
            {
                Button btn = GetControl<Button>(form, name);
                AssertControlVisibleInsideAllAncestors(form, btn, scenario);
                buttonRectsInForm.Add(new KeyValuePair<string, Rectangle>(name, GetBoundsRelativeToFormClient(form, btn)));
            }

            // 驗證 4 顆操作按鈕彼此互不重疊
            for (int i = 0; i < buttonRectsInForm.Count; i++)
            {
                for (int j = i + 1; j < buttonRectsInForm.Count; j++)
                {
                    Assert.False(
                        buttonRectsInForm[i].Value.IntersectsWith(buttonRectsInForm[j].Value),
                        string.Format("[{0}] 按鈕 {1} ({2}) 與 {3} ({4}) 發生重疊！",
                            scenario,
                            buttonRectsInForm[i].Key,
                            buttonRectsInForm[i].Value,
                            buttonRectsInForm[j].Key,
                            buttonRectsInForm[j].Value));
                }
            }

            string[] keyControls =
            {
                "txtMoNo", "lblRouteBadge", "txtFilePath", "btnBrowse", "cboSheet",
                "lblTargetTableVal", "lblMoNoVal", "lblValidCountVal",
                "lblModelVal", "lblPnVal", "lblScanDateVal",
                "pnlBanner", "lblBanner", "tabMain", "statusStrip"
            };

            foreach (string name in keyControls)
            {
                Control ctrl = GetControl<Control>(form, name);
                AssertControlVisibleInsideAllAncestors(form, ctrl, scenario);
            }
        }

        private static void AssertControlVisibleInsideAllAncestors(Form form, Control ctrl, string scenario)
        {
            Assert.True(ctrl.Visible, string.Format("[{0}] 控制項 {1} 不可見 (Visible=false)", scenario, ctrl.Name));
            Assert.True(ctrl.Width > 0 && ctrl.Height > 0,
                string.Format("[{0}] 控制項 {1} 尺寸異常 ({2}x{3})", scenario, ctrl.Name, ctrl.Width, ctrl.Height));

            // 逐層檢查是否被任何父容器裁切（右邊界或下邊界超出父容器 ClientRectangle）
            Rectangle rectScreen = ctrl.RectangleToScreen(new Rectangle(Point.Empty, ctrl.Size));
            Control parent = ctrl.Parent;
            while (parent != null)
            {
                Rectangle parentClientScreen = parent.RectangleToScreen(parent.ClientRectangle);
                Assert.True(
                    rectScreen.Left >= parentClientScreen.Left - 1 &&
                    rectScreen.Top >= parentClientScreen.Top - 1 &&
                    rectScreen.Right <= parentClientScreen.Right + 1 &&
                    rectScreen.Bottom <= parentClientScreen.Bottom + 1,
                    string.Format(
                        "[{0}] 控制項 {1} 被父容器 {2} 裁切！ctrlScreen={3}, parentClientScreen={4}",
                        scenario,
                        ctrl.Name,
                        parent.Name,
                        rectScreen,
                        parentClientScreen));

                parent = parent.Parent;
            }
        }

        private static Rectangle GetBoundsRelativeToFormClient(Form form, Control ctrl)
        {
            Rectangle ctrlScreen = ctrl.RectangleToScreen(new Rectangle(Point.Empty, ctrl.Size));
            Rectangle formScreen = form.RectangleToScreen(form.ClientRectangle);
            return new Rectangle(
                ctrlScreen.Left - formScreen.Left,
                ctrlScreen.Top - formScreen.Top,
                ctrlScreen.Width,
                ctrlScreen.Height);
        }

        private static PrecheckResult CreateFakePrecheckResult(
            MoRouteMetadata route,
            string moNo,
            string model,
            string pn,
            DateTime keyinDate,
            int count)
        {
            var result = new PrecheckResult
            {
                NormalizedMoNo = moNo,
                Route = route,
                MoRecord = new MoMasterRecord
                {
                    MoNo = moNo,
                    Lot = "A",
                    Model = model,
                    KeyinDate = keyinDate,
                    FicSku = pn
                }
            };

            for (int i = 0; i < count; i++)
            {
                result.PreviewRows.Add(new WipImportRow
                {
                    RowIndex = i + 1,
                    SnStProp = "CA$SG",
                    SnNo = "SN" + i,
                    Model = model,
                    MoNo = moNo,
                    Lot = "A",
                    ScanDatetime = keyinDate,
                    InvLocId = "A1",
                    Status = "0",
                    Pn = pn
                });
            }

            return result;
        }

        private static T GetComponent<T>(MainForm form, string fieldName) where T : class
        {
            FieldInfo field = typeof(MainForm).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(field);
            T value = field.GetValue(form) as T;
            Assert.NotNull(value);
            return value;
        }

        private static T GetControl<T>(MainForm form, string fieldName) where T : Control
        {
            FieldInfo field = typeof(MainForm).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(field);
            T value = field.GetValue(form) as T;
            Assert.NotNull(value);
            return value;
        }

        private static void SetPrivateField(MainForm form, string fieldName, object value)
        {
            FieldInfo field = typeof(MainForm).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(field);
            field.SetValue(form, value);
        }

        private static void InvokePrivateMethod(MainForm form, string methodName, params object[] args)
        {
            MethodInfo method = typeof(MainForm).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(method);
            method.Invoke(form, args);
        }

        private static void RunOnSta(Action action)
        {
            Exception captured = null;
            var thread = new Thread(() =>
            {
                try
                {
                    Application.EnableVisualStyles();
                    action();
                }
                catch (Exception ex)
                {
                    captured = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();

            if (captured != null)
            {
                throw new Xunit.Sdk.XunitException("STA UI 測試失敗：" + captured);
            }
        }
    }
}
