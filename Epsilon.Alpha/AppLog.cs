using System.Text;

namespace Epsilon.Alpha
{
    /// <summary>Tiny file logger (epsilon.log next to the exe) so startup problems are visible.</summary>
    internal static class AppLog
    {
        private const int MaxLines = 300;

        private static readonly object _sync = new object();
        private static readonly string _path = Path.Combine(AppContext.BaseDirectory, "epsilon.log");
        private static int _lines;

        public static string FilePath { get { return _path; } }

        public static void Reset()
        {
            try
            {
                lock (_sync)
                {
                    _lines = 0;
                    File.WriteAllText(_path, string.Empty, Encoding.UTF8);
                }
            }
            catch
            { }
        }

        public static void Log(string message)
        {
            try
            {
                lock (_sync)
                {
                    // Guard against log spam (e.g. an error repeating on every repaint).
                    if (_lines >= MaxLines)
                        return;

                    _lines++;
                    File.AppendAllText(_path, DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            { }
        }

        public static void LogException(string where, Exception? ex)
        {
            Log(where + " failed: " + (ex == null ? "(unknown)" : ex.ToString()));
        }
    }
}
