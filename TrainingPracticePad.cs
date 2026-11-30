using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FarmMacro
{
    // A repeatable local fixture for learning screen checkpoints without using
    // a real daily reward. Its lesson is generated from these same controls.
    public sealed class TrainingPracticePad : Form
    {
        readonly Panel content = new Panel();
        readonly CardPanel card = new CardPanel();
        readonly Label state = new Label();
        readonly Label result = new Label();
        readonly Button claim = new ModernButton();
        readonly bool previewMode;
        readonly Icon appIcon;
        bool claimed;
        public int Claims { get; private set; }
        public bool RewardClaimed { get { return claimed; } }
        public Rectangle ClaimBounds { get { return content.RectangleToClient(claim.Parent.RectangleToScreen(claim.Bounds)); } }

        public TrainingPracticePad() : this(false) { }
        internal TrainingPracticePad(bool preview)
        {
            previewMode = preview;
            Text = BrandAssets.AppName + " Practice Pad (" + System.Diagnostics.Process.GetCurrentProcess().Id + ")";
            appIcon = BrandAssets.LoadIcon(); Icon = appIcon;
            ClientSize = new Size(680, 420); FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.Background; ForeColor = UiTheme.Text; Font = UiTheme.BodyFont;
            UiTheme.StyleWindow(this);
            content.Dock = DockStyle.Fill; content.BackColor = UiTheme.Background; Controls.Add(content);
            Label heading = new Label { Text = "A place to practice", Font = new Font("Segoe UI", 22F, FontStyle.Bold), Bounds = new Rectangle(28, 24, 624, 43), UseMnemonic = false };
            content.Controls.Add(heading);
            content.Controls.Add(new Label { Text = "Select this Practice Pad as the target in Flow Macro.\r\nRun the practice lesson, then return here during its countdown.", ForeColor = UiTheme.Muted, Bounds = new Rectangle(30, 73, 620, 48), UseMnemonic = false });
            card.Bounds = new Rectangle(28, 132, 624, 174); card.Padding = new Padding(18); card.BackColor = UiTheme.Surface; content.Controls.Add(card);
            state.Font = new Font("Segoe UI", 18F, FontStyle.Bold); state.Bounds = new Rectangle(20, 18, 580, 36); state.UseMnemonic = false; card.Controls.Add(state);
            result.Bounds = new Rectangle(22, 63, 578, 30); result.ForeColor = UiTheme.Muted; result.UseMnemonic = false; card.Controls.Add(result);
            claim.Text = "Claim practice reward"; claim.Bounds = new Rectangle(22, 108, 226, 42); UiTheme.StyleButton(claim, true); card.Controls.Add(claim);
            claim.Click += delegate { if (!claimed) { claimed = true; Claims++; RefreshState(); } };
            Button reset = new ModernButton { Text = "Reset practice", Bounds = new Rectangle(28, 326, 156, 40) }; UiTheme.StyleButton(reset, false);
            reset.Click += delegate { ResetPractice(); }; content.Controls.Add(reset);
            content.Controls.Add(new Label { Text = "Repeat this exercise any time. It has no real rewards.\r\nF10 stops playback from Flow Macro.", ForeColor = UiTheme.Muted, Bounds = new Rectangle(204, 326, 448, 48), UseMnemonic = false });
            RefreshState();
            Disposed += delegate { appIcon.Dispose(); };
        }
        void RefreshState()
        {
            state.Text = claimed ? "REWARD CLAIMED" : "READY TO CLAIM";
            state.ForeColor = claimed ? UiTheme.Accent : UiTheme.Text;
            result.Text = claimed ? "The result is confirmed. This practice step is complete." : "One practice reward is waiting for you.";
            claim.Enabled = !claimed;
        }
        public void ResetPractice() { claimed = false; RefreshState(); }
        internal bool ClickForTest(int x, int y)
        {
            if (!ClaimBounds.Contains(x, y) || claimed) return false;
            claim.PerformClick(); return claimed;
        }
        internal Bitmap DrawFrame()
        {
            CreateControl(); content.CreateControl(); content.PerformLayout();
            Bitmap frame = new Bitmap(content.Width, content.Height);
            content.DrawToBitmap(frame, new Rectangle(Point.Empty, content.Size));
            return frame;
        }
        public static TrainingModule CreateLesson()
        {
            using (TrainingPracticePad pad = new TrainingPracticePad(true))
            {
                pad.ShowInTaskbar = false; pad.StartPosition = FormStartPosition.Manual; pad.Location = new Point(-20000, -20000);
                pad.Show(); pad.PerformLayout(); Application.DoEvents();
                Rectangle region = new Rectangle(48, 150, 480, 48);
                TrainingCheckpoint before, after;
                using (Bitmap frame = pad.DrawFrame()) before = TrainingImages.CreateCheckpoint(frame, region, 92);
                Rectangle button = pad.ClaimBounds;
                pad.claimed = true; pad.RefreshState();
                using (Bitmap frame = pad.DrawFrame()) after = TrainingImages.CreateCheckpoint(frame, region, 92);
                pad.Hide();
                TrainingModule lesson = new TrainingModule { Name = "Practice - claim a reward", ProcessName = System.Diagnostics.Process.GetCurrentProcess().ProcessName };
                lesson.Stages.Add(new TrainingStage { Name = "Claim the practice reward", Before = before, After = after, TimeoutSeconds = 30, Actions = new List<MacroStep> {
                    new MacroStep { Input = "Left click", IsDown = true, DelayMs = 0, X = button.Left + button.Width / 2, Y = button.Top + button.Height / 2 },
                    new MacroStep { Input = "Left click", IsDown = false, DelayMs = 80 }
                }});
                lesson.ValidateRunnable(); return lesson;
            }
        }
        public static void RenderPreview(string path)
        {
            using (TrainingPracticePad pad = new TrainingPracticePad(true))
            {
                pad.ShowInTaskbar = false; pad.StartPosition = FormStartPosition.Manual; pad.Location = new Point(-20000, -20000); pad.Show(); Application.DoEvents();
                using (Bitmap frame = pad.DrawFrame()) frame.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                pad.Hide();
            }
        }
        protected override bool ShowWithoutActivation { get { return previewMode || base.ShowWithoutActivation; } }
    }
}
