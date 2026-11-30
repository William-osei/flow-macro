using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FarmMacro;

static class TrainingIntegrationTests
{
    sealed class Fixture : IInputBackend, ITrainingFrameSource, ITrainingTargetSize
    {
        public TrainingPracticePad Pad;
        public int Presses;
        public int Releases;
        public void BindTarget(IntPtr target) { }
        public bool IsTargetForeground(IntPtr target) { return true; }
        public bool Press(IntPtr target, MacroAction action)
        {
            Presses++;
            return action.X.HasValue && action.Y.HasValue && Pad.ClickForTest(action.X.Value, action.Y.Value);
        }
        public void Release(string input) { Releases++; }
        public void ReleaseAll() { Releases++; }
        public bool TryCapture(IntPtr target, out Bitmap frame, out string reason) { frame = Pad.DrawFrame(); reason = null; return true; }
        public bool TryGetClientSize(IntPtr target, out Size size, out string reason) { size = Pad.ClientSize; reason = null; return true; }
    }
    static int passed;
    static object Field(object owner, string name) { return owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner); }
    static object Call(object owner, string name, params object[] args) { return owner.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args); }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static void Run(string name, Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
    [STAThread] static int Main()
    {
        try
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            TrainingModule lesson = TrainingPracticePad.CreateLesson();
            using (TrainingPracticePad pad = new TrainingPracticePad(true))
            {
                pad.ShowInTaskbar = false; pad.StartPosition = FormStartPosition.Manual; pad.Location = new Point(-20000, -20000); pad.Show(); Application.DoEvents();
                Fixture fixture = new Fixture { Pad = pad }; long now = 0;
                TrainingEngine engine = new TrainingEngine(fixture, fixture, delegate { return now; });
                Run("Practice lesson matches the rendered start screen and excludes its result", delegate {
                    lesson.ValidateRunnable();
                    using (Bitmap frame = pad.DrawFrame())
                    {
                        Check(TrainingImages.Match(frame, lesson.Stages[0].Before).IsMatch, "practice start cannot be recognized");
                        Check(!TrainingImages.Match(frame, lesson.Stages[0].After).IsMatch, "practice result already matches before a claim");
                    }
                });
                Run("Rendered practice UI completes exactly one claim only after verified screen transitions", delegate {
                    engine.Start(new IntPtr(123), lesson, 0, false, 0);
                    for (now = 0; now <= 3000 && engine.IsArmed; now += 100) engine.Tick();
                    Check(engine.Phase == TrainingPhase.Completed && engine.CompletedStages == 1, "result did not verify: " + engine.Status);
                    Check(pad.Claims == 1 && fixture.Presses == 1 && engine.TotalActions == 1 && fixture.Releases >= 2, "claim or release count differs");
                    for (int tick = 0; tick < 10; tick++) { now += 1000; engine.Tick(); }
                    Check(pad.Claims == 1 && fixture.Presses == 1, "completed task repeated input");
                });
                Run("Already claimed practice reward never sends another click", delegate {
                    engine.Start(new IntPtr(123), lesson, 0, false, 0); engine.Tick();
                    now += 31000; engine.Tick();
                    Check(engine.Phase == TrainingPhase.NeedsAttention && fixture.Presses == 1 && pad.Claims == 1 && engine.CompletedStages == 0, "already completed screen caused input or false completion");
                });
                pad.ResetPractice();
                Run("Reset makes the practice exercise recognizable for a later explicit run", delegate {
                    using (Bitmap frame = pad.DrawFrame()) Check(TrainingImages.Match(frame, lesson.Stages[0].Before).IsMatch, "reset did not restore the start");
                    Check(!pad.RewardClaimed && !engine.IsArmed && fixture.Presses == 1, "reset started playback");
                });
                using (MainForm form = new MainForm(true))
                {
                    WorkspaceNavigation nav = (WorkspaceNavigation)Field(form, "navigation");
                    ModernTabControl modes = (ModernTabControl)Field(form, "modes");
                    TrainingPanel panel = (TrainingPanel)Field(form, "trainingPanel");
                    SequencePanel sequence = (SequencePanel)Field(form, "sequencePanel");
                    IntPtr handle = modes.Handle;
                    Run("Taught task loading is detached and stays stopped without choosing a target", delegate {
                        nav.SelectedIndex = 5; panel.ApplyModule(lesson);
                        TrainingModule copy = panel.CaptureModule(); copy.Stages[0].Actions[0].X = 1;
                        Check(panel.CaptureModule().Stages[0].Actions[0].X != 1 && !panel.IsBusy && panel.VerifiedSteps == 0 && !sequence.IsBusy, "load aliased or armed a task");
                        Check(!(((ComboBox)Field(form, "targets")).SelectedItem is TargetWindow), "loading chose a target");
                        Check(((Label)Field(form, "pageTitle")).Text == "Teach & run", "training page is not named");
                    });
                    Run("Preview teaching commands are inert and F8 stays in Teach and run", delegate {
                        panel.ToggleRun(); panel.PracticeSelected(); panel.CheckScreen(); Call(form, "ToggleRecording");
                        Check(nav.SelectedIndex == 5 && modes.SelectedIndex == 5 && !panel.IsBusy && !sequence.IsBusy, "preview command ran input or switched to recorder");
                    });
                    Run("Training playback locks page navigation and global Stop releases it", delegate {
                        TrainingEngine fakePlayer = new TrainingEngine(fixture, fixture, delegate { return now; });
                        panel.GetType().GetField("player", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(panel, fakePlayer);
                        fakePlayer.Start(new IntPtr(123), lesson, 0, false, 5000); Call(form, "SetEditing", false);
                        Check(!nav.NavigationEnabled && panel.IsBusy, "training did not lock navigation");
                        nav.SelectedIndex = 3;
                        Check(nav.SelectedIndex == 5 && modes.SelectedIndex == 5, "busy training allowed a mode switch");
                        int beforeStop = fixture.Releases; Call(form, "Stop");
                        Check(!panel.IsBusy && nav.NavigationEnabled && fixture.Releases > beforeStop, "global stop did not release training");
                    });
                }
                pad.Hide();
            }
            Run("Unbound native capture fails without taking a screen frame", delegate {
                NativeTrainingFrameSource capture = new NativeTrainingFrameSource(new NativeInput()); Bitmap frame; string reason;
                Check(!capture.TryCapture(IntPtr.Zero, out frame, out reason) && frame == null && !String.IsNullOrWhiteSpace(reason), "unbound capture returned pixels");
                CheckpointPickerForm.CancelActive();
            });
            Console.WriteLine(passed + " training integration checks passed. No OS input sent."); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
