using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace MoImport.Services
{
    public sealed class AppLogger
    {
        private static readonly Regex SensitivePasswordRegex = new Regex(
            @"(?i)(password|pwd)\s*=\s*[^;\r\n]+",
            RegexOptions.Compiled);

        private readonly object _syncRoot = new object();

        public AppLogger(string baseDirectory = null)
        {
            string root = string.IsNullOrWhiteSpace(baseDirectory)
                ? AppDomain.CurrentDomain.BaseDirectory
                : baseDirectory;
            LogDirectory = Path.Combine(root, "Logs");
        }

        public string LogDirectory { get; }

        public string CurrentLogFilePath =>
            Path.Combine(LogDirectory, DateTime.Now.ToString("yyyy-MM-dd") + ".log");

        public void Info(string message)
        {
            Write("INFO", message);
        }

        public void Warn(string message)
        {
            Write("WARN", message);
        }

        public void Error(string message, Exception ex = null)
        {
            string full = ex == null
                ? message
                : message + Environment.NewLine + ex.GetType().FullName + ": " + ex.Message + Environment.NewLine + ex.StackTrace;
            Write("ERROR", full);
        }

        public static string Sanitize(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return SensitivePasswordRegex.Replace(text, "$1=***");
        }

        private void Write(string level, string message)
        {
            try
            {
                string safeMessage = Sanitize(message);
                string line = string.Format(
                    "[{0:yyyy-MM-dd HH:mm:ss.fff}] [{1}] {2}{3}",
                    DateTime.Now,
                    level,
                    safeMessage,
                    Environment.NewLine);

                lock (_syncRoot)
                {
                    if (!Directory.Exists(LogDirectory))
                    {
                        Directory.CreateDirectory(LogDirectory);
                    }

                    File.AppendAllText(CurrentLogFilePath, line, new UTF8Encoding(false));
                }
            }
            catch
            {
                // 日誌寫入失敗不應中斷主流程
            }
        }
    }
}
