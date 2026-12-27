// Text Sync - användargränssnitt: rätta texter som är skrivna med bara stora bokstäver (reglerna finns i Casing.cs, Claude i Claude.cs)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TextSync
{
    public partial class MainForm
    {
        // Texten som länken gäller: den synkade om det finns en, annars den i ruta 2
        bool CapsPending()
        {
            var c = result != null ? result.Output : tgtCues;
            return c != null && Casing.IsCapsText(c);
        }

        void UpdateCapsLink()
        {
            if (capsLink == null || busy) return;
            bool fix = CapsPending(), save = !fix && capsFixed && result == null && tgtCues != null;
            capsLink.Visible = fix || save;
            capsLink.Text = fix ? "Texten har bara stora bokstäver. Rätta…" : "Spara texten utan synk…";
            tips.SetToolTip(capsLink, fix ? "Gör om till små bokstäver, med stor bokstav först i meningen och i namn. Rättar du efter synken hämtas namnen ur referensen." : "Sparar den rättade texten med de tider den har nu.");
        }

        // idx = raderna i den synkade texten (null = alla). Med Claude påslaget i Inställningar avgör Claude skiftläget,
        // och de egna reglerna används för rader där svaret saknas eller ändrar något annat än stora och små bokstäver.
        async Task FixCaps(List<int> idx)
        {
            if (busy) return;
            var before = result;
            var src = result != null ? result.Output : tgtCues;
            if (src == null) return;
            var reference = result != null ? (refIsText && refHasText ? refCuesUsed : null) : refSrtCues;
            var rows = Enumerable.Range(0, src.Count).Where(i => (idx == null || idx.Contains(i)) && Casing.IsCaps(src[i].Text)).ToList();
            if (rows.Count == 0) return;
            bool ai = ClaudeCode.ForCaps;
            List<Cue> fixedCues = null; string note = ""; int changed = 0, byClaude = 0;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            SetBusy(true, "Rättar stora bokstäver…");
            string status = "";
            try
            {
                await Task.Run(() =>
                {
                    var names = Casing.Names(reference, src);
                    fixedCues = Casing.Fix(src, rows, names, out changed);
                    if (!ai) return;
                    Progress(0, "Kontrollerar Claude Code…");
                    var st = ClaudeCode.Check(token);
                    if (!st.Ready) { note = " Claude användes inte: " + st.Text + " Se Inställningar."; return; }
                    string error;
                    var known = new HashSet<string>(Casing.Names(null, src).Values);
                    var ans = ClaudeCode.FixCase(rows.Select(i => src[i].Text).ToList(), names.Values.Where(n => !known.Contains(n)).Distinct(),
                        (p, s) => { if (!token.IsCancellationRequested) Progress(p, s); }, token, out error);
                    for (int k = 0; k < rows.Count; k++)
                    {
                        if (ans[k] == null || (Casing.IsCaps(ans[k]) && !Casing.IsCaps(fixedCues[rows[k]].Text))) continue;
                        var c = src[rows[k]].Clone(); c.Text = ans[k]; fixedCues[rows[k]] = c; byClaude++;
                    }
                    note = error != null ? " Claude kunde inte göra " + (byClaude > 0 ? "resten" : "det") + " (" + error.TrimEnd('.') + "), så " + (rows.Count - byClaude) + " rader är rättade med de egna reglerna."
                        : " Rättat med Claude" + (byClaude < rows.Count ? ", utom " + (rows.Count - byClaude) + " rader som är rättade med de egna reglerna." : ".");
                    changed = rows.Count(i => fixedCues[i].Text != src[i].Text);
                });
                token.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException) { fixedCues = null; status = "Avbrutet. Texten är inte ändrad."; }
            catch (Exception ex)
            {
                fixedCues = null;
                Log.Error("Kunde inte rätta stora bokstäver", ex);
                status = "Texten kunde inte rättas: " + Friendly(ex);
            }
            finally
            {
                cts = null;
                SetBusy(false, status);
                undoLink.Visible = undo.Count > 0 || capsBefore != null;   // SetBusy dolde länken
            }
            if (fixedCues == null || IsDisposed) return;
            string done = (changed == 1 ? "1 rad rättad" : changed + " rader rättade") + " till vanliga bokstäver." + note;
            string log = "Stora bokstäver: " + changed + " rader rättade, " + byClaude + " av dem med Claude";
            if (before != null) Changed(fixedCues, null, done + " Kontrollera namnen. Ctrl+Z ångrar.", log);
            else
            {
                capsBefore = src; tgtCues = fixedCues; capsFixed = true;
                Log.Info(log);
                UpdateButtons();
                SetStatus(done + (reference == null ? " Fler namn blir rätt om du rättar efter synken i stället: klicka Ångra och synka först." : " Kontrollera namnen."), false);
                undoLink.Visible = true;
            }
        }

        // Ångra före synken: texten i ruta 2 blir som i filen igen
        bool UndoCaps()
        {
            if (busy || result != null || capsBefore == null) return false;
            tgtCues = capsBefore; capsBefore = null; capsFixed = false;
            undoLink.Visible = false; openLink.Visible = false;
            UpdateButtons();
            SetStatus("Rättningen av stora bokstäver ångrades.", false);
            return true;
        }

        // Sparar den rättade texten med tiderna den hade i filen. Valen i Inställningar om vad som tas bort gäller som vid Spara SRT…
        void SaveUnsynced()
        {
            if (busy || tgtCues == null || string.IsNullOrEmpty(tgtLoadedPath)) return;
            string dir = Path.GetDirectoryName(tgtLoadedPath);
            string def = FreePath(Path.Combine(dir, Path.GetFileNameWithoutExtension(tgtLoadedPath) + ".srt"), "rättad");
            using (var d = new SaveFileDialog { Title = "Spara texten utan synk", Filter = "SRT-undertext (*.srt)|*.srt", FileName = Path.GetFileName(def), InitialDirectory = dir })
            {
                if (!AskNewFile(d)) return;
                try
                {
                    int n1, n2;
                    var cues = tgtCues;
                    if (hiCheck.Checked) { var clean = Sdh.Apply(cues, out n1, out n2); if (clean.Count > 0) cues = clean; }
                    if (plainCheck.Checked) cues = Markup.StripAll(cues, out n1);
                    SaveWithBackup(d.FileName, tgtLoadedPath, cues);
                    lastOutput = d.FileName;
                    SetStatus("✔ Sparad utan synk: " + Path.GetFileName(d.FileName) + "." + LastSaveNote, true);
                    openLink.Visible = true;
                    Log.Info("Sparad utan synk: " + d.FileName);
                }
                catch (Exception ex)
                {
                    Log.Error("Kunde inte spara " + d.FileName, ex);
                    MessageBox.Show(this, "Kunde inte spara: " + Friendly(ex), Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
