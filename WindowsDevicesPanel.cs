using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FarmMacro
{
    public sealed class WindowsDevicesPanel : UserControl
    {
        readonly Func<MacroWorkspaceProfile> capture;
        readonly Func<bool> busy;
        readonly Label message = new Label();
        string status = "Map each action on your phone before starting.";
        public string Status { get { return status; } }

        public WindowsDevicesPanel(Func<MacroWorkspaceProfile> capture, Func<bool> busy)
        {
            this.capture = capture; this.busy = busy;
            BackColor = UiTheme.Background; ForeColor = UiTheme.Text; Font = UiTheme.BodyFont;
            Dock = DockStyle.Fill; AutoScroll = true; AutoScrollMinSize = new Size(760, 300);
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, MinimumSize = new Size(760, 300), Padding = new Padding(0), Margin = new Padding(0), ColumnCount = 2, RowCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(layout);
            CardPanel android = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 14), Margin = new Padding(0, 0, 14, 0) };
            TableLayoutPanel content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = new Padding(0) };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.Controls.Add(new Label { Text = "Android handoff", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 16, FontStyle.Bold), Margin = new Padding(0) }, 0, 0);
            content.Controls.Add(new Label { Text = "Take your Routines timers to your phone. Choose an app and map its controls before you start.", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, Margin = new Padding(0) }, 0, 1);
            TableLayoutPanel steps = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
            for (int index = 0; index < 3; index++) steps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3));
            steps.Controls.Add(Step("01", "Export", "Save your timer draft."), 0, 0);
            steps.Controls.Add(Step("02", "Transfer", "Open it on Android."), 1, 0);
            steps.Controls.Add(Step("03", "Map & test", "Place points on screen."), 2, 0);
            content.Controls.Add(steps, 0, 2);
            FlowLayoutPanel buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
            Button export = new ModernButton { Text = "Export Android draft", Size = new Size(180, 38), Margin = new Padding(0, 0, 8, 0) };
            UiTheme.StyleButton(export, true); export.Click += delegate { ExportDraft(); }; buttons.Controls.Add(export);
            Button folder = new ModernButton { Text = "Android files", Size = new Size(118, 38), Margin = new Padding(0) };
            UiTheme.StyleButton(folder, false); folder.Click += delegate { OpenAndroidFiles(); }; buttons.Controls.Add(folder);
            content.Controls.Add(buttons, 0, 3);
            message.Text = status; message.Dock = DockStyle.Fill; message.AutoEllipsis = true; message.ForeColor = UiTheme.Muted; message.Margin = new Padding(0, 7, 0, 0);
            content.Controls.Add(message, 0, 4);
            android.Controls.Add(content); layout.Controls.Add(android, 0, 0);
            CardPanel platforms = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18, 16, 18, 14), Margin = new Padding(0) };
            TableLayoutPanel support = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0) };
            support.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            support.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); support.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
            support.RowStyles.Add(new RowStyle(SizeType.Absolute, 76)); support.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            support.Controls.Add(new Label { Text = "Availability", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 15, FontStyle.Bold), Margin = new Padding(0) }, 0, 0);
            support.Controls.Add(Platform("Windows", "READY", "Clicks, keys and recordings", UiTheme.Accent), 0, 1);
            support.Controls.Add(Platform("Android", "PREVIEW", "Tap points and straight swipes", UiTheme.Indigo), 0, 2);
            support.Controls.Add(new Label { Text = "macOS, Linux & iOS\r\nNot available yet.", Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, Margin = new Padding(0, 8, 0, 0), UseMnemonic = false }, 0, 3);
            platforms.Controls.Add(support); layout.Controls.Add(platforms, 1, 0);
        }
        static Control Step(string number, string title, string description)
        {
            CardPanel card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 8, 6), Margin = new Padding(0, 0, 7, 0), BackColor = UiTheme.SurfaceRaised, DrawBorder = false, CornerRadius = 9 };
            card.Controls.Add(new Label { Text = description, Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, Margin = new Padding(0), AutoEllipsis = true, UseMnemonic = false });
            card.Controls.Add(new Label { Text = number + "  " + title, Dock = DockStyle.Top, Height = 25, Font = UiTheme.ButtonFont, ForeColor = UiTheme.Accent, Margin = new Padding(0), UseMnemonic = false });
            return card;
        }
        static Control Platform(string title, string badge, string description, Color accent)
        {
            Panel panel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            TableLayoutPanel heading = new TableLayoutPanel { Dock = DockStyle.Top, Height = 29, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            heading.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = UiTheme.Text, Font = new Font(UiTheme.BodyFont, FontStyle.Bold), Margin = new Padding(0), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            heading.Controls.Add(new Label { Text = badge, Dock = DockStyle.Fill, ForeColor = accent, Font = new Font("Segoe UI", 8F, FontStyle.Bold), Margin = new Padding(0), TextAlign = ContentAlignment.MiddleRight }, 1, 0);
            panel.Controls.Add(new Label { Text = description, Dock = DockStyle.Fill, ForeColor = UiTheme.Muted, Margin = new Padding(0), AutoEllipsis = true });
            panel.Controls.Add(heading);
            return panel;
        }
        void ExportDraft()
        {
            if (busy()) { SetStatus("Stop playback or recording before exporting.", true); return; }
            try
            {
                MacroWorkspaceProfile workspace = capture();
                MobileProfileExport.CreateDraft(workspace);
                using (SaveFileDialog dialog = new SaveFileDialog { Title = "Export an Android timer draft", Filter = "Mobile macro profile (*.json)|*.json", DefaultExt = "json", AddExtension = true, OverwritePrompt = true, FileName = "FlowMacro-mobile.json", CheckPathExists = true, RestoreDirectory = true })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    if (busy()) { SetStatus("Stop the macro before exporting.", true); return; }
                    MobileProfileExport.Export(workspace, dialog.FileName);
                    SetStatus("Android draft exported. Map its points on your phone before starting.", false);
                }
            }
            catch (Exception ex) { SetStatus("Could not export: " + ex.Message, true); }
        }
        void OpenAndroidFiles()
        {
            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "android", "dist");
                if (!Directory.Exists(folder)) { SetStatus("Android files are not present beside this executable.", true); return; }
                System.Diagnostics.Process.Start(folder);
            }
            catch (Exception ex) { SetStatus("Could not open Android files: " + ex.Message, true); }
        }
        void SetStatus(string text, bool error) { status = text; message.Text = text; message.ForeColor = error ? Color.Salmon : UiTheme.Muted; }
    }
}
