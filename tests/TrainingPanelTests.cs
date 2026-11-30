using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using FarmMacro;

static class TrainingPanelTests
{
    sealed class Backend : IInputBackend
    {
        public int Presses;
        public void BindTarget(IntPtr target) { }
        public bool IsTargetForeground(IntPtr target) { return true; }
        public bool Press(IntPtr target, MacroAction action) { Presses++; return true; }
        public void Release(string input) { }
        public void ReleaseAll() { }
    }
    sealed class Frames : ITrainingFrameSource
    {
        public bool After;
        public bool TryCapture(IntPtr target, out Bitmap frame, out string reason) { frame = MakeFrame(After); reason = null; return true; }
    }
    sealed class RecordingSource : IRecordingSource
    {
        public readonly HashSet<string> Pressed = new HashSet<string>();
        public bool Fail;
        public void BindTarget(IntPtr target) { }
        public bool IsTargetForeground(IntPtr target) { return true; }
        public HashSet<string> ReadPressedInputs() { if (Fail) throw new IOException("simulated recording source failure"); return new HashSet<string>(Pressed); }
        public bool TryGetMousePosition(IntPtr target, out int x, out int y) { x = 80; y = 50; return true; }
    }
    static int passed;
    static object Field(object value, string field) { return value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value); }
    static void Set(object value, string field, object content) { value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, content); }
    static void Invoke(object value, string method) { value.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(value, null); }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static void Run(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    static Bitmap MakeFrame(bool after)
    {
        Bitmap image = new Bitmap(240, 160);
        using (Graphics graphics = Graphics.FromImage(image)) {
            graphics.Clear(Color.FromArgb(10, 20, 35));
            using (Brush brush = new SolidBrush(after ? Color.MediumPurple : Color.MediumAquamarine)) graphics.FillRectangle(brush, 20, 20, 140, 70);
            using (Font font = new Font("Arial", 18, FontStyle.Bold)) graphics.DrawString(after ? "DONE" : "CLAIM", font, Brushes.Black, 26, 34);
            graphics.DrawRectangle(Pens.White, 21, 21, 137, 67);
        }
        return image;
    }
    static TrainingModule Fixture(string name)
    {
        using (Bitmap before = MakeFrame(false)) using (Bitmap after = MakeFrame(true)) {
            return new TrainingModule { Name = name, ProcessName = "PracticePad", Stages = new List<TrainingStage> {
                new TrainingStage { Name = "Claim", Before = TrainingImages.CreateCheckpoint(before, new Rectangle(20, 20, 140, 70), 92), After = TrainingImages.CreateCheckpoint(after, new Rectangle(20, 20, 140, 70), 95), Actions = new List<MacroStep> {
                    new MacroStep { Input = "Left click", IsDown = true, X = 80, Y = 50 }, new MacroStep { Input = "Left click", IsDown = false, DelayMs = 40 }
                }}
            }};
        }
    }
    static TrainingEngine CompletedPlayer()
    {
        long now = 0; Frames frames = new Frames(); TrainingEngine engine = new TrainingEngine(new Backend(), frames, delegate { return now; });
        engine.Start(new IntPtr(123), Fixture("Verified task"), 0, true, 0);
        for (int tick = 0; tick < 60 && engine.IsArmed; tick++) { frames.After = engine.Phase == TrainingPhase.WaitingForResult; engine.Tick(); now += 100; }
        Check(engine.Phase == TrainingPhase.Completed && engine.CompletedStages == 1 && engine.TotalActions > 0 && engine.Log.Count > 0, "Fake task did not reach a verified result"); return engine;
    }
    static void CheckReset(TrainingPanel panel, TrainingEngine player)
    {
        Check(!panel.IsBusy && panel.TotalActions == 0 && panel.VerifiedSteps == 0 && panel.ActiveDuration == TimeSpan.Zero, "Replacement draft retained visible prior results");
        Check(player.Phase == TrainingPhase.Stopped && player.TotalActions == 0 && player.CompletedStages == 0 && player.ActiveDuration == TimeSpan.Zero && player.Log.Count == 0, "Replacement draft retained player history");
    }
    [STAThread] static int Main()
    {
        string temporary = Path.Combine(Path.GetTempPath(), "FlowTrainingPanelTests-" + Guid.NewGuid().ToString("N"));
        try {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Run("Teaching preview controls cannot arm input, recording or screen capture", delegate {
                int targetReads = 0;
                using (TrainingPanel panel = new TrainingPanel(delegate { targetReads++; return null; }, delegate { return false; }, true)) {
                    panel.ApplyModule(Fixture("Preview fixture")); panel.ToggleRecording(); panel.ToggleRun(); panel.PracticeSelected(); panel.CheckScreen();
                    Check(!panel.IsBusy && !panel.IsRecording && !panel.IsSending && panel.TotalActions == 0 && panel.VerifiedSteps == 0 && targetReads == 0, "Preview attempted target access or input");
                }
            });
            Run("Teaching editor keeps detached actions and independent checkpoint thresholds", delegate {
                using (TrainingPanel panel = new TrainingPanel(delegate { return null; }, delegate { return false; }, true)) {
                    TrainingModule source = Fixture("Detached fixture"); panel.ApplyModule(source); source.Stages[0].Actions[0].X = 999;
                    TrainingModule snapshot = panel.CaptureModule(); Check(snapshot.Stages[0].Actions[0].X == 80 && snapshot.Stages[0].After.ThresholdPercent == 95, "Loading aliased actions or changed result threshold");
                    snapshot.Stages[0].Name = "Changed elsewhere"; Check(panel.CaptureModule().Stages[0].Name == "Claim", "Capturing aliased the editor");
                }
            });
            Run("Loading another taught task clears prior verification counters and activity", delegate {
                using (TrainingPanel panel = new TrainingPanel(delegate { return null; }, delegate { return false; }, true)) {
                    TrainingEngine player = CompletedPlayer(); Set(panel, "player", player); Set(panel, "hasRun", true);
                    panel.ApplyModule(new TrainingModule { Name = "Untested draft", Stages = new List<TrainingStage> { new TrainingStage { Name = "New step" } } }); CheckReset(panel, player);
                }
            });
            Run("Starting a new teaching draft clears prior verification counters and activity", delegate {
                using (TrainingPanel panel = new TrainingPanel(delegate { return null; }, delegate { return false; }, true)) {
                    TrainingEngine player = CompletedPlayer(); Set(panel, "player", player); Set(panel, "hasRun", true); Invoke(panel, "NewTask"); CheckReset(panel, player);
                }
            });
            Run("Unexpected recorder failures preserve previous actions and expose the failure", delegate {
                long now = 0; RecordingSource source = new RecordingSource(); MacroRecorder recorder = new MacroRecorder(source, delegate { return now; });
                using (TrainingPanel panel = new TrainingPanel(delegate { return null; }, delegate { return false; }, true)) {
                    panel.ApplyModule(Fixture("Recording fixture")); Set(panel, "recorder", recorder); Set(panel, "recordingStage", 0); Set(panel, "recordingTarget", new TargetWindow { Handle = new IntPtr(123) });
                    recorder.Start(new IntPtr(123)); recorder.Tick(); now = 100; source.Pressed.Add("B"); recorder.Tick(); Check(recorder.StepCount == 1, "Fake recording was not sampled");
                    Set(panel, "wasRecording", true); source.Fail = true; panel.Tick();
                    Check(!panel.IsBusy && panel.CaptureModule().Stages[0].Actions[0].Input == "Left click", "Failed recording replaced previous actions");
                    Check(panel.Status.Contains("simulated recording source failure") && panel.Status.Contains("Previous actions were kept"), "Recorder failure was hidden");
                }
            });
            Run("An explicitly finished recording stores the balanced taught actions", delegate {
                long now = 0; RecordingSource source = new RecordingSource(); MacroRecorder recorder = new MacroRecorder(source, delegate { return now; });
                using (TrainingPanel panel = new TrainingPanel(delegate { return null; }, delegate { return false; }, true)) {
                    panel.ApplyModule(Fixture("Finished recording")); Set(panel, "recorder", recorder); Set(panel, "recordingStage", 0);
                    recorder.Start(new IntPtr(123)); recorder.Tick(); now = 100; source.Pressed.Add("B"); recorder.Tick(); Set(panel, "wasRecording", true); Invoke(panel, "FinishRecording");
                    TrainingModule snapshot = panel.CaptureModule(); Check(snapshot.Stages[0].Actions.Count == 2 && snapshot.Stages[0].Actions[0].Input == "B" && !snapshot.Stages[0].Actions[1].IsDown, "Explicit finish did not store a balanced recording");
                }
            });
            Run("Opening taught tasks preserves an unrelated current draft name without selecting a saved task", delegate {
                TrainingLibrary library = new TrainingLibrary(temporary); library.Save(Fixture("Existing saved task")); int applies = 0;
                TrainingModule draft = new TrainingModule { Name = "My in-progress quest", Stages = new List<TrainingStage> { new TrainingStage { Name = "Draft" } } };
                using (TrainingLibraryForm form = new TrainingLibraryForm(delegate { return draft; }, delegate { applies++; }, delegate { return false; }, false, library)) {
                    Check(((TextBox)Field(form, "taskName")).Text == "My in-progress quest" && ((ListBox)Field(form, "names")).SelectedIndex == -1, "Library selected an unrelated overwrite name");
                    Invoke(form, "SaveCurrent"); Check(library.ListNames().Count == 2 && library.Load("My in-progress quest").Stages[0].Name == "Draft" && library.Load("Existing saved task").Stages[0].Name == "Claim" && applies == 0, "Saving a new draft changed another task or applied playback");
                }
            });
            Run("Taught task library preview does not capture, load or save current personal work", delegate {
                TrainingLibrary library = new TrainingLibrary(temporary); int captures = 0, applies = 0;
                using (TrainingLibraryForm form = new TrainingLibraryForm(delegate { captures++; return Fixture("Unexpected"); }, delegate { applies++; }, delegate { return false; }, true, library)) {
                    ((ListBox)Field(form, "names")).SelectedIndex = 0; Invoke(form, "LoadSelected"); Invoke(form, "SaveCurrent");
                    Check(captures == 0 && applies == 0 && library.ListNames().Count == 2, "Preview accessed current work or changed the library");
                }
            });
            Console.WriteLine(passed + " teaching panel checks passed."); return 0;
        } catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        finally { if (Directory.Exists(temporary)) { foreach (string file in Directory.GetFiles(temporary)) File.Delete(file); Directory.Delete(temporary); } }
    }
}
