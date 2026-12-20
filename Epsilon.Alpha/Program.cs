using Epsilon.Alpha.Configuration;
using Epsilon.Alpha.Controls;
using Epsilon.Alpha.Elsword;
using Epsilon.Alpha.Elsword.Buff;
using Epsilon.Alpha.Hooks;
using Epsilon.Alpha.Properties;

namespace Epsilon.Alpha
{
    internal static class Program
    {
        private static readonly string _configPath = Application.StartupPath + "config.json";

        private static EpsilonConfigurationController? _configController;
        private static KeyboardHook? _keyboardHook;
        private static ForegroundHook? _foregroundHook;
        private static ElswordBuffs? _buffs;
        private static ElswordProcessor? _processor;

        private static readonly string _creator = "UnovaEls";

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        internal static void Main()
        {
            AppLog.Reset();
            AppLog.Log("Epsilon starting. Config path: " + _configPath);

            // Log unexpected errors instead of dying silently.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) => AppLog.LogException("UI thread", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (sender, e) => AppLog.LogException("Unhandled", e.ExceptionObject as Exception);

            try
            {
                ApplicationConfiguration.Initialize();
                AppLog.Log("Application initialized");

                using (NotifyIcon notifyIcon = new NotifyIcon() { Icon = Resources.Epsilon })
                using (Overlay overlay = new Overlay())
                {
                    AppLog.Log("Overlay created");

                    _configController = new EpsilonConfigurationController(_configPath);
                    _keyboardHook = new KeyboardHook();
                    _foregroundHook = new ForegroundHook();
                    _buffs = new ElswordBuffs();
                    AppLog.Log("Buffs created");

                    _processor = new ElswordProcessor(_configController, _keyboardHook, _foregroundHook, overlay, notifyIcon);
                    AppLog.Log("Processor created, starting message loop");

                    Application.Run(overlay);
                }

                AppLog.Log("Exited normally");
            }
            catch (Exception ex)
            {
                AppLog.LogException("Startup", ex);
                MessageBox.Show("Epsilon failed to start:\n\n" + ex.Message + "\n\nDetails were written to:\n" + AppLog.FilePath, "Epsilon", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
