using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("SecretSpot")]
[assembly: AssemblyProduct("SecretSpot")]
[assembly: AssemblyDescription("Gerenciador de janelas para jogos no Windows")]
[assembly: AssemblyCopyright("Copyright (c) 2026 ViniciusNoetzold")]
[assembly: AssemblyVersion("0.10.0.0")]
[assembly: AssemblyFileVersion("0.10.0.0")]
[assembly: AssemblyInformationalVersion("0.10.0")]

namespace SecretSpot
{
    internal static class Program
    {
        private static string folder;
        private static int reported;

        [STAThread]
        private static void Main(string[] args)
        {
            // Opened by Windows at sign-in: tray only, no window and no message.
            bool trayOnly = Array.Exists(args, item => string.Equals(item, Startup.TrayArgument, StringComparison.OrdinalIgnoreCase));
            folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecretSpot");
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) => Report(e.Exception, true);
            AppDomain.CurrentDomain.UnhandledException += (sender, e) => Report(e.ExceptionObject as Exception, false);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool first;
            using (var instance = new Mutex(true, @"Local\SecretSpot.Desktop.86E47EA2", out first))
            {
                if (!first)
                {
                    if (trayOnly) return;
                    MessageBox.Show("O SecretSpot já está aberto. Para trocar de versão, use Sair do SecretSpot no menu do ícone da bandeja e abra o novo executável.",
                        "SecretSpot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var app = new DesktopSession(new LocalStore(folder), trayOnly))
                    Application.Run(app);
                instance.ReleaseMutex();
            }
        }

        private static void Report(Exception error, bool canContinue)
        {
            string log = Path.Combine(folder, "error.log");
            try
            {
                Directory.CreateDirectory(folder);
                File.AppendAllText(log, DateTime.Now.ToString("u") + Environment.NewLine + error + Environment.NewLine + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            // A failure inside a timer can repeat. Tell the player once and keep the session running.
            if (!canContinue || Interlocked.Exchange(ref reported, 1) != 0) return;
            MessageBox.Show("O SecretSpot encontrou um erro inesperado e continua em execução. Os detalhes foram salvos em "
                + log + ".", "SecretSpot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
