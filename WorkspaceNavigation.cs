using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FarmMacro
{
    /// <summary>Keyboard-accessible workspace navigation, with an optional icon rail.</summary>
    public sealed class WorkspaceNavigation : UserControl
    {
        static readonly string[] titles = { "Mouse clicker", "Routines", "Record & replay", "Profiles", "Devices", "Teach & run" };
        static readonly string[] descriptions = { "Clicks & points", "Keys & click timers", "Ordered sequences", "Your saved setups", "Android transfers", "Screen checkpoints" };
        readonly NavigationButton[] items = new NavigationButton[6];
        readonly ToolTip tips = new ToolTip();
        int selectedIndex;
        bool compact;
        bool navigationEnabled = true;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value < -1 || value >= items.Length) throw new ArgumentOutOfRangeException("value");
                if (selectedIndex == value) return;
                selectedIndex = value;
                RefreshSelection();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }
        public bool Compact
        {
            get { return compact; }
            set { if (compact == value) return; compact = value; ArrangeItems(); }
        }
        public bool NavigationEnabled
        {
            get { return navigationEnabled; }
            set { navigationEnabled = value; foreach (NavigationButton item in items) if (item != null) item.Enabled = value; }
        }

        public WorkspaceNavigation()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            BackColor = UiTheme.Navigation; ForeColor = UiTheme.Text; Font = UiTheme.BodyFont;
            AutoScaleMode = AutoScaleMode.Font; AutoScroll = true;
            Margin = new Padding(0); Padding = new Padding(8, 6, 8, 6); Size = new Size(188, 372);
            AccessibleName = "Workspace navigation"; AccessibleRole = AccessibleRole.Pane;
            for (int index = 0; index < items.Length; index++)
            {
                int itemIndex = index;
                NavigationButton item = new NavigationButton(this, index, titles[index], descriptions[index]);
                item.Click += delegate { if (NavigationEnabled) SelectedIndex = itemIndex; };
                items[index] = item; Controls.Add(item);
                tips.SetToolTip(item, titles[index] + " — " + descriptions[index]);
            }
            RefreshSelection(); ArrangeItems();
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); ArrangeItems(); }
        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); ArrangeItems(); }
        void ArrangeItems()
        {
            if (items[0] == null) return;
            float scale = Math.Max(1F, Font.Size / UiTheme.BodyFont.Size);
            int inset = (int)Math.Round((compact ? 7 : 8) * scale);
            int top = (int)Math.Round(6 * scale);
            Padding navigationPadding = new Padding(inset, top, inset, top);
            if (Padding != navigationPadding) Padding = navigationPadding;
            int height = (int)Math.Round((compact ? 52 : 64) * scale);
            int gap = (int)Math.Round(5 * scale);
            int width = Math.Max(0, ClientSize.Width - inset * 2 - (VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));
            SuspendLayout();
            try
            {
                for (int index = 0; index < items.Length; index++)
                {
                    NavigationButton item = items[index];
                    item.Compact = compact; item.SetBounds(inset, top + index * (height + gap), width, height);
                    item.Invalidate();
                }
                AutoScrollMinSize = new Size(0, top * 2 + items.Length * height + (items.Length - 1) * gap);
            }
            finally { ResumeLayout(false); }
        }
        void RefreshSelection()
        {
            for (int index = 0; index < items.Length; index++)
            {
                if (items[index] == null) continue;
                items[index].Selected = index == selectedIndex;
                items[index].AccessibleDescription = (index == selectedIndex ? "Selected. " : "") + descriptions[index];
                items[index].Invalidate();
            }
        }
        void MoveSelection(int current, int direction, bool edge)
        {
            if (!NavigationEnabled) return;
            int next = edge ? direction < 0 ? 0 : items.Length - 1 : Math.Max(0, Math.Min(items.Length - 1, current + direction));
            SelectedIndex = next; items[next].Focus();
        }
        public void AssertLayout()
        {
            if (HorizontalScroll.Visible) throw new InvalidOperationException("The navigation should not need horizontal scrolling.");
            foreach (NavigationButton item in items)
            {
                if (item.Width < 42 || item.Height < 42 || item.Left < 0 || item.Right > ClientSize.Width)
                    throw new InvalidOperationException("A workspace navigation item is clipped.");
                if (!compact && TextRenderer.MeasureText(item.Text, item.Font).Width > item.Width - (int)(55 * Math.Max(1F, item.Font.Size / UiTheme.ButtonFont.Size)))
                    throw new InvalidOperationException("A workspace navigation label is clipped: " + item.Text);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) tips.Dispose(); base.Dispose(disposing); }

        sealed class NavigationButton : Button
        {
            readonly WorkspaceNavigation owner;
            readonly int index;
            readonly string description;
            Font descriptionFont;
            bool hovered;
            bool pressed;
            public bool Compact;
            public bool Selected;
            public NavigationButton(WorkspaceNavigation owner, int index, string title, string description)
            {
                this.owner = owner; this.index = index; this.description = description;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Text = title; AccessibleName = title; AccessibleRole = AccessibleRole.PageTab;
                Font = UiTheme.ButtonFont; Margin = new Padding(0); Padding = new Padding(0);
                FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
                UseVisualStyleBackColor = false; BackColor = UiTheme.Navigation; ForeColor = UiTheme.Text;
                Cursor = Cursors.Hand; TabStop = true; UpdateDescriptionFont();
            }
            void UpdateDescriptionFont()
            {
                if (descriptionFont != null) descriptionFont.Dispose();
                descriptionFont = new Font(Font.FontFamily, Math.Max(7.5F, Font.Size * 0.87F), FontStyle.Regular);
            }
            protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); UpdateDescriptionFont(); Invalidate(); }
            protected override void OnPaintBackground(PaintEventArgs e)
            { using (SolidBrush brush = new SolidBrush(UiTheme.Navigation)) e.Graphics.FillRectangle(brush, ClientRectangle); }
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Width < 4 || Height < 4) return;
                float scale = Math.Max(1F, Font.Size / UiTheme.ButtonFont.Size);
                GraphicsState state = e.Graphics.Save();
                try
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Color fill = Selected ? UiTheme.Blend(UiTheme.Navigation, UiTheme.Accent, 0.10F) : hovered ? UiTheme.Surface : UiTheme.Navigation;
                    if (pressed) fill = UiTheme.Blend(fill, UiTheme.Accent, 0.06F);
                    Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
                    using (GraphicsPath path = UiTheme.RoundRect(box, 10))
                    using (SolidBrush brush = new SolidBrush(fill)) e.Graphics.FillPath(brush, path);
                    if (Selected)
                    {
                        using (GraphicsPath path = UiTheme.RoundRect(new Rectangle(0, Height / 2 - (int)(10 * scale), Math.Max(2, (int)(3 * scale)), (int)(20 * scale)), 2))
                        using (SolidBrush brush = new SolidBrush(Enabled ? UiTheme.Accent : UiTheme.Muted)) e.Graphics.FillPath(brush, path);
                    }
                    int iconSize = (int)Math.Round(22 * scale);
                    int iconLeft = Compact ? (Width - iconSize) / 2 : (int)Math.Round(14 * scale);
                    Rectangle icon = new Rectangle(iconLeft, (Height - iconSize) / 2, iconSize, iconSize);
                    Color iconColor = !Enabled ? UiTheme.Muted : Selected ? UiTheme.Accent : UiTheme.MutedStrong;
                    DrawIcon(e.Graphics, index, icon, iconColor);
                    if (!Compact)
                    {
                        int left = icon.Right + (int)Math.Round(12 * scale);
                        int width = Math.Max(0, Width - left - (int)(6 * scale));
                        Rectangle title = new Rectangle(left, (int)(12 * scale), width, (int)(20 * scale));
                        Rectangle detail = new Rectangle(left, (int)(34 * scale), width, (int)(17 * scale));
                        TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                        TextRenderer.DrawText(e.Graphics, Text, Font, title, !Enabled ? UiTheme.Muted : Selected ? UiTheme.Text : UiTheme.MutedStrong, flags);
                        TextRenderer.DrawText(e.Graphics, description, descriptionFont, detail, UiTheme.Muted, flags);
                    }
                    if (Focused && ShowFocusCues)
                        ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(box, -4, -4), UiTheme.Accent, fill);
                }
                finally { e.Graphics.Restore(state); }
            }
            protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) pressed = true; Invalidate(); base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
            protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) pressed = false; Invalidate(); base.OnMouseCaptureChanged(e); }
            protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
            protected override void OnLostFocus(EventArgs e) { pressed = false; Invalidate(); base.OnLostFocus(e); }
            protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
            protected override bool IsInputKey(Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                return key == Keys.Up || key == Keys.Down || key == Keys.Left || key == Keys.Right || key == Keys.Home || key == Keys.End || base.IsInputKey(keyData);
            }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Left || e.KeyCode == Keys.Down || e.KeyCode == Keys.Right || e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
                {
                    int direction = e.KeyCode == Keys.Up || e.KeyCode == Keys.Left || e.KeyCode == Keys.Home ? -1 : 1;
                    owner.MoveSelection(index, direction, e.KeyCode == Keys.Home || e.KeyCode == Keys.End);
                    e.SuppressKeyPress = e.Handled = true; return;
                }
                base.OnKeyDown(e);
            }
            protected override void Dispose(bool disposing) { if (disposing && descriptionFont != null) { descriptionFont.Dispose(); descriptionFont = null; } base.Dispose(disposing); }
        }

        static void DrawIcon(Graphics graphics, int index, Rectangle bounds, Color color)
        {
            GraphicsState state = graphics.Save();
            graphics.TranslateTransform(bounds.Left, bounds.Top); graphics.ScaleTransform(bounds.Width / 24F, bounds.Height / 24F);
            using (Pen pen = new Pen(color, 1.65F))
            {
                pen.StartCap = pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                if (index == 0)
                {
                    graphics.DrawPolygon(pen, new[] { new PointF(5, 2), new PointF(6, 19), new PointF(11, 14), new PointF(15, 21), new PointF(18, 19), new PointF(14, 12), new PointF(21, 11) });
                }
                else if (index == 1)
                {
                    graphics.DrawLine(pen, 3, 6, 21, 6); graphics.DrawLine(pen, 3, 12, 21, 12); graphics.DrawLine(pen, 3, 18, 21, 18);
                    using (SolidBrush fill = new SolidBrush(UiTheme.Navigation))
                    {
                        graphics.FillEllipse(fill, 6, 3, 5, 5); graphics.FillEllipse(fill, 14, 9, 5, 5); graphics.FillEllipse(fill, 8, 15, 5, 5);
                    }
                    graphics.DrawEllipse(pen, 6, 3, 5, 5); graphics.DrawEllipse(pen, 14, 9, 5, 5); graphics.DrawEllipse(pen, 8, 15, 5, 5);
                }
                else if (index == 2)
                {
                    graphics.DrawEllipse(pen, 3, 4, 7, 7);
                    graphics.DrawPolygon(pen, new[] { new PointF(15, 4), new PointF(21, 9), new PointF(15, 14) });
                    graphics.DrawLine(pen, 3, 18, 21, 18); graphics.DrawLine(pen, 3, 22, 15, 22);
                }
                else if (index == 3)
                {
                    graphics.DrawPolygon(pen, new[] { new PointF(3, 6), new PointF(10, 6), new PointF(12, 9), new PointF(21, 9), new PointF(21, 20), new PointF(3, 20) });
                    graphics.DrawLine(pen, 7, 14, 16, 14);
                }
                else if (index == 4)
                {
                    using (GraphicsPath phone = UiTheme.RoundRect(new Rectangle(7, 2, 11, 20), 3)) graphics.DrawPath(pen, phone);
                    graphics.DrawLine(pen, 11, 18, 14, 18); graphics.DrawLine(pen, 11, 5, 14, 5);
                }
                else
                {
                    graphics.DrawLine(pen, 3, 8, 3, 3); graphics.DrawLine(pen, 3, 3, 8, 3);
                    graphics.DrawLine(pen, 16, 3, 21, 3); graphics.DrawLine(pen, 21, 3, 21, 8);
                    graphics.DrawLine(pen, 3, 16, 3, 21); graphics.DrawLine(pen, 3, 21, 8, 21);
                    graphics.DrawLine(pen, 16, 21, 21, 21); graphics.DrawLine(pen, 21, 21, 21, 16);
                    graphics.DrawPolygon(pen, new[] { new PointF(9, 7), new PointF(17, 12), new PointF(9, 17) });
                }
            }
            graphics.Restore(state);
        }
    }
}
