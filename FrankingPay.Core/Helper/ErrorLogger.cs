using System;
using System.IO;

namespace FrankingPay.Core.Helper
{
    public static class ErrorLogger
    {
        private static readonly object _lock = new object();
        private static readonly string LogFolderName = "FrankingPay-log";

        public static void Log(Exception ex, string context = null)
        {
            try
            {
                string logFolder = GetLogFolderPath();

                if (!Directory.Exists(logFolder))
                    Directory.CreateDirectory(logFolder);

                string fileName = DateTime.Now.ToString("yyyy-MM-dd") + ".log";
                string logFilePath = Path.Combine(logFolder, fileName);

                string logEntry = FormatLogEntry(ex, context);

                lock (_lock)
                {
                    File.AppendAllText(logFilePath, logEntry);
                }
            }
            catch
            {
                // Prevent logging failures from crashing the application
            }
        }

        private static string GetLogFolderPath()
        {
            string downloadPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

            return Path.Combine(downloadPath, LogFolderName);
        }

        private static string FormatLogEntry(Exception ex, string context)
        {
            string separator = new string('-', 80);
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            string entry = $"{separator}{Environment.NewLine}" +
                           $"[{timestamp}]";

            if (!string.IsNullOrEmpty(context))
                entry += $" [{context}]";

            entry += $"{Environment.NewLine}" +
                     $"Message: {ex.Message}{Environment.NewLine}" +
                     $"Type: {ex.GetType().FullName}{Environment.NewLine}" +
                     $"StackTrace: {ex.StackTrace}{Environment.NewLine}";

            if (ex.InnerException != null)
            {
                entry += $"InnerException: {ex.InnerException.Message}{Environment.NewLine}" +
                         $"InnerStackTrace: {ex.InnerException.StackTrace}{Environment.NewLine}";
            }

            entry += Environment.NewLine;
            return entry;
        }
    }
}
