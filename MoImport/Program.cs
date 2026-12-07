using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using MoImport.Services;

namespace MoImport
{
    internal static class Program
    {
        private static readonly AppLogger Logger = new AppLogger();

        [STAThread]
        private static void Main()
        {
            var zhTw = new CultureInfo("zh-TW");
            Thread.CurrentThread.CurrentCulture = zhTw;
            Thread.CurrentThread.CurrentUICulture = zhTw;
            CultureInfo.DefaultThreadCurrentCulture = zhTw;
            CultureInfo.DefaultThreadCurrentUICulture = zhTw;

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnApplicationThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Logger.Info("啟動虛擬工令序號匯入系統 v1.0");
            Application.Run(new MainForm());
        }

        private static void OnApplicationThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Logger.Error("發生未處理之介面執行緒例外", e.Exception);
            MessageBox.Show(
                string.Format("【系統發生未預期錯誤】\r\n{0}\r\n\r\n詳細錯誤已記錄至日誌檔：\r\n{1}",
                    e.Exception != null ? e.Exception.Message : "未知錯誤",
                    Logger.CurrentLogFilePath),
                "系統錯誤",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        private static void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            Logger.Error("發生未處理之應用程式域例外", ex);
        }
    }
}
