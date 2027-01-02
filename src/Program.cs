using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Text Sync")]
[assembly: System.Reflection.AssemblyProduct("Text Sync")]
[assembly: System.Reflection.AssemblyDescription("Synka undertexter mot en referensundertext")]
[assembly: System.Reflection.AssemblyCopyright("MIT-licens")]
[assembly: System.Reflection.AssemblyVersion("2.4.48.0")]
[assembly: System.Reflection.AssemblyFileVersion("2.4.48.0")]

namespace TextSync
{
    static class Program
    {
        public const string Version = "2.4.48";

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            // startat med administratörsrätt av ett annat Text Sync, bara för att byta eller ta bort programfilen
            if (args.Length > 1 && (args[0] == InstallHelper.PlaceArg || args[0] == InstallHelper.RemoveArg)) return InstallHelper.Run(args);
            Start(args);
            return 0;
        }

        static void Start(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ShowCrash(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowCrash(e.ExceptionObject as Exception);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 1 && args[0] == "--uninstall") { Theme.Set(Theme.WantDark(Theme.Mode)); Installer.RunUninstall(); return; }
            // startat av ett annat Text Sync, som väntar på att fönstret visas: efter en uppdatering eller efter installationen
            bool updated = args.Length == 2 && args[0] == "--updated"; string starter = null;
            if (updated || args.Length == 2 && args[0] == "--started") { starter = args[1]; args = new string[0]; }
            Log.Info("Startar" + (updated ? " efter en uppdatering" : ""));
            CleanupTemp();
            // startas filen direkt (inte via en film eller undertext) erbjuds installation, se Installer.ShouldOffer
            if (args.Length == 0 && !Installer.RunningInstalled &&
                Installer.ShouldOffer(Installer.InstalledDir != null ? Installer.InstalledVersion ?? "0" : null, Tools.GetSetting("installdeclined", ""), Version))
            {
                Theme.Set(Theme.WantDark(Theme.Mode));
                using (var d = new InstallDialog(true))
                {
                    var a = d.ShowDialog();
                    if (a == DialogResult.OK)
                    {
                        try { Installer.StartInstalled(d.Done); return; }
                        catch (Exception ex)
                        {
                            MessageBox.Show(MainForm.StartFailed(d.Done, ex) + "\n\nProgrammet körs nu från filen du startade i stället.", "Text Sync", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    else if (a == DialogResult.Ignore) Tools.SetSetting("installdeclined", Version);
                    else return;
                }
            }
            var f = new MainForm();
            f.Shown += (s, e) => { Installer.Started(starter); if (updated) f.ShowUpdated(); };
            // "Öppna med" / dra fil till exe: MKV → referens, SRT → mål
            f.Shown += (s, e) => f.RouteFiles(args, true);
            Application.Run(f);
        }

        // Ta bort rester från tidigare körningar som avbröts (ljudfiler ~115 MB/timme film, halvfärdiga nedladdningar).
        // Bara filer äldre än 6 timmar, så att ett annat öppet Text Sync-fönster inte störs.
        static void CleanupTemp()
        {
            try
            {
                var old = DateTime.Now.AddHours(-6);
                var files = new List<string>();
                foreach (var pat in new[] { "TextSync_*.wav", "TextSync_w_*.srt", "TextSync_*.srt", "TextSync_*.ass", "TextSync_play_*.mkv", "TextSync_play_*.mp4" })
                    files.AddRange(System.IO.Directory.GetFiles(System.IO.Path.GetTempPath(), pat));
                string dl = System.IO.Path.Combine(Tools.Root, "downloads");
                if (System.IO.Directory.Exists(dl)) files.AddRange(System.IO.Directory.GetFiles(dl, "*.part"));
                foreach (var f in files)
                    try { if (System.IO.File.GetLastWriteTime(f) < old) System.IO.File.Delete(f); } catch { }
            }
            catch { }
        }

        static void ShowCrash(Exception ex)
        {
            Log.Error("Oväntat fel", ex);
            try
            {
                MessageBox.Show(
                    "Något gick oväntat fel i Text Sync.\n\n" + (ex != null ? ex.Message : "") +
                    "\n\nDetaljer har sparats i loggfilen:\n" + Log.FilePath +
                    "\n\nSkicka gärna den filen till den som gav dig programmet.",
                    "Text Sync " + Version, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }
    }
}
