using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FarmMacro
{
    public sealed class CheckpointPickerForm : Form
    {
        static CheckpointPickerForm active;
        readonly Bitmap frame;
        readonly CheckpointCanvas canvas;
        readonly Label detail = new Label();
        readonly Button use = new ModernButton();
        readonly int threshold;
        readonly bool previewMode;
        readonly Icon appIcon;
        TrainingCheckpoint result;

        CheckpointPickerForm(Bitmap source, int thresholdPercent, bool preview)
        {
            if (source == null) throw new ArgumentNullException("source");
            frame = new Bitmap(source);
            threshold = thresholdPercent; previewMode = preview;
            Text = BrandAssets.AppName + " - Choose a screen checkpoint";
            appIcon = BrandAssets.LoadIcon(); Icon = appIcon;
            Size = new Size(1040, 720); MinimumSize = new Size(640, 480);
            BackColor = UiTheme.Background; ForeColor = UiTheme.Text; Font = UiTheme.BodyFont;
            StartPosition = FormStartPosition.CenterParent; KeyPreview = true;
            UiTheme.StyleWindow(this);
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16), ColumnCount = 1, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            Controls.Add(layout);
            TableLayoutPanel header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            header.Controls.Add(new Label { Text = "Choose a stable detail", Font = new Font("Segoe UI", 19F, FontStyle.Bold), Dock = DockStyle.Fill, Margin = Padding.Empty, UseMnemonic = false }, 0, 0);
            header.Controls.Add(new Label { Text = "Drag around a button label, title or icon. Avoid timers, moving effects and large empty areas. Only your selected crop is saved.", ForeColor = UiTheme.Muted, Dock = DockStyle.Fill, Margin = Padding.Empty, UseMnemonic = false }, 0, 1);
            layout.Controls.Add(header, 0, 0);
            canvas = new CheckpointCanvas(frame) { Dock = DockStyle.Fill, Margin = Padding.Empty };
            canvas.SelectionChanged += delegate { UpdateSelection(); };
            layout.Controls.Add(canvas, 0, 1);
            TableLayoutPanel footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty, Padding = new Padding(0, 12, 0, 0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detail.Dock = DockStyle.Fill; detail.ForeColor = UiTheme.Muted; detail.TextAlign = ContentAlignment.MiddleLeft; detail.Margin = Padding.Empty; detail.UseMnemonic = false;
            footer.Controls.Add(detail, 0, 0);
            Button cancel = new ModernButton { Text = "Cancel", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0), DialogResult = DialogResult.Cancel };
            UiTheme.StyleButton(cancel, false); footer.Controls.Add(cancel, 1, 0); CancelButton = cancel;
            use.Text = "Use checkpoint"; use.Dock = DockStyle.Fill; use.Margin = Padding.Empty;
            UiTheme.StyleButton(use, true); use.Click += delegate { AcceptSelection(); };
            footer.Controls.Add(use, 2, 0); layout.Controls.Add(footer, 0, 2);
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.F10) { e.SuppressKeyPress = true; DialogResult = DialogResult.Cancel; Close(); } };
            Shown += delegate {
                if (previewMode) return;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width - 16), Math.Min(MinimumSize.Height, area.Height - 16));
                Size = new Size(Math.Min(Width, area.Width - 16), Math.Min(Height, area.Height - 16));
            };
            Disposed += delegate { frame.Dispose(); appIcon.Dispose(); };
            UpdateSelection();
        }

        void UpdateSelection()
        {
            Rectangle selection = canvas.Selection;
            use.Enabled = selection.Width >= 8 && selection.Height >= 8;
            detail.Text = use.Enabled ? selection.Width + " × " + selection.Height + " px at " + selection.X + ", " + selection.Y : "Drag to choose an area at least 8 × 8 pixels.";
        }
        void AcceptSelection()
        {
            try
            {
                result = TrainingImages.CreateCheckpoint(frame, canvas.Selection, threshold);
                DialogResult = DialogResult.OK; Close();
            }
            catch (ArgumentException error) { detail.Text = error.Message; detail.ForeColor = UiTheme.Error; }
        }
        public static TrainingCheckpoint Choose(IWin32Window owner, Bitmap frame, int thresholdPercent)
        {
            if (active != null) throw new InvalidOperationException("Finish the current checkpoint selection first.");
            using (CheckpointPickerForm picker = new CheckpointPickerForm(frame, thresholdPercent, false))
            {
                active = picker;
                try { return picker.ShowDialog(owner) == DialogResult.OK ? picker.result : null; }
                finally { active = null; }
            }
        }
        public static void CancelActive()
        {
            if (active == null || active.IsDisposed) return;
            active.DialogResult = DialogResult.Cancel; active.Close();
        }
        protected override bool ShowWithoutActivation { get { return previewMode || base.ShowWithoutActivation; } }
        public static void RenderPreview(string path)
        {
            using (Bitmap fixture = new Bitmap(720, 420))
            {
                using (Graphics graphics = Graphics.FromImage(fixture))
                {
                    graphics.Clear(UiTheme.Surface);
                    using (SolidBrush brush = new SolidBrush(UiTheme.SurfaceRaised)) graphics.FillRectangle(brush, 36, 36, 648, 348);
                    TextRenderer.DrawText(graphics, "PRACTICE TASK", UiTheme.ButtonFont, new Point(62, 60), UiTheme.Muted);
                    using (Font title = new Font("Segoe UI", 22F, FontStyle.Bold)) TextRenderer.DrawText(graphics, "Your reward is ready", title, new Point(62, 112), UiTheme.Text);
                    using (SolidBrush brush = new SolidBrush(UiTheme.Accent)) graphics.FillRectangle(brush, 62, 216, 210, 58);
                    using (SolidBrush ink = new SolidBrush(UiTheme.Background))
                    using (StringFormat centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        graphics.DrawString("Claim practice reward", UiTheme.ButtonFont, ink, new RectangleF(62, 216, 210, 58), centered);
                }
                using (CheckpointPickerForm picker = new CheckpointPickerForm(fixture, 92, true))
                {
                    picker.ShowInTaskbar = false; picker.StartPosition = FormStartPosition.Manual; picker.Location = new Point(-20000, -20000); picker.Size = new Size(800, 600);
                    picker.canvas.Selection = new Rectangle(62, 216, 210, 58); picker.UpdateSelection();
                    picker.Show(); picker.PerformLayout(); Application.DoEvents();
                    using (Bitmap image = new Bitmap(picker.Width, picker.Height)) { picker.DrawToBitmap(image, new Rectangle(Point.Empty, picker.Size)); image.Save(path, System.Drawing.Imaging.ImageFormat.Png); }
                    picker.Hide();
                }
            }
        }

        sealed class CheckpointCanvas : Control
        {
            readonly Bitmap source;
            Point anchor;
            bool dragging;
            Rectangle selection;
            public event EventHandler SelectionChanged;
            public Rectangle Selection { get { return selection; } set { selection = Rectangle.Intersect(new Rectangle(Point.Empty, source.Size), value); Invalidate(); } }
            public CheckpointCanvas(Bitmap source)
            {
                this.source = source; DoubleBuffered = true; BackColor = UiTheme.Surface;
                Cursor = Cursors.Cross; AccessibleName = "Checkpoint image selection";
                AccessibleDescription = "Drag around a stable screen detail to match during playback.";
                SetStyle(ControlStyles.ResizeRedraw, true);
            }
            RectangleF ImageBounds()
            {
                float scale = Math.Min(Math.Max(1, Width - 20) / (float)source.Width, Math.Max(1, Height - 20) / (float)source.Height);
                float width = source.Width * scale, height = source.Height * scale;
                return new RectangleF((Width - width) / 2, (Height - height) / 2, width, height);
            }
            Point ToImage(Point position)
            {
                RectangleF image = ImageBounds();
                return new Point(Math.Max(0, Math.Min(source.Width - 1, (int)((position.X - image.Left) * source.Width / image.Width))), Math.Max(0, Math.Min(source.Height - 1, (int)((position.Y - image.Top) * source.Height / image.Height))));
            }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left || !ImageBounds().Contains(e.Location)) return;
                anchor = ToImage(e.Location); dragging = true; Capture = true; selection = new Rectangle(anchor, Size.Empty); Changed();
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e); if (!dragging) return;
                Point current = ToImage(e.Location);
                selection = Rectangle.FromLTRB(Math.Min(anchor.X, current.X), Math.Min(anchor.Y, current.Y), Math.Max(anchor.X, current.X) + 1, Math.Max(anchor.Y, current.Y) + 1); Changed();
            }
            protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) { dragging = false; Capture = false; } }
            void Changed() { Invalidate(); if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty); }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e); RectangleF image = ImageBounds();
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic; e.Graphics.DrawImage(source, image);
                if (selection.Width > 0 && selection.Height > 0)
                {
                    using (SolidBrush shade = new SolidBrush(Color.FromArgb(140, UiTheme.Background))) e.Graphics.FillRectangle(shade, image);
                    RectangleF chosen = new RectangleF(image.Left + selection.X * image.Width / source.Width, image.Top + selection.Y * image.Height / source.Height, selection.Width * image.Width / source.Width, selection.Height * image.Height / source.Height);
                    GraphicsState state = e.Graphics.Save(); e.Graphics.SetClip(chosen); e.Graphics.DrawImage(source, image); e.Graphics.Restore(state);
                    using (Pen outline = new Pen(UiTheme.Accent, 2)) e.Graphics.DrawRectangle(outline, chosen.X, chosen.Y, chosen.Width, chosen.Height);
                }
                using (Pen border = new Pen(UiTheme.Border)) e.Graphics.DrawRectangle(border, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
        }
    }
}
