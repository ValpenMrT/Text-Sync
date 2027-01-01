// Text Sync - den del av installationen som kräver administratör: programfilen i en skyddad mapp, t.ex. C:\Program Files.
// Programmet startar en kopia av sig självt med administratörsrätt (Windows frågar en gång). Kopian byter bara filen, väntar på besked och
// städar eller ångrar. Genvägar, registret och starten av den nya versionen sköts utan administratör, så att Text Sync aldrig körs med den rätten.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace TextSync
{
    public sealed class InstallHelper : IDisposable
    {
        public const string PlaceArg = "--admin-place", RemoveArg = "--admin-remove";
        const int OkCode = 0, FailCode = 1, WrongFileCode = 2, RollbackCode = 4;
        const int UserSaidNo = 1223;   // ERROR_CANCELLED

        readonly Process p; readonly EventWaitHandle ready, commit, undo; readonly string dir;

        // ------------------------------------------------------------ i det vanliga programmet
        // Lägger filen source (med kontrollsumman sha) i dir. Returnerar när den är på plats. Sedan måste Commit eller Undo anropas.
        // prev = mappen som programmet flyttas från, eller null.
        public InstallHelper(string source, string sha, string dir, string prev)
        {
            this.dir = dir;
            string id = Guid.NewGuid().ToString("N");
            ready = Create(id, "ready"); commit = Create(id, "commit"); undo = Create(id, "undo");
            try
            {
                p = Elevate(PlaceArg + " " + id + " " + Process.GetCurrentProcess().Id + " " + sha + " \"" + source + "\" \"" + dir + "\"" + (prev != null ? " \"" + prev + "\"" : ""));
                for (;;)
                {
                    bool gone = p.HasExited;
                    if (ready.WaitOne(200)) return;
                    if (gone) throw new UserMessageException(p.ExitCode == WrongFileCode ? "Programfilen ändrades under tiden och har inte använts. Försök igen."
                        : "Programfilen gick inte att lägga i " + dir + ".");
                }
            }
            catch { Dispose(); throw; }
        }

        // Den nya versionen har startat: ta bort den gamla filen
        public void Commit() { commit.Set(); Dispose(); }

        // Den nya versionen startade inte: lägg tillbaka den gamla filen
        public void Undo()
        {
            undo.Set();
            bool ok = p.WaitForExit(30000) && p.ExitCode == OkCode;
            Dispose();
            if (!ok) throw new Installer.RollbackException(Installer.OldFile(dir), null);
        }

        public void Dispose() { ready.Dispose(); commit.Dispose(); undo.Dispose(); if (p != null) p.Dispose(); }

        // Startar borttagningen av programfilen, som väntar tills det här programmet har stängts
        public static void RemoveAfterExit() { Elevate(RemoveArg + " " + Process.GetCurrentProcess().Id).Dispose(); }

        static Process Elevate(string args)
        {
            try { return Process.Start(new ProcessStartInfo(Application.ExecutablePath, args) { UseShellExecute = true, Verb = "runas", WorkingDirectory = Environment.SystemDirectory }); }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == UserSaidNo) throw new UserMessageException("Windows behöver ditt godkännande. Försök igen och svara Ja när Windows frågar.", ex);
                throw new UserMessageException("Windows lät inte Text Sync ändra i programmappen (" + ex.Message.TrimEnd('.') + ").", ex);
            }
        }

        // Administratören kan vara ett annat konto än användarens, så båda måste få använda signalerna
        static EventWaitHandle Create(string id, string what)
        {
            var sec = new EventWaitHandleSecurity(); bool isNew;
            foreach (var who in new IdentityReference[] { WindowsIdentity.GetCurrent().User, new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) })
                sec.AddAccessRule(new EventWaitHandleAccessRule(who, EventWaitHandleRights.FullControl, AccessControlType.Allow));
            return new EventWaitHandle(false, EventResetMode.ManualReset, Name(id, what), out isNew, sec);
        }
        static string Name(string id, string what) { return @"Local\TextSync_admin_" + id + "_" + what; }

        // ------------------------------------------------------------ med administratörsrätt
        // Körs från Main. Visar inga fönster. Returnerar programmets slutkod.
        public static int Run(string[] a)
        {
            try
            {
                if (a[0] == RemoveArg)
                {
                    WaitForExit(a[1], -1);
                    Installer.DeleteLater(Path.GetDirectoryName(Application.ExecutablePath), true);   // alltid den egna mappen, aldrig en sökväg utifrån
                    return OkCode;
                }
                return Place(a[1], a[2], a[3], a[4], Installer.FullDir(a[5]), a.Length > 6 ? Installer.FullDir(a[6]) : null, 60000);
            }
            catch (Exception ex) { Log.Error("Ändringen i programmappen misslyckades", ex); return FailCode; }
        }

        internal static int Place(string id, string pid, string sha, string source, string dir, string prev, int waitMs)
        {
            using (var ready = EventWaitHandle.OpenExisting(Name(id, "ready")))
            using (var commit = EventWaitHandle.OpenExisting(Name(id, "commit")))
            using (var undo = EventWaitHandle.OpenExisting(Name(id, "undo")))
            {
                // läses en gång och kontrolleras i minnet, så att filen inte kan bytas mellan kontrollen och kopieringen
                byte[] data = File.ReadAllBytes(source);
                if (!Sha(data).Equals(sha, StringComparison.OrdinalIgnoreCase)) return WrongFileCode;
                string old = Installer.PutFile(data, dir);
                ready.Set();
                // stängs programmet utan besked får allt ligga: det är inte säkert att den nya versionen går att starta
                while (WaitHandle.WaitAny(new WaitHandle[] { commit, undo }, 500) == WaitHandle.WaitTimeout) if (!Running(pid)) return OkCode;
                if (undo.WaitOne(0))
                {
                    try { Installer.TakeBack(dir, old); return OkCode; }
                    catch (Exception ex) { Log.Error("Den gamla programfilen kunde inte läggas tillbaka", ex); return RollbackCode; }
                }
                WaitForExit(pid, waitMs);   // den gamla filen körs tills dess
                Installer.RemoveOld(dir);
                if (prev != null && !MainForm.SamePath(prev, dir)) Installer.RemoveProgram(prev);
                // vid en uppdatering är det den gamla filen som körs här, så resten får tas bort när vi har stängts
                Installer.DeleteLater(dir, false);
                return OkCode;
            }
        }

        internal static string Sha(byte[] data) { using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(data)).Replace("-", ""); }
        static bool Running(string pid) { try { using (var q = Process.GetProcessById(int.Parse(pid))) return !q.HasExited; } catch { return false; } }
        static void WaitForExit(string pid, int ms) { try { using (var q = Process.GetProcessById(int.Parse(pid))) q.WaitForExit(ms); } catch { } }
    }
}
