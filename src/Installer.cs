// Text Sync - installation, uppdatering på plats och avinstallation. Allt görs av samma exe-fil, utan separat installationsprogram.
// Programfilen läggs i C:\Program Files. Det kräver administratör och görs av InstallHelper.cs. Genvägarna och raden i Windows lista gäller den inloggade användaren.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TextSync
{
    public static class Installer
    {
        public const string ExeName = "TextSync.exe";        // samma namn i alla versioner, så att genvägar fortsätter att fungera
        const string NewName = "TextSync.new.exe", OldPattern = "TextSync.old*.exe", LinkName = "Text Sync.lnk", PrevValue = "PreviousLocation";

        // Var installationen antecknas. Testerna byter ut dem, så att de inte rör den riktiga installationen.
        internal static string RegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TextSync";
        internal static string StartMenu = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        internal static string Desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

        public static string DefaultDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Text Sync"); }
        }
        // Den föreslagna mappen i 2.4.44. En installation där föreslås flytta till DefaultDir.
        public static bool IsOldDefault(string dir)
        {
            return MainForm.SamePath(dir, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Text Sync"));
        }

        static string Reg(string name)
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RegKey)) return k != null ? k.GetValue(name) as string : null; } catch { return null; }
        }

        // Mappen där Text Sync är installerat, eller null. En installation vars exe-fil är borttagen räknas inte.
        public static string InstalledDir
        {
            get { string d = Reg("InstallLocation"); return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, ExeName)) ? d : null; }
        }
        public static string InstalledVersion { get { return Reg("DisplayVersion"); } }

        // Är det den installerade filen som körs just nu? Bara den kan uppdatera sig själv.
        public static bool RunningInstalled
        {
            get { string d = InstalledDir; return d != null && MainForm.SamePath(Path.Combine(d, ExeName), Application.ExecutablePath); }
        }

        // Ska programmet fråga om installation vid start? declined = versionen där användaren svarade nej ("" = aldrig).
        // Finns en äldre installation frågar en nyare fil en gång per version, annars räcker ett nej för alltid (länken Installera… finns kvar).
        public static bool ShouldOffer(string installedVersion, string declined, string current)
        {
            if (installedVersion == null) return declined.Length == 0;
            return UpdateCheck.IsNewer(current, installedVersion) && declined != current;
        }

        // Mappen som användaren valde i Bläddra: en egen undermapp, så att programmet aldrig hamnar löst bland andra filer
        public static string WithOwnFolder(string picked)
        {
            string n = Path.GetFileName(picked.TrimEnd('\\', '/'));
            return n.Equals("Text Sync", StringComparison.OrdinalIgnoreCase) || n.Equals("TextSync", StringComparison.OrdinalIgnoreCase) ? picked : Path.Combine(picked, "Text Sync");
        }

        // null = mappen går att använda, annars en förklaring
        public static string CheckDir(string dir)
        {
            string full;
            try
            {
                if (string.IsNullOrWhiteSpace(dir) || !Path.IsPathRooted(dir)) return "Skriv hela sökvägen, till exempel " + DefaultDir;
                full = Path.GetFullPath(dir);
                if (full.IndexOf('%') >= 0) return "Mappens namn får inte innehålla %. Välj en annan mapp.";   // kommandotolken skulle tolka det vid avinstallationen
                if (full.Length <= 3 || Path.GetPathRoot(full) == full) return "Välj en mapp, inte en hel disk.";
            }
            catch { return "Sökvägen går inte att använda. Välj en annan mapp."; }
            if (MainForm.SamePath(full, Log.Dir)) return "Den mappen använder Text Sync till inställningar och verktyg. Välj en annan mapp.";
            var ex = TryWrite(full);
            if (ex == null || ex is UnauthorizedAccessException) return null;   // kräver administratör: InstallHelper
            Log.Info("Installationsmappen går inte att använda: " + ex.Message);
            return "Det går inte att skriva i mappen. Välj en annan mapp.";
        }

        // Måste Windows fråga om lov innan något ändras i mappen?
        public static bool NeedsAdmin(string dir) { return TryWrite(dir) is UnauthorizedAccessException; }

        // null = det går att skriva i mappen, som då också har skapats
        static Exception TryWrite(string full)
        {
            string made = null;
            try
            {
                // den översta mappen som skapas tas bort igen om det inte går att skriva
                for (string p = full; p != null && !Directory.Exists(p); p = Path.GetDirectoryName(p)) made = p;
                Directory.CreateDirectory(full);
                string t = Path.Combine(full, "TextSync_" + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(t, ""); File.Delete(t);
                return null;
            }
            catch (Exception ex) { Undo(made); return ex; }
        }
        // Sökvägen i full form. Kastar om den inte går att använda som installationsmapp.
        internal static string FullDir(string dir)
        {
            string full = Path.GetFullPath(dir).TrimEnd('\\');
            if (!Path.IsPathRooted(dir) || full.Length <= 3 || full.IndexOf('%') >= 0) throw new ArgumentException("Ogiltig mapp: " + dir);
            return full;
        }
        static void Undo(string made) { try { if (made != null && Directory.Exists(made)) Directory.Delete(made, false); } catch { } }

        // Det som behövs för att ångra en installation vars program inte går att starta (UndoInstall)
        public class Setup
        {
            public string Dir, Old;                 // mappen, och den förra programfilen i den (null = fanns inte)
            public string Before, BeforeVersion;    // installationen som fanns före, kan ligga i en annan mapp (null = fanns inte)
            public bool HadDesktop, Restored;       // Restored = den förra installationen är tillbaka
            public InstallHelper Admin;             // väntar på besked, om mappen kräver administratör (annars null)
        }

        // Installerar filen source i mappen dir, eller uppdaterar installationen som finns där.
        // Den förra programfilen tas bort först när den nya har startat (CleanUp).
        public static Setup Install(string source, string dir, bool desktopLink)
        {
            dir = Path.GetFullPath(dir).TrimEnd('\\');
            string lnk = Path.Combine(Desktop, LinkName);
            var s = new Setup { Dir = dir, Before = InstalledDir, BeforeVersion = InstalledVersion, HadDesktop = File.Exists(lnk) };
            string exe = Path.Combine(dir, ExeName), from = s.Before != null && !MainForm.SamePath(s.Before, dir) ? s.Before : null;
            // en fil från ett annat konto på datorn (Program Files är gemensam) ska också gå att lägga tillbaka
            if (s.Before == null && File.Exists(exe)) { s.Before = dir; s.BeforeVersion = FileVersion(exe); }
            byte[] data = File.ReadAllBytes(source);
            bool fromAdmin = from != null && NeedsAdmin(from);   // annars städar den nya versionen den förra mappen själv (CleanUp)
            if (fromAdmin || NeedsAdmin(dir)) s.Admin = new InstallHelper(source, InstallHelper.Sha(data), dir, fromAdmin ? from : null);
            else s.Old = PutFile(data, dir);
            try
            {
                Shortcut(Path.Combine(StartMenu, LinkName), exe);
                if (desktopLink) Shortcut(lnk, exe); else Quiet(lnk);
                Register(dir, Program.Version);
                if (from != null) using (var k = Registry.CurrentUser.CreateSubKey(RegKey)) k.SetValue(PrevValue, from);
            }
            catch { if (s.Admin != null) s.Admin.Undo(); throw; }
            Log.Info("Installerade version " + Program.Version + " i " + dir);
            return s;
        }

        static string FileVersion(string exe)
        {
            try { string v = FileVersionInfo.GetVersionInfo(exe).FileVersion ?? ""; return v.Split('.').Length == 4 && v.EndsWith(".0") ? v.Substring(0, v.Length - 2) : v; } catch { return ""; }
        }
        // Versionen som redan ligger i mappen om den är nyare än den här, annars null. Den kan vara installerad av ett annat konto.
        public static string NewerIn(string dir)
        {
            string v = FileVersion(Path.Combine(dir, ExeName));
            return UpdateCheck.IsNewer(v, Program.Version) ? v : null;
        }
        // Den förra programfilen om den ligger kvar under sitt tillfälliga namn, annars mappen
        internal static string OldFile(string dir)
        {
            try { var f = Directory.GetFiles(dir, OldPattern); return f.Length > 0 ? f[0] : dir; } catch { return dir; }
        }

        // Skriver programfilen i dir. Returnerar den förra filens nya namn, eller null om det inte fanns någon.
        // Innehållet skrivs, i stället för File.Copy: märkningen "hämtad från internet" hör till filen som användaren redan har godkänt.
        internal static string PutFile(byte[] data, string dir)
        {
            string exe = Path.Combine(dir, ExeName), half = Path.Combine(dir, NewName);
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllBytes(half, data);
                if (File.Exists(exe)) return Swap(dir);
                File.Move(half, exe); return null;
            }
            catch { Quiet(half); throw; }
        }
        // Ångrar PutFile
        internal static void TakeBack(string dir, string old)
        {
            if (old != null) Rollback(dir, old); else { Quiet(Path.Combine(dir, ExeName)); Undo(dir); }
        }

        // Lägger tillbaka installationen som fanns före. Fanns ingen lämnas den nya kvar: den kan gå att starta senare.
        public static void UndoInstall(Setup s)
        {
            if (s.Before == null) { if (s.Admin != null) s.Admin.Commit(); return; }
            string was = Path.Combine(s.Before, ExeName), lnk = Path.Combine(Desktop, LinkName);
            try { if (s.Admin != null) s.Admin.Undo(); else TakeBack(s.Dir, s.Old); }
            // låg den förra i en annan mapp är den hel: peka tillbaka dit ändå
            catch (Exception ex) { if (MainForm.SamePath(s.Before, s.Dir) || !File.Exists(was)) throw; Log.Error("Den nya mappen kunde inte städas", ex); }
            Shortcut(Path.Combine(StartMenu, LinkName), was);
            if (s.HadDesktop) Shortcut(lnk, was); else Quiet(lnk);
            Register(s.Before, s.BeforeVersion ?? "");
            ForgetPrevious();
            s.Restored = true;
        }

        // Startar det nyss installerade programmet och väntar tills det har visat sig. Går det inte ångras installationen, och felet kastas.
        public static void StartInstalled(Setup s)
        {
            try { StartAndWait(s.Dir, "--started"); }
            catch (Exception ex)
            {
                Log.Error("Det installerade programmet kunde inte startas", ex);
                UndoInstall(s);
                throw;
            }
            if (s.Admin != null) s.Admin.Commit();
        }

        // Tar bort den förra programfilen, också den i den förra mappen om installationen har flyttats
        public static void CleanUp(string dir)
        {
            RemoveOld(dir);
            string prev = Reg(PrevValue);
            if (string.IsNullOrEmpty(prev)) return;
            if (!MainForm.SamePath(prev, dir))
            {
                RemoveProgram(prev);
                if (File.Exists(Path.Combine(prev, ExeName))) return;   // körs fortfarande: nytt försök vid nästa start
            }
            ForgetPrevious();
        }
        internal static void RemoveProgram(string dir) { Quiet(Path.Combine(dir, ExeName)); RemoveOld(dir); Undo(dir); }
        static void ForgetPrevious() { try { using (var k = Registry.CurrentUser.CreateSubKey(RegKey)) k.DeleteValue(PrevValue, false); } catch { } }

        // Raden i Windows Inställningar → Appar → Installerade appar
        public static void Register(string dir, string version)
        {
            string exe = Path.Combine(dir, ExeName);
            using (var k = Registry.CurrentUser.CreateSubKey(RegKey))
            {
                k.SetValue("DisplayName", "Text Sync"); k.SetValue("DisplayVersion", version); k.SetValue("DisplayIcon", exe);
                k.SetValue("InstallLocation", dir); k.SetValue("UninstallString", "\"" + exe + "\" --uninstall"); k.SetValue("URLInfoAbout", UpdateCheck.ReleasesUrl);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                try { k.SetValue("EstimatedSize", (int)(new FileInfo(exe).Length / 1024), RegistryValueKind.DWord); } catch { }
            }
        }

        // ------------------------------------------------------------ uppdatering
        // Mappen som den nya versionen hämtas till: installationsmappen, eller en egen mapp om den är skyddad
        public static string DownloadDir(string dir) { return NeedsAdmin(dir) ? Path.Combine(Log.Dir, "update") : dir; }

        // Hämtar den nya versionen till mappen dir och kontrollerar den. Den gamla filen är orörd.
        public static void DownloadUpdate(UpdateCheck.Release r, string dir, Action<long, long> progress, CancellationToken ct)
        {
            string file = Path.Combine(dir, NewName);
            try
            {
                Directory.CreateDirectory(dir);
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(r.Url);
                req.UserAgent = "TextSync/" + Program.Version; req.Timeout = 30000; req.ReadWriteTimeout = 60000;
                using (ct.Register(() => { try { req.Abort(); } catch { } }))
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var input = resp.GetResponseStream())
                using (var output = new FileStream(file, FileMode.Create, FileAccess.Write))
                {
                    long total = resp.ContentLength, done = 0; var buf = new byte[1 << 16]; int n;
                    while ((n = input.Read(buf, 0, buf.Length)) > 0)
                    {
                        ct.ThrowIfCancellationRequested();
                        output.Write(buf, 0, n); done += n; progress(done, Math.Max(total, done));
                    }
                    output.Flush(true);   // hela filen ska ligga på disken innan den byter plats med den gamla
                    if (total > 0 && done != total) throw new UserMessageException("Nedladdningen blev inte hel. Försök igen.");
                }
                ct.ThrowIfCancellationRequested();
                string fel = Verify(file, r);
                if (fel != null) throw new UserMessageException(fel);
            }
            catch (Exception ex)
            {
                Quiet(file);
                if (ct.IsCancellationRequested) throw new OperationCanceledException();
                if (ex is WebException) throw new UserMessageException("Den nya versionen gick inte att hämta. Kontrollera att datorn har internet, eller försök igen om en stund.", ex);
                throw;
            }
        }

        // Kontrollsumman finns i GitHubs API men inte i reservflödet. Utan den görs ingen automatisk uppdatering: fråga API:et en gång till.
        public static UpdateCheck.Release WithChecksum(UpdateCheck.Release r)
        {
            if (!string.IsNullOrEmpty(r.Sha256)) return r;
            var all = UpdateCheck.Fetch();
            if (all != null && all[0].HasExe && !string.IsNullOrEmpty(all[0].Sha256) && !UpdateCheck.IsNewer(r.Version, all[0].Version)) return all[0];
            throw new UserMessageException("GitHub svarar inte fullt ut just nu, så den nya filen kan inte kontrolleras. Försök igen om en stund, eller hämta den på:\n" + UpdateCheck.ReleasesUrl);
        }

        // null = filen är den version som GitHub anger, med rätt kontrollsumma
        public static string Verify(string file, UpdateCheck.Release r)
        {
            if (string.IsNullOrEmpty(r.Sha256)) return "Kontrollsumman för den nya versionen saknas, så filen har kastats. Försök igen senare.";
            using (var sha = SHA256.Create()) using (var f = File.OpenRead(file))
                if (!BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").Equals(r.Sha256, StringComparison.OrdinalIgnoreCase))
                    return "Den nya versionen stämmer inte med kontrollsumman på GitHub och har kastats. Försök igen senare.";
            var v = FileVersionInfo.GetVersionInfo(file);
            if (v.ProductName != "Text Sync" || UpdateCheck.IsNewer(r.Version, v.FileVersion) || UpdateCheck.IsNewer(v.FileVersion, r.Version))
                return "Filen som hämtades är inte Text Sync " + r.Version + " och har kastats. Försök igen senare.";
            return null;
        }

        // Byter programfilen mot den nya. Windows låter ett program som körs byta namn på sin egen fil, så det behövs inget hjälpprogram.
        // Returnerar den gamla filens nya namn, som Rollback behöver.
        public static string Swap(string dir)
        {
            RemoveOld(dir);
            string exe = Path.Combine(dir, ExeName), old = Path.Combine(dir, "TextSync.old" + DateTime.Now.Ticks + ".exe");
            File.Move(exe, old);
            try { File.Move(Path.Combine(dir, NewName), exe); }
            catch { File.Move(old, exe); throw; }
            return old;
        }
        // Den gamla filen gick inte att lägga tillbaka: användaren måste själv hämta programmet igen
        public class RollbackException : UserMessageException
        {
            public RollbackException(string old, Exception inner) : base("Den nya versionen startade inte, och den förra gick inte att lägga tillbaka. Hämta programmet igen på:\n" +
                UpdateCheck.ReleasesUrl + "\n\nDen förra versionen ligger också kvar här och går att starta:\n" + old, inner) { }
        }
        public static void Rollback(string dir, string old)
        {
            string exe = Path.Combine(dir, ExeName), bad = Path.Combine(dir, "TextSync.oldbad" + DateTime.Now.Ticks + ".exe");   // namnet passar OldPattern, så den städas senare
            // ett antivirusprogram kan hålla i den nya filen en stund. Att byta namn går oftare än att ta bort.
            for (int i = 0; ; i++)
                try
                {
                    if (File.Exists(exe)) File.Move(exe, bad);
                    File.Move(old, exe);
                    break;
                }
                catch (Exception ex) { if (i == 9) throw new RollbackException(old, ex); Thread.Sleep(300); }
            Quiet(bad);
        }

        // Byter fil och startar den nya versionen. Returnerar när den har visat sitt fönster.
        // Kan den inte startas (t.ex. Smart App Control), eller kraschar den innan fönstret visas, läggs den gamla tillbaka.
        // from = mappen som den nya filen hämtades till (DownloadDir), sha = dess kontrollsumma
        public static void SwapAndStart(string dir, string from, string sha)
        {
            if (!MainForm.SamePath(dir, from))
            {
                try
                {
                    var admin = new InstallHelper(Path.Combine(from, NewName), sha, dir, null);
                    try { StartAndWait(dir, "--updated"); }
                    catch (Exception ex)
                    {
                        Log.Error("Den nya versionen kunde inte startas. Den gamla läggs tillbaka.", ex);
                        admin.Undo();
                        throw;
                    }
                    admin.Commit();
                }
                finally { Quiet(Path.Combine(from, NewName)); Undo(from); }
                return;
            }
            string old = Swap(dir);
            try { StartAndWait(dir, "--updated"); }
            catch (Exception ex)
            {
                Log.Error("Den nya versionen kunde inte startas. Den gamla läggs tillbaka.", ex);
                Rollback(dir, old);
                throw;
            }
        }

        // Startar programmet i dir med "<arg> <vårt process-id>" och väntar på dess signal (Started).
        // Avslutas det utan signal har det kraschat. Är det bara långsamt (över en minut) räknas det som startat.
        static void StartAndWait(string dir, string arg)
        {
            int me = Process.GetCurrentProcess().Id;
            using (var ev = new EventWaitHandle(false, EventResetMode.ManualReset, SignalName(me.ToString())))
            using (var p = Process.Start(new ProcessStartInfo(Path.Combine(dir, ExeName), arg + " " + me) { UseShellExecute = false, WorkingDirectory = dir }))
                for (int i = 0; i < 300; i++)
                {
                    bool gone = p.HasExited;   // läses före signalen, så att ett program som signalerar och stängs direkt räknas som startat
                    if (ev.WaitOne(200)) return;
                    if (gone) throw new UserMessageException("Programmet stängdes innan fönstret hann visas.");
                }
        }
        static string SignalName(string pid) { return @"Local\TextSync_started_" + pid; }

        // Startar det installerade programmet utan att vänta
        public static void Start(string dir)
        {
            Process.Start(new ProcessStartInfo(Path.Combine(dir, ExeName)) { UseShellExecute = false, WorkingDirectory = dir }).Dispose();
        }

        // Det nystartade programmet har visat sitt fönster. Säg till programmet som startade oss (pid), vänta på att det stängs och städa sedan.
        public static void Started(string pid)
        {
            if (pid != null) try { using (var ev = EventWaitHandle.OpenExisting(SignalName(pid))) ev.Set(); } catch { }   // redan stängt
            ThreadPool.QueueUserWorkItem(_ =>
            {
                int id;
                if (int.TryParse(pid, out id)) try { using (var p = Process.GetProcessById(id)) p.WaitForExit(15000); } catch { }
                if (!RunningInstalled) return;
                string d = InstalledDir;
                try { if (InstalledVersion != Program.Version) Register(d, Program.Version); } catch (Exception ex) { Log.Info("Versionen kunde inte antecknas: " + ex.Message); }
                CleanUp(d);
            });
        }
        internal static void RemoveOld(string dir) { try { foreach (var f in Directory.GetFiles(dir, OldPattern)) Quiet(f); } catch { } }
        static void Quiet(string f) { try { if (File.Exists(f)) File.Delete(f); } catch { } }

        // ------------------------------------------------------------ avinstallation
        // Tar bort genvägarna och raden i Windows lista. Programfilen tas bort av den som anropar (den kan vara igång).
        public static void Unregister()
        {
            Quiet(Path.Combine(StartMenu, LinkName)); Quiet(Path.Combine(Desktop, LinkName));
            try { Registry.CurrentUser.DeleteSubKeyTree(RegKey, false); } catch (Exception ex) { Log.Info("Raden i Windows lista kunde inte tas bort: " + ex.Message); }
        }

        // Startas från Windows Inställningar (Installerade appar → Avinstallera)
        public static void RunUninstall()
        {
            string dir = InstalledDir;
            if (dir == null || !RunningInstalled) { MessageBox.Show("Text Sync är inte installerat på den här datorn.", "Text Sync", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            bool data;
            using (var d = new UninstallDialog()) { if (d.ShowDialog() != DialogResult.OK) return; data = d.RemoveData; }
            while (OthersRunning(data))
                if (MessageBox.Show("Text Sync är öppet. Stäng programmet och klicka sedan Försök igen.", "Text Sync", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry) return;
            bool admin = NeedsAdmin(dir);
            // först av allt: svarar användaren nej till Windows är ingenting borttaget
            if (admin) try { InstallHelper.RemoveAfterExit(); }
                catch (Exception ex) { MessageBox.Show("Text Sync är inte borttaget. " + MainForm.Friendly(ex), "Text Sync", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Log.Info("Avinstallerar från " + dir + (data ? ", även inställningar och verktyg" : ""));
            CleanUp(dir);
            Unregister();
            string kept = data ? RemoveData(Log.Dir) : "";
            MessageBox.Show("Text Sync är borttaget. Dina filmer och undertexter är orörda." + kept, "Text Sync", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (!admin) DeleteLater(dir, true);
        }

        // Ett program kan inte ta bort sin egen fil: kommandotolken gör det strax efter att vi har stängts.
        // all = hela programmet, och mappen om den då är tom (rmdir utan /s). Annars bara den förra versionens fil.
        internal static void DeleteLater(string dir, bool all)
        {
            string exe = Path.Combine(dir, ExeName), old = Path.Combine(dir, OldPattern), half = Path.Combine(dir, NewName), sys = Environment.SystemDirectory;
            if (!all && Directory.GetFiles(dir, OldPattern).Length == 0) return;
            Process.Start(new ProcessStartInfo(Path.Combine(sys, "cmd.exe"),
                "/d /c \"" + Path.Combine(sys, "ping.exe") + " -n 3 127.0.0.1 >nul & del /q \"" + old + "\"" + (all ? " \"" + exe + "\" \"" + half + "\" & rmdir \"" + dir + "\"" : "") + "\"")
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = sys }).Dispose();
        }

        // Tar bort inställningar, verktyg och sparade analyser. Kopior av undertexter som en gammal version skrev över (undo) är användarens
        // enda original och lämnas kvar. Returnerar en mening om det som är kvar, eller "".
        internal static string RemoveData(string root)
        {
            bool left = false, copies = false;
            string undo = Path.Combine(root, "undo");
            try
            {
                if (!Directory.Exists(root)) return "";
                if (Directory.Exists(undo))
                    foreach (var f in Directory.GetFiles(undo, "*", SearchOption.AllDirectories)) if (!Path.GetFileName(f).Equals("manifest.txt", StringComparison.OrdinalIgnoreCase)) copies = true;
                foreach (var d in Directory.GetDirectories(root)) if (!copies || !MainForm.SamePath(d, undo)) try { Directory.Delete(d, true); } catch { left = true; }
                foreach (var f in Directory.GetFiles(root)) try { File.Delete(f); } catch { left = true; }
                if (!left && !copies) Directory.Delete(root, false);
            }
            catch { left = true; }
            return (copies ? "\n\nKopior av undertexter som Text Sync en gång har skrivit över finns kvar i " + undo : "") + (left ? "\n\nNågra filer gick inte att ta bort. De ligger i " + root : "");
        }

        // all = också Text Sync som körs utan att vara installerat. Det använder samma inställningar och verktyg.
        static bool OthersRunning(bool all)
        {
            int me = Process.GetCurrentProcess().Id; bool any = false;
            foreach (var p in Process.GetProcesses())
                using (p) try { if (p.Id != me && p.ProcessName.StartsWith("TextSync", StringComparison.OrdinalIgnoreCase) && (all || MainForm.SamePath(p.MainModule.FileName, Application.ExecutablePath))) any = true; } catch { }
            return any;
        }

        // ------------------------------------------------------------ genvägar
        static void Shortcut(string lnk, string exe)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(lnk));
                var o = (IShellLinkW)new ShellLink();
                o.SetPath(exe); o.SetWorkingDirectory(Path.GetDirectoryName(exe)); o.SetIconLocation(exe, 0); o.SetDescription("Synka undertexter med filmen");
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Save(lnk, true);
                Marshal.FinalReleaseComObject(o);
            }
            catch (Exception ex) { Log.Error("Genvägen kunde inte skapas: " + lnk, ex); }   // programmet är ändå installerat
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr d, uint fl);
            void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r); void Resolve(IntPtr h, uint f); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }
    }
}
