using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using FarmMacro;

static class WorkspaceTests
{
    sealed class Backend : IInputBackend
    {
        public int Presses;
        public void BindTarget(IntPtr target) { }
        public bool IsTargetForeground(IntPtr target) { return false; }
        public bool Press(IntPtr target, MacroAction action) { Presses++; return true; }
        public void Release(string input) { }
        public void ReleaseAll() { }
    }
    static int passed;
    static object Field(object owner, string name) { return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner); }
    static object Call(object owner, string name, params object[] args) { return owner.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args); }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Run(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    [STAThread] static int Main()
    {
        try
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (MainForm form = new MainForm(true))
            {
                WorkspaceNavigation nav = (WorkspaceNavigation)Field(form, "navigation");
                ModernTabControl modes = (ModernTabControl)Field(form, "modes");
                QuickClickPanel mouse = (QuickClickPanel)Field(form, "quickClickPanel");
                MacroEngine engine = (MacroEngine)Field(form, "engine");
                SequencePanel sequence = (SequencePanel)Field(form, "sequencePanel");
                ComboBox target = (ComboBox)Field(form, "targets");
                // Native TabControl selection events begin when its handle exists.
                // Creating this hidden preview handle registers no app hotkeys.
                IntPtr workspaceHandle = modes.Handle;
                Run("Redesigned workspace opens on a named stopped mouse page with no chosen target", delegate {
                    Check(nav.SelectedIndex == 0 && modes.SelectedIndex == 0 && modes.HideHeaders, "initial navigation differs");
                    Check(((Label)Field(form, "pageTitle")).Text == "Mouse clicker", "the first page heading is empty or incorrect");
                    Check(!engine.IsArmed && !sequence.IsBusy && !(target.SelectedItem is TargetWindow), "opening selected a target or armed input");
                });
                Run("Sidebar selection and native page selection remain synchronized in both directions", delegate {
                    Check(modes.TabPages.Count == 6, "a workspace page is missing");
                    for (int index = 0; index < modes.TabPages.Count; index++) { nav.SelectedIndex = index; Check(modes.SelectedIndex == index && !String.IsNullOrWhiteSpace(((Label)Field(form, "pageTitle")).Text), "sidebar failed to select a page"); }
                    for (int index = modes.TabPages.Count - 1; index >= 0; index--) { modes.SelectedIndex = index; Check(nav.SelectedIndex == index, "native page did not update sidebar"); }
                    Check(!engine.IsArmed && !sequence.IsBusy, "navigation armed a macro");
                });
                Run("Changing workspace pages preserves ordered mouse settings and routine rows", delegate {
                    DataGridView grid = (DataGridView)Field(form, "grid"); int rows = grid.Rows.Count;
                    string firstInput = Convert.ToString(grid.Rows[0].Cells[1].Value);
                    mouse.ApplySettings(new QuickClickSettings { Input = "Right click", UseMultiplePoints = true, Points = new List<ClickPoint> { new ClickPoint { X = 20, Y = 30 }, new ClickPoint { X = 40, Y = 50 } }, Burst = 2, MaxClicks = 17 });
                    for (int index = 1; index < 5; index++) nav.SelectedIndex = index;
                    nav.SelectedIndex = 0;
                    QuickClickSettings current = mouse.CaptureSettings();
                    Check(current.UseMultiplePoints && current.Points.Count == 2 && current.Points[1].X == 40 && current.Input == "Right click" && current.Burst == 2 && current.MaxClicks == 17, "navigation reset the mouse setup");
                    Check(grid.Rows.Count == rows && Convert.ToString(grid.Rows[0].Cells[1].Value) == firstInput, "navigation changed routine rows");
                });
                Backend backend = new Backend();
                MacroEngine fake = new MacroEngine(backend, delegate { return 0; });
                form.GetType().GetField("engine", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(form, fake);
                Run("An armed session locks sidebar interaction and rejects changing the active mode", delegate {
                    fake.Start(new IntPtr(123), new[] { new MacroAction { Enabled = true, Input = "Space", IntervalMs = 1000, HoldMs = 40, Burst = 1 } }, 3000, 0);
                    Call(form, "SetEditing", false);
                    Check(!nav.NavigationEnabled, "sidebar remained interactive during a session");
                    nav.SelectedIndex = 3;
                    Check(modes.SelectedIndex == 0 && nav.SelectedIndex == 0 && backend.Presses == 0, "armed navigation changed mode or sent input");
                    fake.Stop(); Call(form, "SetEditing", true);
                    Check(nav.NavigationEnabled, "stopping did not restore navigation");
                });
                Run("Loading a route through the redesigned workspace stays stopped on the current page", delegate {
                    nav.SelectedIndex = 3;
                    MacroWorkspaceProfile profile = new MacroWorkspaceProfile { Version = 2, Name = "Workspace route fixture", Timers = new SavedProfile(), Sequence = new SavedSequence(), Clicker = new QuickClickSettings { UseMultiplePoints = true, Points = new List<ClickPoint> { new ClickPoint { X = 70, Y = 80 } }, MaxClicks = 9 } };
                    Call(form, "ApplyWorkspace", profile);
                    profile.Clicker.Points[0].X = 999;
                    Check(nav.SelectedIndex == 3 && modes.SelectedIndex == 3 && !fake.IsArmed && !sequence.IsBusy && backend.Presses == 0, "loading navigated or started input");
                    Check(mouse.CaptureSettings().Points[0].X == 70 && mouse.CaptureSettings().MaxClicks == 9 && !(target.SelectedItem is TargetWindow), "load lost its detached route or selected a target");
                });
            }
            Console.WriteLine(passed + " workspace checks passed."); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
