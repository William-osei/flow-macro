using System;
using System.Drawing;
using System.Windows.Forms;

namespace FarmMacro
{
    public sealed class HelpForm : Form
    {
        readonly Icon appIcon;
        readonly Image mark;
        readonly bool previewMode;

        public HelpForm(string shortcutLegend) : this(shortcutLegend, false) { }
        public HelpForm(string shortcutLegend, bool preview)
        {
            previewMode = preview;
            Text = BrandAssets.AppName + " - Quick help";
            Size = new Size(780, 680);
            MinimumSize = new Size(600, 460);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.Background;
            ForeColor = UiTheme.Text;
            Font = UiTheme.BodyFont;
            UiTheme.StyleWindow(this);
            appIcon = BrandAssets.LoadIcon(); Icon = appIcon;
            mark = BrandAssets.CreateMark(96);
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 18, 24, 16), ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(layout);
            TableLayoutPanel header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Margin = new Padding(0) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 20)); header.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            PictureBox emblem = new PictureBox { Image = mark, SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Top, Height = 48, Margin = new Padding(0, 9, 12, 0) };
            header.Controls.Add(emblem, 0, 0); header.SetRowSpan(emblem, 3);
            header.Controls.Add(new Label { Text = "FLOW MACRO  /  " + BrandAssets.Version, Dock = DockStyle.Fill, Margin = new Padding(0), ForeColor = UiTheme.Muted, Font = UiTheme.ButtonFont }, 1, 0);
            header.Controls.Add(new Label { Text = "Quick guide", Dock = DockStyle.Fill, Margin = new Padding(0), Font = new Font("Segoe UI", 22F, FontStyle.Bold) }, 1, 1);
            header.Controls.Add(new Label { Text = "Choose a workflow. Keep every step in your control.", Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 0), ForeColor = UiTheme.Muted }, 1, 2);
            layout.Controls.Add(header, 0, 0);
            ModernTabControl tabs = new ModernTabControl { Dock = DockStyle.Fill };
            UiTheme.StyleTabs(tabs);
            TabPage guide = Page("Getting started");
            TabPage updates = Page("Release notes");
            tabs.TabPages.Add(guide); tabs.TabPages.Add(updates);
            FlowLayoutPanel guideFlow = Sections(guide);
            AddCard(guideFlow, "01  /  Choose the app you want to control", "Use the sidebar to choose a workflow. In a smaller window, hover over a rail icon to see its page name. Select a Target window above the workspace, then focus it during the countdown. Switching away pauses input; stop before typing inside the target. It still needs focus when Flow Macro is hidden in the tray.");
            AddCard(guideFlow, "02  /  Set up clicks, timers or a recording", "Mouse clicker handles one point or a numbered route. Routines give each key or click an independent timer. Record & replay preserves event order, holds, chords and click positions. F8 starts or finishes recording; continuous pointer or camera motion is not recorded.");
            AddCard(guideFlow, "03  /  Place your numbered mouse points", "In Mouse clicker, choose Destination → Multiple points → Arrange points. Click empty space to add a circle, drag a number to move it, or change its order with Earlier/Later. Save returns to the app without starting. Playback cycles 1 → 2 → 3 → 1 and completes the chosen burst at each point. The displayed F11 shortcut can capture a fixed point or append a route point while stopped.");
            AddCard(guideFlow, "04  /  Pick a stopping point", "For mouse clicking, choose an exact click limit, an active-time limit or Run until I stop it. Totals count individual clicks, including bursts. A final burst may be partial; its last hold releases normally. Session status and Start/Stop stay below the workspace. F10 stops and releases held inputs immediately.");
            AddCard(guideFlow, "Teach & run · Experimental Windows preview", "Teach one small step as Capture start → Record/F8 → Capture result. Focus the selected window during each five-second capture countdown, then choose a stable, distinctive image region. Keep its window size and layout unchanged. Two matching observations are required before actions and before advancing. This uses local image matching, without OCR or quest understanding.");
            AddCard(guideFlow, "Practice before using a live game", "Open the Practice pad from Teach & run to load a general Ready → Claim → Claimed lesson while stopped. Select the pad as the target, Reset it to Ready, choose Practice step and focus it during the countdown. Check screen compares taught regions without sending actions. Practice step tries the selected step; Run taught task/F9 runs all steps once. Every step must be fully taught.");
            AddCard(guideFlow, "Keep taught tasks under your control", "A focus change during taught actions releases held inputs and stops for review. Use Profiles → Browse taught tasks to save or load drafts separately from workspace profiles; loading stays stopped. Exports include the selected image crops. Neverland quests have not been verified. Teaching an actual daily claim may require its next reset before replay testing.");
            AddCard(guideFlow, "Keep timing and layouts predictable", "Points are relative to the target window, so recheck them after resizing or changing its layout. Keep CD preserves a single-press timer's next allowed time across focus pauses. Its first press uses the initial delay; explicit Stop/Start begins a new session. It does not read the target's cooldown display.");
            AddCard(guideFlow, "Save your setup once", "Profiles keeps clicker settings, routine timers and the recording together. Browse starter presets adds a general example to your library for review. Browse taught tasks opens the separate teaching library. Importing or loading stays stopped. Devices exports a timer draft for Android; map its tap points afresh on the phone before running.");
            AddCard(guideFlow, "Verify input delivery", "Input check sends a selected key or mouse button once or twice. The local test pad helps inspect received events. Counters mean Windows accepted the input; check what the receiving app did with it.");
            AddCard(guideFlow, "When the target runs as administrator", "Close Flow Macro and use Start Farm Macro as Administrator.cmd, reviewing Windows' prompt yourself, or run the target normally. Higher or unknown target privileges block starting. Double-click the tray icon to restore the app.");
            AddCard(guideFlow, "Your keyboard shortcuts", String.IsNullOrWhiteSpace(shortcutLegend) ? "F9 starts or stops the session. F10 stops. F8 records. F11 captures a point. Check the main window for Ctrl+Alt alternatives when a shortcut is reserved." : shortcutLegend);
            FlowLayoutPanel updatesFlow = Sections(updates);
            AddCard(updatesFlow, "Version 2.1 preview · Teach & run", "Teach local image checkpoints around recorded actions, check screens without input and practice a selected step before running a task once. A separate task library keeps drafts and cropped images local. The Practice pad provides a repeatable general lesson. This is a Windows prototype; live Neverland quest completion is unverified. Android remains the 1.6 preview; version 2.0 remains the stable download.");
            AddCard(updatesFlow, "Version 2.0 · A redesigned workspace", "A clearer sidebar adapts to a compact rail when space is limited. The target selector and session controls stay in consistent positions. Refined cards, aligned settings, recording tools, profiles and input checks share one navy and mint design. Existing profiles, shortcuts and macro behavior remain compatible. Android stays on the 1.6 preview.");
            AddCard(updatesFlow, "Version 1.7 · Numbered mouse points", "Build an ordered route of up to 100 mouse points. Arrange draggable circles over the selected window, change their order, and save the layout in a profile. Click totals, session limits, focus pausing and emergency stop apply across the whole route.");
            AddCard(updatesFlow, "Version 1.6 · Your own routines", "Find a saved profile by name. Public starter examples are general-purpose; your imported routines stay in your own library. Android adds tap points and straight swipes from floating controls, with a separate point and duration for each gesture.");
            AddCard(updatesFlow, "Version 1.5 · Presets within reach", "Open Profiles → Browse starter presets to browse starter setups. Add one to your library, then choose Load selected. Folder shortcuts help you find saved profiles and portable files. Loading always stays stopped.");
            AddCard(updatesFlow, "Version 1.4.1 · Cooldown timers", "Optional cooldown-preserving rows wait their full interval after the last accepted press, including across focus or modifier pauses. Each timer stays independent and uses the pointer position you choose.");
            AddCard(updatesFlow, "Version 1.4 · Flow Macro", "A general-purpose workspace with a dedicated mouse clicker, five clear pages, neutral starting settings and no automatic game selection. Existing FarmMacro.exe launchers and local profiles remain compatible.");
            AddCard(updatesFlow, "More control over clicks", "Left, right and middle buttons; single, double and custom bursts; fixed or current-pointer points; exact click totals; and a rate estimate that accounts for hold and release time.");
            AddCard(updatesFlow, "A cleaner recorder", "Start empty or use a general click or Space example. Clear and replacement protect existing editor events. Your saved routines remain available in Profiles.");
            AddCard(updatesFlow, "General input checks", "Choose any supported key or mouse button instead of a game-specific pair. Test once or twice, with a configurable countdown and hold. Permission checks and emergency stop remain in place.");
            AddCard(updatesFlow, "Profiles grow with the app", "Named setups now include mouse-clicker settings. Older profiles keep their existing timers and recordings and receive a default clicker. Android now starts with a general Tap 1 routine and numbered test points.");
            layout.Controls.Add(tabs, 0, 1);
            TableLayoutPanel footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 9, 0, 0), Margin = new Padding(0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            footer.Controls.Add(new Label { Text = "Your profiles stay local. Loading stays stopped.", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, Margin = new Padding(0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 0);
            Button close = new ModernButton { Text = "Close guide", Dock = DockStyle.Fill, Margin = new Padding(0), DialogResult = DialogResult.Cancel };
            UiTheme.StyleButton(close, false);
            close.Click += delegate { Close(); };
            footer.Controls.Add(close, 1, 0);
            layout.Controls.Add(footer, 0, 2);
            CancelButton = close;
            Shown += delegate
            {
                if (previewMode) return;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width - 16), Math.Min(MinimumSize.Height, area.Height - 16));
                Size = new Size(Math.Min(Width, area.Width - 16), Math.Min(Height, area.Height - 16));
            };
            Disposed += delegate { mark.Dispose(); appIcon.Dispose(); };
        }
        protected override bool ShowWithoutActivation { get { return previewMode || base.ShowWithoutActivation; } }
        public void RenderPreview(string path, Size size)
        {
            if (!previewMode) throw new InvalidOperationException("Preview mode is required.");
            MinimumSize = Size.Empty;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-20000, -20000);
            Size = size;
            Show(); PerformLayout(); Application.DoEvents();
            using (Bitmap bitmap = new Bitmap(Width, Height))
            {
                DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            Hide();
        }

        static TabPage Page(string title)
        {
            return new TabPage(title) { BackColor = UiTheme.Background, ForeColor = UiTheme.Text, Padding = new Padding(0, 8, 0, 0) };
        }
        static FlowLayoutPanel Sections(TabPage page)
        {
            FlowLayoutPanel panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(2, 6, 2, 0), Margin = new Padding(0) };
            page.Controls.Add(panel);
            panel.Resize += delegate { foreach (Control control in panel.Controls) FitCard(control, panel.ClientSize.Width); };
            return panel;
        }
        static void AddCard(FlowLayoutPanel parent, string title, string body)
        {
            CardPanel card = new CardPanel { Padding = new Padding(16, 12, 16, 14), Margin = new Padding(0, 0, 0, 10), Tag = body };
            Label heading = new Label { Text = title, Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = UiTheme.Text, UseMnemonic = false };
            Label description = new Label { Text = body, Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, UseMnemonic = false };
            card.Controls.Add(description); card.Controls.Add(heading);
            parent.Controls.Add(card);
            description.FontChanged += delegate { FitCard(card, parent.ClientSize.Width); };
            heading.FontChanged += delegate { FitCard(card, parent.ClientSize.Width); };
            FitCard(card, parent.ClientSize.Width);
        }
        static void FitCard(Control card, int width)
        {
            card.Width = Math.Max(200, width - 28);
            Label body = card.Controls[0] as Label;
            Label heading = card.Controls[1] as Label;
            if (body == null || heading == null) return;
            int available = Math.Max(100, card.Width - card.Padding.Horizontal);
            heading.Height = Math.Max(26, TextRenderer.MeasureText(heading.Text, heading.Font).Height + 6);
            Size measured = TextRenderer.MeasureText(Convert.ToString(card.Tag), body.Font, new Size(available, 2000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            card.Height = Math.Max(100, measured.Height + heading.Height + card.Padding.Vertical + 4);
        }
    }
}
