using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FarmMacro
{
    /// <summary>Explicit teaching and one-pass, screen-checked playback.</summary>
    public sealed class TrainingPanel : UserControl
    {
        readonly Func<TargetWindow> getTarget;
        readonly Func<bool> otherBusy;
        readonly bool previewMode;
        readonly NativeInput native = new NativeInput();
        readonly NativeTrainingFrameSource frames;
        readonly MacroRecorder recorder;
        readonly TrainingEngine player;
        readonly List<Control> editing = new List<Control>();
        readonly TextBox taskName = new TextBox();
        readonly TextBox stageName = new TextBox();
        readonly ListBox stages = new ListBox();
        readonly NumericUpDown timeout = new NumericUpDown();
        readonly NumericUpDown threshold = new NumericUpDown();
        readonly PictureBox beforeImage = new PictureBox();
        readonly PictureBox afterImage = new PictureBox();
        readonly Label beforeInfo = new Label();
        readonly Label afterInfo = new Label();
        readonly Label actionsInfo = new Label();
        readonly Label actionsCount = new Label();
        readonly Label statusLabel = new Label();
        readonly Button record;
        readonly Button captureStart;
        readonly Button captureResult;
        readonly Button practice;
        readonly ToolTip tips = new ToolTip();
        TrainingModule module = FreshModule();
        int selectedStage;
        bool refreshing;
        bool playbackAllowed = true;
        bool capturePending;
        bool selectingCheckpoint;
        bool captureBefore;
        bool checkOnly;
        bool wasRecording;
        int captureStartedAt;
        int nextCaptureAfter;
        int captureGeneration;
        int recordingStage;
        TargetWindow captureTarget;
        TargetWindow recordingTarget;
        string recordKey = "F8";
        string status = "Teach a start screen, record a short action, then teach its result.";
        bool disposed;
        bool hasRun;

        public event EventHandler OpenLibraryRequested;
        public event EventHandler OpenPracticePadRequested;
        public bool IsBusy { get { return capturePending || selectingCheckpoint || recorder.IsRecording || player.IsArmed; } }
        public bool IsRecording { get { return recorder.IsRecording; } }
        public bool IsSending { get { return player.IsSending; } }
        public string Status { get { return status; } }
        public long TotalActions { get { return recorder.IsRecording ? recorder.StepCount : hasRun ? player.TotalActions : 0; } }
        public TimeSpan ActiveDuration { get { return recorder.IsRecording ? recorder.ActiveDuration : hasRun ? player.ActiveDuration : TimeSpan.Zero; } }
        public int VerifiedSteps { get { return hasRun ? player.CompletedStages : 0; } }

        public TrainingPanel(Func<TargetWindow> getTarget, Func<bool> otherBusy, bool previewMode)
        {
            if (getTarget == null || otherBusy == null) throw new ArgumentNullException();
            this.getTarget = getTarget; this.otherBusy = otherBusy; this.previewMode = previewMode;
            frames = new NativeTrainingFrameSource(native);
            recorder = new MacroRecorder(native);
            player = new TrainingEngine(native, frames);
            Dock = DockStyle.Fill; BackColor = UiTheme.Background; ForeColor = UiTheme.Text; Font = UiTheme.BodyFont;
            AutoScroll = true; AutoScrollMinSize = new Size(760, 300);

            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, MinimumSize = new Size(760, 300) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            Controls.Add(layout);

            TableLayoutPanel top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Margin = Padding.Empty };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
            top.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            top.Controls.Add(Label("TASK", UiTheme.Muted, ContentAlignment.MiddleLeft), 0, 0);
            StyleText(taskName); taskName.MaxLength = 60; taskName.Dock = DockStyle.Fill; taskName.Margin = new Padding(0, 6, 10, 6); taskName.AccessibleName = "Taught task name";
            top.Controls.Add(taskName, 1, 0); editing.Add(taskName);
            Button fresh = Button("New task", delegate { NewTask(); }); Button library = Button("Saved tasks", delegate { if (!IsBusy && OpenLibraryRequested != null) OpenLibraryRequested(this, EventArgs.Empty); });
            Button check = Button("Check screen", delegate { CheckScreen(); });
            top.Controls.Add(fresh, 2, 0); top.Controls.Add(library, 3, 0); top.Controls.Add(check, 4, 0);
            editing.Add(fresh); editing.Add(library); editing.Add(check);
            tips.SetToolTip(library, "Save and load taught tasks from the Profiles page. Loading stays stopped.");
            layout.Controls.Add(top, 0, 0);

            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            CardPanel listCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(0, 0, 12, 0), CornerRadius = 12 };
            TableLayoutPanel listLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            listLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 23)); listLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); listLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            listLayout.Controls.Add(Label("TAUGHT STEPS", UiTheme.Muted, ContentAlignment.MiddleLeft), 0, 0);
            stages.Dock = DockStyle.Fill; stages.Margin = Padding.Empty; stages.BorderStyle = BorderStyle.None; stages.BackColor = UiTheme.Surface; stages.ForeColor = UiTheme.Text;
            stages.IntegralHeight = false; stages.DrawMode = DrawMode.OwnerDrawFixed; stages.ItemHeight = 42; stages.AccessibleName = "Taught steps in playback order";
            stages.DrawItem += DrawStage; stages.SelectedIndexChanged += delegate { SelectStage(); }; listLayout.Controls.Add(stages, 0, 1); editing.Add(stages);
            TableLayoutPanel listActions = PairRow();
            AddButton(listActions, "+ Step", delegate { AddStage(); }, 0); AddButton(listActions, "Remove", delegate { RemoveStage(); }, 1); listLayout.Controls.Add(listActions, 0, 2);
            TableLayoutPanel orderActions = PairRow(); AddButton(orderActions, "Earlier", delegate { MoveStage(-1); }, 0); AddButton(orderActions, "Later", delegate { MoveStage(1); }, 1); listLayout.Controls.Add(orderActions, 0, 3);
            listCard.Controls.Add(listLayout); body.Controls.Add(listCard, 0, 0);

            CardPanel editorCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10), Margin = Padding.Empty, CornerRadius = 12 };
            TableLayoutPanel editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 43)); editor.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            TableLayoutPanel settings = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98)); settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 98)); settings.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            StyleText(stageName); stageName.MaxLength = 60; stageName.AccessibleName = "Selected taught step name";
            settings.Controls.Add(Field("Step name", stageName), 0, 0); editing.Add(stageName);
            timeout.Minimum = 5; timeout.Maximum = 600; timeout.Value = 30; UiTheme.StyleNumber(timeout); timeout.AccessibleName = "Checkpoint wait limit in seconds";
            threshold.Minimum = 85; threshold.Maximum = 99; threshold.Value = 92; UiTheme.StyleNumber(threshold); threshold.AccessibleName = "Screen match threshold percent";
            settings.Controls.Add(Field("Wait · seconds", timeout), 1, 0); settings.Controls.Add(Field("Match · %", threshold), 2, 0); editing.Add(timeout); editing.Add(threshold);
            timeout.ValueChanged += delegate { CommitEditor(); }; threshold.ValueChanged += delegate {
                if (refreshing || IsBusy) return;
                if (Selected.Before != null) Selected.Before.ThresholdPercent = (int)threshold.Value;
                if (Selected.After != null) Selected.After.ThresholdPercent = (int)threshold.Value;
            }; stageName.TextChanged += delegate { CommitEditor(); stages.Invalidate(); };
            tips.SetToolTip(threshold, "Higher values require a closer visual match. Select a tight, distinctive icon or text region when teaching.");
            editor.Controls.Add(settings, 0, 0);

            TableLayoutPanel cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F)); cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F)); cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.334F)); cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            captureStart = Button("Capture start", delegate { BeginCapture(true); });
            captureResult = Button("Capture result", delegate { BeginCapture(false); });
            record = Button("Record  F8", delegate { ToggleRecording(); }); UiTheme.StyleButton(record, true);
            cards.Controls.Add(CheckpointCard("01  START", beforeImage, beforeInfo, captureStart), 0, 0);
            cards.Controls.Add(ActionCard(), 1, 0);
            cards.Controls.Add(CheckpointCard("03  RESULT", afterImage, afterInfo, captureResult), 2, 0);
            editing.Add(captureStart); editing.Add(captureResult);
            editor.Controls.Add(cards, 0, 1);
            TableLayoutPanel footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118)); footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            LinkLabel pad = new LinkLabel { Text = "Practice pad · fixed game size", LinkArea = new LinkArea(0, 12), Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = UiTheme.Muted, LinkColor = UiTheme.Accent, ActiveLinkColor = UiTheme.Text, VisitedLinkColor = UiTheme.Accent, Font = new Font("Segoe UI", 8F), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false };
            pad.LinkClicked += delegate { if (!IsBusy && OpenPracticePadRequested != null) OpenPracticePadRequested(this, EventArgs.Empty); }; editing.Add(pad); footer.Controls.Add(pad, 0, 0);
            LinkLabel activity = new LinkLabel { Text = "Activity", Dock = DockStyle.Fill, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleCenter, LinkColor = UiTheme.Accent, ActiveLinkColor = UiTheme.Text, VisitedLinkColor = UiTheme.Accent };
            activity.LinkClicked += delegate { ShowActivity(); }; editing.Add(activity); footer.Controls.Add(activity, 1, 0);
            practice = Button("Practice step", delegate { PracticeSelected(); }); practice.Margin = new Padding(0); footer.Controls.Add(practice, 2, 0);
            editor.Controls.Add(footer, 0, 2);
            editorCard.Controls.Add(editor); body.Controls.Add(editorCard, 1, 0); layout.Controls.Add(body, 0, 1);

            statusLabel.Dock = DockStyle.Fill; statusLabel.Margin = new Padding(5, 4, 0, 0); statusLabel.ForeColor = UiTheme.Muted; statusLabel.AutoEllipsis = true; statusLabel.UseMnemonic = false;
            statusLabel.Font = new Font("Segoe UI", 8.5F); layout.Controls.Add(statusLabel, 0, 2);
            taskName.Text = module.Name; RefreshStages(0); SetStatus(status, false); UpdateBusyControls();
            Disposed += delegate { disposed = true; Stop(); SetPicture(beforeImage, null); SetPicture(afterImage, null); tips.Dispose(); };
        }

        static TrainingModule FreshModule()
        {
            return new TrainingModule { Name = "My taught task", Stages = new List<TrainingStage> { new TrainingStage { Name = "Step 1" } } };
        }
        static Label Label(string text, Color color, ContentAlignment alignment)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = color, TextAlign = alignment, UseMnemonic = false, AutoEllipsis = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
        }
        static void StyleText(TextBox box) { box.BackColor = UiTheme.SurfaceRaised; box.ForeColor = UiTheme.Text; box.BorderStyle = BorderStyle.FixedSingle; }
        static Button Button(string text, EventHandler action)
        {
            Button button = new ModernButton { Text = text, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 6, 3) }; UiTheme.StyleButton(button, false); button.Click += action; return button;
        }
        static Control Field(string title, Control control)
        {
            TableLayoutPanel field = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 8, 0) };
            field.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); field.RowStyles.Add(new RowStyle(SizeType.Absolute, 17)); field.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            field.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, Margin = Padding.Empty, ForeColor = UiTheme.Muted, Font = new Font("Segoe UI", 8F), UseMnemonic = false }, 0, 0);
            control.Dock = DockStyle.Fill; control.Margin = new Padding(0, 0, 0, 2); field.Controls.Add(control, 0, 1); return field;
        }
        static TableLayoutPanel PairRow()
        {
            TableLayoutPanel row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); row.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); return row;
        }
        void AddButton(TableLayoutPanel row, string title, EventHandler action, int column)
        {
            Button button = Button(title, action); button.Margin = new Padding(0, 2, column == 0 ? 5 : 0, 2); row.Controls.Add(button, column, 0); editing.Add(button);
        }
        Control CheckpointCard(string title, PictureBox image, Label info, Button action)
        {
            TableLayoutPanel card = TeachingCard(title);
            image.Dock = DockStyle.Fill; image.Margin = new Padding(0, 2, 0, 2); image.SizeMode = PictureBoxSizeMode.Zoom; image.BackColor = UiTheme.Background;
            card.Controls.Add(image, 0, 1); StyleInfo(info); card.Controls.Add(info, 0, 2); action.Margin = new Padding(0, 2, 0, 0); card.Controls.Add(action, 0, 3); return card;
        }
        Control ActionCard()
        {
            TableLayoutPanel card = TeachingCard("02  ACTIONS");
            actionsCount.Dock = DockStyle.Fill; actionsCount.Margin = Padding.Empty; actionsCount.Font = new Font("Segoe UI", 15F, FontStyle.Bold); actionsCount.ForeColor = UiTheme.Accent; actionsCount.TextAlign = ContentAlignment.MiddleCenter;
            card.Controls.Add(actionsCount, 0, 1); StyleInfo(actionsInfo); card.Controls.Add(actionsInfo, 0, 2); record.Margin = new Padding(0, 2, 0, 0); card.Controls.Add(record, 0, 3); return card;
        }
        static TableLayoutPanel TeachingCard(string title)
        {
            TableLayoutPanel card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0, 4, 6, 4), Padding = new Padding(6), BackColor = UiTheme.SurfaceRaised };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); card.RowStyles.Add(new RowStyle(SizeType.Absolute, 18)); card.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); card.RowStyles.Add(new RowStyle(SizeType.Absolute, 31)); card.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            card.Controls.Add(Label(title, UiTheme.MutedStrong, ContentAlignment.MiddleLeft), 0, 0); return card;
        }
        static void StyleInfo(Label label)
        {
            label.Dock = DockStyle.Fill; label.Margin = Padding.Empty; label.Font = new Font("Segoe UI", 8F); label.ForeColor = UiTheme.Muted; label.TextAlign = ContentAlignment.MiddleCenter; label.AutoEllipsis = true; label.UseMnemonic = false;
        }
        void SetStatus(string message, bool error)
        {
            bool changed = status != message; status = message; if (disposed) return;
            statusLabel.Text = message; statusLabel.ForeColor = error ? UiTheme.Error : UiTheme.Muted;
            if (changed) tips.SetToolTip(statusLabel, message);
        }
        TrainingStage Selected { get { return module.Stages[selectedStage]; } }
        void CommitEditor()
        {
            if (refreshing || IsBusy || selectedStage < 0 || selectedStage >= module.Stages.Count) return;
            Selected.Name = String.IsNullOrWhiteSpace(stageName.Text) ? "Step " + (selectedStage + 1) : stageName.Text.Trim();
            Selected.TimeoutSeconds = (int)timeout.Value;
        }
        void SelectStage()
        {
            if (refreshing || IsBusy || stages.SelectedIndex < 0) return;
            CommitEditor(); selectedStage = stages.SelectedIndex; PopulateEditor();
        }
        void RefreshStages(int index)
        {
            refreshing = true;
            try { stages.Items.Clear(); foreach (TrainingStage stage in module.Stages) stages.Items.Add(stage.Name); selectedStage = Math.Max(0, Math.Min(index, module.Stages.Count - 1)); stages.SelectedIndex = selectedStage; }
            finally { refreshing = false; }
            PopulateEditor();
        }
        void PopulateEditor()
        {
            refreshing = true;
            try {
                TrainingStage stage = Selected; stageName.Text = stage.Name; timeout.Value = Math.Max(5, Math.Min(600, stage.TimeoutSeconds));
                threshold.Value = stage.Before != null ? stage.Before.ThresholdPercent : stage.After != null ? stage.After.ThresholdPercent : 92;
                SetPicture(beforeImage, stage.Before == null ? null : TrainingImages.OpenTemplate(stage.Before));
                SetPicture(afterImage, stage.After == null ? null : TrainingImages.OpenTemplate(stage.After));
                beforeInfo.Text = CheckpointInfo(stage.Before); afterInfo.Text = CheckpointInfo(stage.After);
                actionsCount.Text = stage.Actions.Count.ToString("N0"); actionsInfo.Text = stage.Actions.Count == 0 ? "Record one short action" : "recorded input events";
            } finally { refreshing = false; }
            stages.Invalidate();
        }
        static string CheckpointInfo(TrainingCheckpoint checkpoint)
        {
            return checkpoint == null ? "Choose a distinctive region" : checkpoint.ClientWidth + " × " + checkpoint.ClientHeight + " game\r\n" + checkpoint.Width + " × " + checkpoint.Height + " region";
        }
        static void SetPicture(PictureBox picture, Image image) { Image previous = picture.Image; picture.Image = image; if (previous != null) previous.Dispose(); }
        void DrawStage(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= module.Stages.Count) return;
            TrainingStage stage = module.Stages[e.Index]; bool selected = (e.State & DrawItemState.Selected) != 0;
            using (Brush brush = new SolidBrush(selected ? UiTheme.SurfaceRaised : UiTheme.Surface)) e.Graphics.FillRectangle(brush, e.Bounds);
            if (selected) using (Brush brush = new SolidBrush(UiTheme.Accent)) e.Graphics.FillRectangle(brush, e.Bounds.X, e.Bounds.Y + 3, 3, e.Bounds.Height - 6);
            float scale = Math.Max(1F, stages.Font.Size / UiTheme.BodyFont.Size); int inset = (int)(9 * scale);
            Rectangle title = new Rectangle(e.Bounds.X + inset, e.Bounds.Y + 3, e.Bounds.Width - inset - 3, e.Bounds.Height / 2);
            TextRenderer.DrawText(e.Graphics, (e.Index + 1) + "  " + stage.Name, stages.Font, title, UiTheme.Text, TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            int ready = (stage.Before != null ? 1 : 0) + (stage.Actions.Count > 0 ? 1 : 0) + (stage.After != null ? 1 : 0);
            Rectangle detail = new Rectangle(title.Left, e.Bounds.Y + e.Bounds.Height / 2, title.Width, e.Bounds.Height / 2);
            TextRenderer.DrawText(e.Graphics, ready + "/3 taught", stages.Font, detail, ready == 3 ? UiTheme.Accent : UiTheme.Muted, TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        bool HasWork() { foreach (TrainingStage stage in module.Stages) if (stage.Before != null || stage.After != null || stage.Actions.Count > 0) return true; return module.Stages.Count > 1; }
        bool Confirm(string message) { return !previewMode && MessageBox.Show(FindForm(), message, BrandAssets.AppName + " - Teach & run", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }
        void NewTask()
        {
            if (IsBusy || otherBusy()) return; if (HasWork() && !Confirm("Replace the current teaching draft? Save it in Profiles first if you want to keep it.")) return;
            player.ResetHistory(); module = FreshModule(); hasRun = false; taskName.Text = module.Name; RefreshStages(0); SetStatus("New draft. Teach the start, actions and result for each step.", false);
        }
        void AddStage()
        {
            if (IsBusy) return; CommitEditor(); if (module.Stages.Count >= 20) { SetStatus("Use at most 20 steps per taught task.", true); return; }
            module.Stages.Add(new TrainingStage { Name = "Step " + (module.Stages.Count + 1) }); hasRun = false; RefreshStages(module.Stages.Count - 1);
        }
        void RemoveStage()
        {
            if (IsBusy) return; TrainingStage stage = Selected;
            if ((stage.Before != null || stage.After != null || stage.Actions.Count > 0) && !Confirm("Remove this step and its taught regions and actions?")) return;
            int previous = selectedStage; module.Stages.RemoveAt(selectedStage); hasRun = false; if (module.Stages.Count == 0) module.Stages.Add(new TrainingStage { Name = "Step 1" }); RefreshStages(previous);
        }
        void MoveStage(int direction)
        {
            if (IsBusy) return; CommitEditor(); int next = selectedStage + direction; if (next < 0 || next >= module.Stages.Count) return;
            TrainingStage stage = Selected; module.Stages.RemoveAt(selectedStage); module.Stages.Insert(next, stage); hasRun = false; RefreshStages(next);
        }
        TargetWindow RequireTarget()
        {
            if (otherBusy()) throw new InvalidOperationException("Stop the other macro before teaching or practicing.");
            if (!playbackAllowed) throw new InvalidOperationException("A working emergency-stop shortcut is required before teaching or playback.");
            TargetWindow target = getTarget(); if (target == null || target.Handle == IntPtr.Zero) throw new ArgumentException("Choose the game window above first.");
            if (!String.IsNullOrWhiteSpace(module.ProcessName) && !String.Equals(module.ProcessName, target.ProcessName, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("This task was taught for " + module.ProcessName + ". Select that app, or create a new task.");
            return new TargetWindow { Handle = target.Handle, ProcessName = target.ProcessName, Title = target.Title };
        }
        bool InertPreview() { if (!previewMode) return false; SetStatus("Interface preview only. No game capture or input is enabled.", false); return true; }
        void BeginCapture(bool before)
        {
            if (IsBusy || InertPreview()) return;
            try {
                CommitEditor(); TargetWindow target = RequireTarget(); native.BindTarget(target.Handle);
                captureTarget = target; captureBefore = before; checkOnly = false; captureStartedAt = Environment.TickCount; nextCaptureAfter = 5000; capturePending = true; captureGeneration++;
                SetStatus("Capture in 5 seconds — focus the selected game. F10 cancels.", false); UpdateBusyControls();
            } catch (Exception ex) { Report(ex); }
        }
        public void CheckScreen()
        {
            if (IsBusy || InertPreview()) return;
            try {
                CommitEditor(); if (Selected.Before == null && Selected.After == null) throw new ArgumentException("Teach a start or result region before checking the screen.");
                captureTarget = RequireTarget(); native.BindTarget(captureTarget.Handle); checkOnly = true;
                captureStartedAt = Environment.TickCount; nextCaptureAfter = 5000; capturePending = true; captureGeneration++;
                SetStatus("Screen check in 5 seconds — focus the selected game. No actions will be sent.", false); UpdateBusyControls();
            } catch (Exception ex) { Report(ex); }
        }
        void TickCapture()
        {
            int elapsed = unchecked(Environment.TickCount - captureStartedAt);
            if (elapsed < 5000) { SetStatus("Capture in " + Math.Max(1, (5000 - elapsed + 999) / 1000) + "s — focus the selected game. F10 cancels.", false); return; }
            if (elapsed > 20000) { capturePending = false; SetStatus("Capture cancelled: the selected game was not ready. Focus it and try again.", true); UpdateBusyControls(); return; }
            if (elapsed < nextCaptureAfter) return; nextCaptureAfter = elapsed + 500;
            Bitmap frame; string reason;
            if (!frames.TryCapture(captureTarget.Handle, out frame, out reason)) { if (frame != null) frame.Dispose(); SetStatus(reason + " — focus the game; F10 cancels.", false); return; }
            if (checkOnly) {
                capturePending = false;
                try { using (frame) { SetStatus(MatchDescription(frame, Selected.Before, "Start") + "  ·  " + MatchDescription(frame, Selected.After, "Result") + "  ·  No actions sent.", false); } }
                catch (Exception ex) { Report(ex); }
                finally { UpdateBusyControls(); }
                return;
            }
            int generation = captureGeneration; capturePending = false; selectingCheckpoint = true;
            try {
                using (frame) {
                    TrainingCheckpoint checkpoint = CheckpointPickerForm.Choose(FindForm(), frame, (int)threshold.Value);
                    if (generation != captureGeneration || disposed) return;
                    if (checkpoint != null) {
                        if (captureBefore) Selected.Before = checkpoint; else Selected.After = checkpoint;
                        module.ProcessName = captureTarget.ProcessName; hasRun = false; PopulateEditor(); SetStatus((captureBefore ? "Start" : "Result") + " region taught. Keep the game at this same size.", false);
                    } else SetStatus("Capture cancelled. The previous region is kept.", false);
                }
            } catch (Exception ex) { Report(ex); }
            finally { selectingCheckpoint = false; UpdateBusyControls(); }
        }
        static string MatchDescription(Bitmap frame, TrainingCheckpoint checkpoint, string title)
        {
            if (checkpoint == null) return title + ": not taught";
            TrainingMatchResult match = TrainingImages.Match(frame, checkpoint);
            return title + ": " + match.SimilarityPercent.ToString("0.0") + "% " + (match.IsMatch ? "match" : "no match") + (String.IsNullOrWhiteSpace(match.Detail) ? "" : " (" + match.Detail + ")");
        }
        public void ToggleRecording()
        {
            if (recorder.IsRecording) { FinishRecording(); return; }
            if (wasRecording) { DiscardRecording(recorder.Status); return; }
            if (IsBusy || InertPreview()) return;
            try {
                CommitEditor(); TargetWindow target = RequireTarget();
                if (Selected.Before == null) throw new ArgumentException("Capture this step's start region before recording its actions.");
                if (Selected.Actions.Count > 0 && !Confirm("Replace this step's recorded actions? Its screen checkpoints will be kept.")) return;
                recorder.Start(target.Handle); recordingStage = selectedStage; recordingTarget = target; wasRecording = true; module.ProcessName = target.ProcessName; hasRun = false;
                SetStatus("Recording actions — focus the game, perform one short step, then press " + recordKey + ".", false); UpdateBusyControls();
            } catch (Exception ex) { Report(ex); }
        }
        void FinishRecording()
        {
            recorder.Stop(); wasRecording = false; List<MacroStep> actions = recorder.Steps;
            if (actions.Count > 0) {
                try { TrainingModule checkedDraft = module.Clone(); checkedDraft.Stages[recordingStage].Actions = actions; checkedDraft.ValidateDraft(); module.Stages[recordingStage].Actions = actions; SetStatus("Recorded " + actions.Count + " input events. Teach the result screen, then practice this step.", false); }
                catch (Exception ex) { SetStatus("Recording discarded: " + ex.Message + " Previous actions were kept.", true); }
            }
            else SetStatus("No actions recorded. Any previous actions were kept.", false);
            if (!disposed) { PopulateEditor(); UpdateBusyControls(); }
        }
        void DiscardRecording(string reason)
        {
            recorder.Stop(); wasRecording = false;
            if (!disposed) PopulateEditor();
            SetStatus("Recording was not saved: " + reason + ". Previous actions were kept.", true);
            if (!disposed) UpdateBusyControls();
        }
        public void ToggleRun()
        {
            if (player.IsArmed) { Stop(); return; } StartRun(false);
        }
        public void PracticeSelected() { if (!IsBusy) StartRun(true); }
        void StartRun(bool singleStage)
        {
            if (IsBusy || InertPreview()) return;
            try {
                TrainingModule draft = CaptureModule(); TargetWindow target = RequireTarget();
                player.Start(target.Handle, draft, singleStage ? selectedStage : 0, singleStage, 5000);
                hasRun = true;
                SetStatus(player.Status, false); UpdateBusyControls();
            } catch (Exception ex) { Report(ex); }
        }
        public void Stop()
        {
            captureGeneration++; capturePending = false; CheckpointPickerForm.CancelActive(); selectingCheckpoint = false;
            if (recorder.IsRecording) FinishRecording(); player.Stop();
            SetStatus(player.Phase == TrainingPhase.NeedsAttention ? player.Status : "Stopped — no taught actions are running.", player.Phase == TrainingPhase.NeedsAttention); if (!disposed) UpdateBusyControls();
        }
        public void Tick()
        {
            if (disposed || selectingCheckpoint) return;
            if (wasRecording && !recorder.IsRecording) { DiscardRecording(recorder.Status); return; }
            if (IsBusy && NativeInput.IsEmergencyStopPressed()) { Stop(); return; }
            if (capturePending) { TickCapture(); return; }
            if (recorder.IsRecording) {
                if (native.IsTargetForeground(recordingTarget.Handle)) {
                    Size size; string reason; TrainingCheckpoint before = module.Stages[recordingStage].Before;
                    if (!frames.TryGetClientSize(recordingTarget.Handle, out size, out reason) || size.Width != before.ClientWidth || size.Height != before.ClientHeight) {
                        DiscardRecording((reason ?? "the game size changed") + ". Capture the start again before recording"); return;
                    }
                }
                recorder.Tick(); if (!recorder.IsRecording && wasRecording) { DiscardRecording(recorder.Status); return; }
                if (recorder.StepCount >= 1900 || recorder.ActiveDuration.TotalMilliseconds >= 595000) {
                    FinishRecording(); SetStatus("Recording reached the teaching limit and was finished. Keep each step within 10 minutes and 2000 events.", false); return;
                }
                SetStatus(recorder.Status + " — finish with " + recordKey, false); actionsCount.Text = recorder.StepCount.ToString("N0");
            } else if (player.IsArmed) { player.Tick(); SetStatus(player.Status, player.Phase == TrainingPhase.NeedsAttention); }
            UpdateBusyControls();
        }
        void UpdateBusyControls()
        {
            bool busy = IsBusy;
            foreach (Control control in editing) control.Enabled = !busy;
            record.Enabled = recorder.IsRecording || !busy && playbackAllowed;
            record.Text = recorder.IsRecording ? "Finish  " + (recordKey.Length > 4 ? "" : recordKey) : "Record  " + (recordKey.Length > 4 ? "" : recordKey);
            record.AccessibleName = recorder.IsRecording ? "Finish recording " + recordKey : "Record actions " + recordKey;
            captureStart.Enabled = captureResult.Enabled = !busy && playbackAllowed;
            practice.Enabled = !busy && playbackAllowed;
        }
        void Report(Exception error) { SetStatus(UiTheme.InputFailureSummary(error), true); UiTheme.ShowPermissionDetails(FindForm(), error); UpdateBusyControls(); }
        public void SetPlaybackAllowed(bool allowed) { playbackAllowed = allowed; UpdateBusyControls(); }
        public void SetRecordHotkeyLabel(string label) { recordKey = label; tips.SetToolTip(record, "Record this step's actions. Finish with " + label + "; F10 stops."); UpdateBusyControls(); }
        public void SetKeyboardMode(KeyboardInputMode mode) { native.KeyboardMode = mode; }
        public TrainingModule CaptureModule()
        {
            if (IsBusy) throw new InvalidOperationException("Stop teaching or playback before saving a task.");
            CommitEditor(); module.Name = taskName.Text.Trim(); module.ValidateDraft(); return module.Clone();
        }
        public void ApplyModule(TrainingModule value)
        {
            if (IsBusy || otherBusy()) throw new InvalidOperationException("Stop all macros before loading a taught task.");
            if (value == null) throw new ArgumentNullException("value"); value.ValidateDraft(); TrainingModule loaded = value.Clone();
            player.ResetHistory(); module = loaded; hasRun = false;
            if (module.Stages.Count == 0) module.Stages.Add(new TrainingStage { Name = "Step 1" });
            taskName.Text = module.Name; RefreshStages(0); SetStatus("Loaded stopped. Review the taught steps and game size before practicing.", false); UpdateBusyControls();
        }
        void ShowActivity()
        {
            if (IsBusy) return;
            using (Form form = new Form { Text = BrandAssets.AppName + " - Last taught run", Size = new Size(700, 440), MinimumSize = new Size(540, 340), StartPosition = FormStartPosition.CenterParent, BackColor = UiTheme.Background, ForeColor = UiTheme.Text, Font = UiTheme.BodyFont })
            {
                UiTheme.StyleWindow(form);
                TextBox log = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = UiTheme.Surface, ForeColor = UiTheme.Text, BorderStyle = BorderStyle.None, Text = player.Log.Count == 0 ? "Practice a taught step to see its screen checks and verified results here." : String.Join(Environment.NewLine, player.Log.ToArray()) };
                form.Padding = new Padding(16); form.Controls.Add(log); form.ShowDialog(FindForm());
            }
        }
        public void AssertLayout()
        {
            foreach (Control control in new Control[] { captureStart, captureResult, record, practice, taskName, stageName, timeout, threshold, stages })
                if (control.Width < 18 || control.Height < 18 || !control.Parent.ClientRectangle.Contains(control.Bounds)) throw new InvalidOperationException("A teaching control is clipped: " + control.AccessibleName + " " + control.Text);
        }
    }
}
