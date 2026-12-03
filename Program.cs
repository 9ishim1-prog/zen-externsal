using System;
using System.Diagnostics;
using System.Windows.Forms;
using ZenExternal.Native;
using ZenExternal.Ui;

namespace ZenExternal
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Win32.EnableDpiAwareness();

            var selfTest = args != null && Array.IndexOf(args, "--selftest") >= 0;
            var aimTest = args != null && Array.IndexOf(args, "--aimtest") >= 0;

            if (selfTest)
            {
                SelfTest.Run();
                return;
            }

            if (aimTest)
            {
                AimTest.Run();
                return;
            }

            HideConsoleIfOwnExe();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;
            }

            Application.Run(new MenuForm());
        }

        /// <summary>
        /// When the assembly is run in-memory inside powershell.exe the console
        /// belongs to the shell, not to us - never hide that one.
        /// </summary>
        private static void HideConsoleIfOwnExe()
        {
            try
            {
                using (var proc = Process.GetCurrentProcess())
                {
                    if (!string.Equals(proc.ProcessName, "ZenExternal", StringComparison.OrdinalIgnoreCase))
                        return;
                }

                var console = Win32.GetConsoleWindow();
                if (console != IntPtr.Zero)
                    Win32.ShowWindow(console, Win32.SW_HIDE);
            }
            catch
            {
                // not fatal
            }
        }
    }
}
