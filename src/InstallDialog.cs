// Text Sync - fönstren Installera (välj mapp) och Avinstallera. Själva arbetet görs i Installer.cs.
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TextSync
{
    public class InstallDialog : Form
    {
        readonly TextBox dirBox; readonly CheckBox desk; readonly Label err;
        public Installer.Setup Done;   // installationen, när DialogResult är OK

        // atStart = fönstret visas innan huvudfönstret (DialogResult.Ignore = kör utan att installera). Annars öppnat med länken Installera….
        public InstallDialog(bool atStart)
        {
            string have = Installer.InstalledDir, ver = Installer.InstalledVersion;
            bool move = Installer.IsOldDefault(have), update = have != null, same = update && !UpdateCheck.IsNewer(Program.Version, ver);
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Text Sync " + Program.Version; Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = atStart;
            StartPosition = atStart ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            BackColor = Theme.Card; ForeColor = Theme.Fg; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Padding = new Padding(18, 14, 18, 14) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Action<Control> row = c => { t.Controls.Add(c); t.SetColumnSpan(c, 2); };
            row(new Label { Text = same ? "Installera om Text Sync" : update ? "Uppdatera Text Sync" : "Installera Text Sync", AutoSize = true, Font = new Font("Segoe UI Semibold", 13F), Margin = new Padding(0, 0, 0, 6) });
            row(new Label { AutoSize = true, MaximumSize = new Size(520, 0), Margin = new Padding(0, 0, 0, 12), UseMnemonic = false,
                Text = same ? "Version " + ver + " är redan installerad. Den installeras om" + (move ? " i Windows vanliga programmapp" : "") + ", och inställningarna följer med."
                              : update ? "Version " + ver + " är installerad. Den byts mot " + Program.Version + (move ? " och flyttas till Windows vanliga programmapp" : "") + ". Inställningarna följer med."
                              : "Programmet hamnar i Startmenyn och kan sedan uppdatera sig med ett klick." });
            row(new Label { Text = "&Mapp:", AutoSize = true, Margin = new Padding(0, 0, 0, 2) });
            dirBox = new TextBox { Width = 410, Text = have == null || move ? Installer.DefaultDir : have, Margin = new Padding(0, 3, 8, 0), AccessibleName = "Mapp att installera i" };
            var browse = Btn("&Bläddra…", false); browse.Width = 100; browse.Margin = new Padding(0, 1, 0, 0);
            browse.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { Description = "Välj var Text Sync ska installeras. En egen mapp för programmet skapas där." })
                    if (d.ShowDialog(this) == DialogResult.OK) { dirBox.Text = Installer.WithOwnFolder(d.SelectedPath); err.Text = ""; }
            };
            t.Controls.Add(dirBox); t.Controls.Add(browse);
            desk = new CheckBox { Text = "Genväg på &skrivbordet", AutoSize = true, Margin = new Padding(0, 10, 0, 0),
                Checked = !update || File.Exists(Path.Combine(Installer.Desktop, "Text Sync.lnk")) };
            row(desk);
            row(new Label { Text = "Frågar Windows om Text Sync får göra ändringar på datorn: svara Ja.", AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = Theme.Muted, Margin = new Padding(0, 10, 0, 0) });
            err = new Label { AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = Theme.Err, Margin = new Padding(0, 8, 0, 8), UseMnemonic = false };
            row(err);

            var ok = Btn(same ? "&Installera om" : update ? "&Uppdatera" : "&Installera", true); ok.Width = 120;
            ok.Click += (s, e) => DoInstall();
            var no = Btn(atStart ? "&Kör utan att installera" : "Avbryt", false); no.Width = atStart ? 180 : 100;
            no.DialogResult = atStart ? DialogResult.Ignore : DialogResult.Cancel;
            var btns = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.RightToLeft, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
            no.Margin = new Padding(8, 0, 0, 0); ok.Margin = new Padding(0);
            btns.Controls.Add(no); btns.Controls.Add(ok);
            row(btns);
            Controls.Add(t);
            AcceptButton = ok; if (!atStart) CancelButton = no;
            Theme.Apply(this, null);
            if (!Theme.HC) ok.ForeColor = Color.White;
            ResumeLayout(true);
            Shown += (s, e) => { Activate(); ok.Focus(); };
        }

        internal static Button Btn(string text, bool primary)
        {
            return new Button { Text = text, Height = 30, FlatStyle = Theme.HC ? FlatStyle.System : FlatStyle.Flat, Tag = primary ? "primary" : "secondary", Cursor = Theme.Hand };
        }

        void DoInstall()
        {
            string dir = dirBox.Text.Trim().Trim('"');
            string fel = Installer.CheckDir(dir);
            if (fel != null) { err.Text = fel; dirBox.Focus(); return; }
            string newer = Installer.NewerIn(dir);
            if (newer != null) { err.Text = "I mappen finns redan en nyare version, " + newer + ". Starta den i stället, eller välj en annan mapp."; dirBox.Focus(); return; }
            Enabled = false; UseWaitCursor = true;
            try
            {
                Done = Installer.Install(Application.ExecutablePath, dir, desk.Checked);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Log.Error("Installationen misslyckades", ex);
                err.Text = "Det gick inte att installera: " + MainForm.Friendly(ex);
            }
            finally { Enabled = true; UseWaitCursor = false; }
        }
    }

    public class UninstallDialog : Form
    {
        readonly CheckBox data;
        public bool RemoveData { get { return data.Checked; } }

        public UninstallDialog()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Avinstallera Text Sync"; Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Card; ForeColor = Theme.Fg; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(18, 14, 18, 14) };
            t.Controls.Add(new Label { Text = "Vill du ta bort Text Sync från datorn? Dina filmer och undertexter rörs inte.", AutoSize = true, MaximumSize = new Size(460, 0), Margin = new Padding(0, 0, 0, 10) });
            data = new CheckBox { Text = "Ta också bort inställningar och hämtade verktyg", AutoSize = true, Margin = new Padding(0) };
            t.Controls.Add(data);
            t.Controls.Add(new Label { Text = "Frigör upp till ett par GB. Det går då inte längre att ångra en säsongssynk i programmet.", AutoSize = true, MaximumSize = new Size(440, 0), ForeColor = Theme.Muted, Margin = new Padding(20, 2, 0, 14) });
            var ok = InstallDialog.Btn("Avinstallera", true); ok.Width = 120; ok.DialogResult = DialogResult.OK; ok.Margin = new Padding(0);
            var no = InstallDialog.Btn("Avbryt", false); no.Width = 100; no.DialogResult = DialogResult.Cancel; no.Margin = new Padding(8, 0, 0, 0);
            var btns = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.RightToLeft, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
            btns.Controls.Add(no); btns.Controls.Add(ok);
            t.Controls.Add(btns); Controls.Add(t);
            CancelButton = no;
            Theme.Apply(this, null);
            if (!Theme.HC) ok.ForeColor = Color.White;
            ResumeLayout(true);
            Shown += (s, e) => { Activate(); no.Focus(); };
        }
    }
}
