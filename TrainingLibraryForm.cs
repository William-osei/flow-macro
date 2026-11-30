using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FarmMacro
{
    /// <summary>Local named taught tasks. Loading is an explicit, stopped action.</summary>
    public sealed class TrainingLibraryForm : Form
    {
        readonly Func<TrainingModule> capture;
        readonly Action<TrainingModule> apply;
        readonly Func<bool> busy;
        readonly bool previewMode;
        readonly TrainingLibrary library;
        readonly List<string> savedNames = new List<string>();
        readonly ListBox names = new ListBox();
        readonly TextBox search = new TextBox();
        readonly TextBox taskName = new TextBox();
        readonly Label count = new Label();
        readonly Label summary = new Label();
        readonly Label status = new Label();
        readonly Button load;
        readonly Button export;
        readonly Button remove;
        readonly ToolTip tips = new ToolTip();
        readonly Icon appIcon;
        bool refreshing;

        public TrainingLibraryForm(Func<TrainingModule> capture, Action<TrainingModule> apply, Func<bool> busy, bool previewMode)
            : this(capture, apply, busy, previewMode, previewMode ? new TrainingLibrary(Path.Combine(Path.GetTempPath(), "FlowMacro-training-preview-" + Guid.NewGuid().ToString("N"))) : new TrainingLibrary()) { }

        public TrainingLibraryForm(Func<TrainingModule> capture, Action<TrainingModule> apply, Func<bool> busy, bool previewMode, TrainingLibrary library)
        {
            if (capture == null || apply == null || busy == null || library == null) throw new ArgumentNullException();
            this.capture = capture; this.apply = apply; this.busy = busy; this.previewMode = previewMode; this.library = library;
            Text = BrandAssets.AppName + " - Taught tasks"; Size = new Size(820, 560); MinimumSize = new Size(720, 450);
            StartPosition = FormStartPosition.CenterParent; BackColor = UiTheme.Background; ForeColor = UiTheme.Text; Font = UiTheme.BodyFont;
            appIcon = BrandAssets.LoadIcon(); Icon = appIcon; UiTheme.StyleWindow(this);
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16), ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); Controls.Add(layout);
            TableLayoutPanel header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); header.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.Controls.Add(new Label { Text = "Your taught tasks", Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = UiTheme.Text, Dock = DockStyle.Fill, Margin = Padding.Empty }, 0, 0);
            header.Controls.Add(new Label { Text = "Local screen regions and recorded actions. Loading always stays stopped.", ForeColor = UiTheme.Muted, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 0, 0), AutoEllipsis = true }, 0, 1); layout.Controls.Add(header, 0, 0);

            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 244)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.Controls.Add(body, 0, 1);
            CardPanel listCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 0), CornerRadius = 12 };
            TableLayoutPanel listLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            listLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25)); listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); listLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
            count.Dock = DockStyle.Fill; count.Margin = Padding.Empty; count.ForeColor = UiTheme.Muted; count.Font = UiTheme.ButtonFont; listLayout.Controls.Add(count, 0, 0);
            TableLayoutPanel find = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 7) };
            find.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34)); find.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); find.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            find.Controls.Add(new Label { Text = "Find", Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = UiTheme.Muted, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 8.5F) }, 0, 0);
            search.Dock = DockStyle.Fill; search.Margin = Padding.Empty; StyleText(search); search.MaxLength = 60; search.AccessibleName = "Find a taught task";
            search.TextChanged += delegate { FilterNames(); }; search.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { search.Clear(); e.SuppressKeyPress = true; } }; find.Controls.Add(search, 1, 0); listLayout.Controls.Add(find, 0, 1);
            tips.SetToolTip(search, "Filter saved task names. Escape clears the filter.");
            names.Dock = DockStyle.Fill; names.Margin = Padding.Empty; names.BorderStyle = BorderStyle.None; names.IntegralHeight = false; names.BackColor = UiTheme.Surface; names.ForeColor = UiTheme.Text; names.DrawMode = DrawMode.OwnerDrawFixed; names.ItemHeight = 38;
            names.AccessibleName = "Saved taught tasks"; names.DrawItem += DrawName; names.SelectedIndexChanged += delegate { SelectName(); }; names.DoubleClick += delegate { LoadSelected(); }; listLayout.Controls.Add(names, 0, 2);
            LinkLabel openFolder = new LinkLabel { Text = "Open task folder", Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = ContentAlignment.BottomLeft, LinkColor = UiTheme.Accent, ActiveLinkColor = UiTheme.Text, VisitedLinkColor = UiTheme.Accent };
            openFolder.LinkClicked += delegate { OpenFolder(); }; listLayout.Controls.Add(openFolder, 0, 3); listCard.Controls.Add(listLayout); body.Controls.Add(listCard, 0, 0);

            CardPanel details = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(14), Margin = Padding.Empty, CornerRadius = 12 };
            TableLayoutPanel editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Margin = Padding.Empty };
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int height in new[] { 24, 18, 28, 40, 36 }) editor.RowStyles.Add(new RowStyle(SizeType.Absolute, height)); editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            editor.Controls.Add(new Label { Text = "Keep your teaching", Dock = DockStyle.Fill, Margin = Padding.Empty, Font = new Font("Segoe UI", 13F, FontStyle.Bold) }, 0, 0);
            editor.Controls.Add(new Label { Text = "TASK NAME", Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = UiTheme.Muted, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft }, 0, 1);
            taskName.Dock = DockStyle.Fill; taskName.Margin = new Padding(0, 2, 0, 3); taskName.MaxLength = 60; taskName.AccessibleName = "Name for the current teaching draft"; StyleText(taskName); editor.Controls.Add(taskName, 0, 2);
            TableLayoutPanel mainActions = Row(2);
            Button save = Button("Save current", delegate { SaveCurrent(); }, true); load = Button("Load selected", delegate { LoadSelected(); }, false);
            mainActions.Controls.Add(save, 0, 0); mainActions.Controls.Add(load, 1, 0); editor.Controls.Add(mainActions, 0, 3);
            tips.SetToolTip(save, "Save the current Teach & run draft under the name above. Incomplete teaching can be saved.");
            tips.SetToolTip(load, "Load the selected saved task into Teach & run. It will stay stopped.");
            TableLayoutPanel files = Row(3); Button import = Button("Import", delegate { Import(); }, false); export = Button("Export", delegate { Export(); }, false); remove = Button("Delete", delegate { Delete(); }, false); ((ModernButton)remove).Danger = true;
            files.Controls.Add(import, 0, 0); files.Controls.Add(export, 1, 0); files.Controls.Add(remove, 2, 0); editor.Controls.Add(files, 0, 4);
            summary.Dock = DockStyle.Fill; summary.Margin = new Padding(1, 6, 0, 0); summary.ForeColor = UiTheme.Muted; summary.UseMnemonic = false; summary.AutoEllipsis = true; editor.Controls.Add(summary, 0, 5);
            editor.Controls.Add(new Label { Text = "Exports include the taught image crops.", Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = UiTheme.Muted, Font = new Font("Segoe UI", 8.5F), AutoEllipsis = true, TextAlign = ContentAlignment.BottomLeft }, 0, 6);
            details.Controls.Add(editor); body.Controls.Add(details, 1, 0);

            TableLayoutPanel footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96)); footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            status.Dock = DockStyle.Fill; status.Margin = Padding.Empty; status.ForeColor = UiTheme.Muted; status.AutoEllipsis = true; status.UseMnemonic = false; status.TextAlign = ContentAlignment.MiddleLeft; footer.Controls.Add(status, 0, 0);
            Button close = Button("Close", delegate { Close(); }, false); close.Margin = Padding.Empty; close.DialogResult = DialogResult.Cancel; footer.Controls.Add(close, 1, 0); CancelButton = close; layout.Controls.Add(footer, 0, 2);
            taskName.Text = "My taught task";
            if (!previewMode && !busy()) try { taskName.Text = capture().Name; } catch (Exception ex) { SetStatus(ex.Message, true); }
            RefreshNames(taskName.Text); SetStatus("Save current keeps the open teaching draft. Loading stays stopped.", false);
            Shown += delegate {
                if (previewMode) return;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width - 16), Math.Min(MinimumSize.Height, area.Height - 16));
                Size = new Size(Math.Min(Width, area.Width - 16), Math.Min(Height, area.Height - 16));
            };
            Disposed += delegate { tips.Dispose(); appIcon.Dispose(); };
        }
        static void StyleText(TextBox box) { box.BackColor = UiTheme.SurfaceRaised; box.ForeColor = UiTheme.Text; box.BorderStyle = BorderStyle.FixedSingle; }
        static Button Button(string text, EventHandler action, bool primary)
        {
            Button button = new ModernButton { Text = text, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 7, 3) }; UiTheme.StyleButton(button, primary); button.Click += action; return button;
        }
        static TableLayoutPanel Row(int columns)
        {
            TableLayoutPanel row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, RowCount = 1, Margin = Padding.Empty }; row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int column = 0; column < columns; column++) row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns)); return row;
        }
        protected override bool ShowWithoutActivation { get { return previewMode || base.ShowWithoutActivation; } }
        void SetStatus(string message, bool error) { status.Text = message; status.ForeColor = error ? UiTheme.Error : UiTheme.Muted; tips.SetToolTip(status, message); }
        bool Ready()
        {
            if (previewMode) { SetStatus("Interface preview only. Task files and playback are unchanged.", false); return false; }
            if (busy()) { SetStatus("Stop all teaching and macro playback before managing tasks.", true); return false; } return true;
        }
        string SelectedName { get { return names.SelectedItem as string; } }
        void RefreshNames(string select)
        {
            try { savedNames.Clear(); savedNames.AddRange(library.ListNames()); FilterNames(false); if (select != null && names.Items.Contains(select)) names.SelectedItem = select; }
            catch (Exception ex) { SetStatus("Could not read taught tasks: " + ex.Message, true); }
        }
        void FilterNames()
        {
            FilterNames(true);
        }
        void FilterNames(bool selectFirst)
        {
            string previous = SelectedName; refreshing = true;
            try {
                names.Items.Clear(); string filter = search.Text.Trim();
                foreach (string name in savedNames) if (name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) names.Items.Add(name);
                if (previous != null && names.Items.Contains(previous)) names.SelectedItem = previous; else if (selectFirst && names.Items.Count > 0) names.SelectedIndex = 0;
                count.Text = "SAVED TASKS  " + names.Items.Count + (filter.Length > 0 ? " / " + savedNames.Count : "");
            } finally { refreshing = false; }
            SelectName();
        }
        void SelectName()
        {
            if (refreshing) return; bool selected = SelectedName != null; load.Enabled = export.Enabled = remove.Enabled = selected;
            if (!selected) { summary.Text = "Save your Teach & run draft here.\r\nYou can keep incomplete tasks.\r\nLoading never starts playback."; return; }
            try {
                TrainingModule module = library.Load(SelectedName); taskName.Text = module.Name;
                int ready = 0, actions = 0, crops = 0;
                foreach (TrainingStage stage in module.Stages) { if (stage.Before != null) crops++; if (stage.After != null) crops++; actions += stage.Actions.Count; if (stage.Before != null && stage.After != null && stage.Actions.Count > 0) ready++; }
                summary.Text = ready + " / " + module.Stages.Count + (module.Stages.Count == 1 ? " step taught · " : " steps taught · ") + actions.ToString("N0") + " events\r\n" + crops + " local image crops\r\nApp: " + (String.IsNullOrWhiteSpace(module.ProcessName) ? "Not assigned yet" : module.ProcessName);
                tips.SetToolTip(summary, summary.Text + "\r\nA complete step needs a start region, balanced actions and a result region.");
            } catch (Exception ex) { load.Enabled = export.Enabled = remove.Enabled = false; summary.Text = "This task could not be read.\r\n\r\n" + ex.Message; }
        }
        void DrawName(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= names.Items.Count) return; bool selected = (e.State & DrawItemState.Selected) != 0;
            using (Brush brush = new SolidBrush(selected ? UiTheme.SurfaceRaised : UiTheme.Surface)) e.Graphics.FillRectangle(brush, e.Bounds);
            if (selected) using (Brush brush = new SolidBrush(UiTheme.Accent)) e.Graphics.FillRectangle(brush, e.Bounds.X, e.Bounds.Y + 4, 3, e.Bounds.Height - 8);
            Rectangle text = Rectangle.Inflate(e.Bounds, -9, 0); TextRenderer.DrawText(e.Graphics, Convert.ToString(names.Items[e.Index]), names.Font, text, UiTheme.Text, TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        void SaveCurrent()
        {
            if (!Ready()) return;
            try {
                TrainingModule module = capture().Clone(); module.Name = taskName.Text.Trim(); module.ValidateDraft();
                if (savedNames.Contains(module.Name) && MessageBox.Show(this, "Replace the saved task with the current teaching draft?", BrandAssets.AppName + " - Save task", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                library.Save(module); search.Clear(); RefreshNames(module.Name); SetStatus("Saved locally. Your teaching and playback stay stopped.", false);
            } catch (Exception ex) { SetStatus("Could not save task: " + ex.Message, true); }
        }
        void LoadSelected()
        {
            if (!Ready() || SelectedName == null) return;
            try { TrainingModule module = library.Load(SelectedName); apply(module.Clone()); SetStatus("Loaded stopped. Review the task in Teach & run before practicing.", false); }
            catch (Exception ex) { SetStatus("Could not load task: " + ex.Message, true); }
        }
        void Import()
        {
            if (!Ready()) return;
            using (OpenFileDialog dialog = new OpenFileDialog { Title = "Import a taught task", Filter = "Taught task (*.flowtask.json)|*.flowtask.json|JSON (*.json)|*.json", CheckFileExists = true })
                if (dialog.ShowDialog(this) == DialogResult.OK) ImportFile(dialog.FileName);
        }
        internal void ImportFile(string path)
        {
            if (!Ready()) return;
            try {
                TrainingModule module = TrainingTransfer.Import(path); string original = module.Name; int suffix = 2;
                HashSet<string> existing = new HashSet<string>(savedNames, StringComparer.OrdinalIgnoreCase);
                while (existing.Contains(module.Name)) { string tail = " (" + suffix++ + ")"; module.Name = original.Substring(0, Math.Min(original.Length, 60 - tail.Length)) + tail; }
                library.Save(module); search.Clear(); RefreshNames(module.Name); SetStatus("Imported into the local library. Load selected when ready; playback stays stopped.", false);
            } catch (Exception ex) { SetStatus("Could not import task: " + ex.Message, true); }
        }
        void Export()
        {
            if (!Ready() || SelectedName == null) return;
            try {
                TrainingModule module = library.Load(SelectedName); string filename = module.Name; foreach (char invalid in Path.GetInvalidFileNameChars()) filename = filename.Replace(invalid, '_');
                using (SaveFileDialog dialog = new SaveFileDialog { Title = "Export selected taught task", Filter = "Taught task (*.flowtask.json)|*.flowtask.json", FileName = filename + ".flowtask.json", AddExtension = true, DefaultExt = "flowtask.json", OverwritePrompt = true })
                    if (dialog.ShowDialog(this) == DialogResult.OK) { TrainingTransfer.Export(module, dialog.FileName); SetStatus("Exported the selected task, including its image crops. Playback stays stopped.", false); }
            } catch (Exception ex) { SetStatus("Could not export task: " + ex.Message, true); }
        }
        void Delete()
        {
            if (!Ready() || SelectedName == null) return; string selected = SelectedName;
            if (MessageBox.Show(this, "Delete the saved task “" + selected + "”? The open teaching draft will be kept.", BrandAssets.AppName + " - Delete task", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { library.Delete(selected); RefreshNames(null); SetStatus("Deleted the saved task. The open teaching draft is unchanged.", false); }
            catch (Exception ex) { SetStatus("Could not delete task: " + ex.Message, true); }
        }
        void OpenFolder()
        {
            if (!Ready()) return;
            try { Directory.CreateDirectory(library.FolderPath); Process.Start("explorer.exe", "\"" + library.FolderPath + "\""); }
            catch (Exception ex) { SetStatus("Could not open task folder: " + ex.Message, true); }
        }
        public void RenderPreview(string path, Size size)
        {
            if (!previewMode) throw new InvalidOperationException("Preview mode is required.");
            MinimumSize = Size.Empty; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Location = new Point(-20000, -20000); Size = size;
            Show(); PerformLayout(); Application.DoEvents();
            using (Bitmap bitmap = new Bitmap(Width, Height)) { DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size)); bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
            Hide();
        }
    }
}
