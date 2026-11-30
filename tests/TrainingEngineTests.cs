using System;
using System.Collections.Generic;
using System.Drawing;
using FarmMacro;

static class TrainingEngineTests
{
    sealed class Input : IInputBackend, IInputReadiness
    {
        public bool Focus = true, Ready = true, Accept = true, FailPress, FailBind, FailRelease;
        public int BindCount;
        public readonly List<string> Events = new List<string>();
        public readonly HashSet<string> Held = new HashSet<string>();
        public void BindTarget(IntPtr target) { BindCount++; if (FailBind) throw new InvalidOperationException("target unavailable"); }
        public bool IsTargetForeground(IntPtr target) { return Focus; }
        public bool CanSend(MacroAction action, out string reason) { reason = "release the physical modifiers"; return Ready; }
        public bool Press(IntPtr target, MacroAction action)
        {
            if (!Accept) return false;
            Events.Add("down:" + action.Input); Held.Add(action.Input);
            if (FailPress) throw new InvalidOperationException("packet failure");
            return true;
        }
        public void Release(string input) { Held.Remove(input); Events.Add("up:" + input); }
        public void ReleaseAll()
        {
            foreach (string input in new List<string>(Held)) Release(input);
            if (FailRelease) throw new InvalidOperationException("release failure");
        }
    }
    sealed class Frames : ITrainingFrameSource, ITrainingTargetSize
    {
        public Bitmap Current, LastIssued;
        public int Captures;
        public bool Available = true, Fail, GeometryAvailable = true;
        public Action Capturing;
        public bool TryCapture(IntPtr target, out Bitmap frame, out string reason)
        {
            Captures++; frame = new Bitmap(Current); LastIssued = frame;
            if (Capturing != null) Capturing();
            reason = "the target is covered";
            if (Fail) throw new InvalidOperationException("capture failure");
            return Available;
        }
        public bool TryGetClientSize(IntPtr target, out Size size, out string reason)
        {
            size = Current.Size; reason = "target bounds unavailable"; return GeometryAvailable;
        }
    }
    sealed class CaptureOnly : ITrainingFrameSource
    {
        readonly Frames frames;
        public CaptureOnly(Frames frames) { this.frames = frames; }
        public bool TryCapture(IntPtr target, out Bitmap frame, out string reason) { return frames.TryCapture(target, out frame, out reason); }
    }
    sealed class Rig : IDisposable
    {
        public readonly Input Input = new Input();
        public readonly Frames Frames = new Frames();
        public readonly Bitmap Before = Pattern(0), After = Pattern(1), Third = Pattern(2), Unknown = Pattern(3);
        public TrainingModule Module;
        public TrainingEngine Engine;
        public long Time;
        public Rig()
        {
            Frames.Current = Before;
            Module = new TrainingModule { Name = "Checkpoint fixture", ProcessName = "Fixture", Stages = new List<TrainingStage> { Stage("Claim reward", Before, After, "Space") } };
            Engine = new TrainingEngine(Input, Frames, delegate { return Time; });
        }
        public void Start() { Engine.Start(new IntPtr(1), Module, 0, false, 0); }
        public void Tick(long time) { Time = time; Engine.Tick(); }
        public void StartActions() { Start(); Tick(0); Tick(500); Check(Engine.Phase == TrainingPhase.Playing, "start checkpoint was not confirmed"); Tick(500); }
        public void FinishActions() { StartActions(); Tick(550); Check(Engine.Phase == TrainingPhase.WaitingForResult, "actions did not reach result check"); }
        public void ConfirmResult() { Frames.Current = After; Tick(1000); Tick(1500); }
        public void Dispose() { Engine.Stop(); Before.Dispose(); After.Dispose(); Third.Dispose(); Unknown.Dispose(); }
    }
    static int passed;
    static Bitmap Pattern(int variant)
    {
        Bitmap bitmap = new Bitmap(48, 32);
        Color[] colors = { Color.Navy, Color.DarkRed, Color.DarkGreen, Color.DarkMagenta };
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(colors[variant]);
            for (int y = 0; y < 32; y += 4)
                for (int x = 0; x < 48; x += 4)
                    if (((x / 4 + y / 4) & 1) == 0) graphics.FillRectangle(Brushes.White, x, y, 4, 4);
        }
        return bitmap;
    }
    static TrainingStage Stage(string name, Bitmap before, Bitmap after, string input)
    {
        return new TrainingStage { Name = name, TimeoutSeconds = 5,
            Before = TrainingImages.CreateCheckpoint(before, new Rectangle(0, 0, before.Width, before.Height), 92),
            After = TrainingImages.CreateCheckpoint(after, new Rectangle(0, 0, after.Width, after.Height), 92),
            Actions = new List<MacroStep> { Step(input, true, 0), Step(input, false, 50) } };
    }
    static MacroStep Step(string input, bool down, int delay) { return new MacroStep { Input = input, IsDown = down, DelayMs = delay }; }
    static Bitmap SideBySide(Bitmap left, Bitmap right)
    {
        Bitmap bitmap = new Bitmap(left.Width + right.Width, left.Height);
        using (Graphics graphics = Graphics.FromImage(bitmap)) { graphics.DrawImageUnscaled(left, 0, 0); graphics.DrawImageUnscaled(right, left.Width, 0); }
        return bitmap;
    }
    static void SplitCheckpoints(Rig rig, Bitmap start, Bitmap result)
    {
        rig.Module.Stages[0].Before = TrainingImages.CreateCheckpoint(start, new Rectangle(0, 0, 48, 32), 92);
        rig.Module.Stages[0].After = TrainingImages.CreateCheckpoint(result, new Rectangle(48, 0, 48, 32), 92);
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Throws(Action action) { bool threw = false; try { action(); } catch (ArgumentException) { threw = true; } Check(threw, "expected validation rejection"); }
    static bool Disposed(Bitmap bitmap) { try { bitmap.GetPixel(0, 0); return false; } catch (ArgumentException) { return true; } }
    static void Run(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }

    public static int Main()
    {
        try
        {
            Run("Training requires two separately sampled start matches before any input", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Tick(0); rig.Tick(0); rig.Tick(499);
                    Check(rig.Frames.Captures == 1 && rig.Engine.TotalActions == 0 && rig.Input.Events.Count == 0, "sampling or input began too early");
                    rig.Tick(500); Check(rig.Frames.Captures == 2 && rig.Engine.Phase == TrainingPhase.Playing && rig.Engine.TotalActions == 0, "two-frame authorization differs");
                    rig.Tick(500); Check(rig.Input.Held.Contains("Space") && rig.Engine.TotalActions == 1, "confirmed segment did not start");
                }
            });
            Run("An intervening mismatch resets start-screen stability", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Tick(0); rig.Frames.Current = rig.Unknown; rig.Tick(500);
                    rig.Frames.Current = rig.Before; rig.Tick(1000);
                    Check(rig.Engine.Phase == TrainingPhase.WaitingForStart && rig.Engine.TotalActions == 0, "nonconsecutive matches authorized input");
                    rig.Tick(1500); Check(rig.Engine.Phase == TrainingPhase.Playing, "fresh stable pair did not authorize");
                }
            });
            Run("A result already visible on the start screen prevents recorded input", delegate {
                using (Rig rig = new Rig()) using (Bitmap start = SideBySide(rig.Before, rig.Unknown)) using (Bitmap result = SideBySide(rig.Before, rig.After)) {
                    SplitCheckpoints(rig, start, result); rig.Frames.Current = result; rig.Start(); rig.Tick(0);
                    Check(!rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.TotalActions == 0 && rig.Engine.Status.Contains("both match"), "already-visible result authorized actions");
                }
            });
            Run("A result appearing before the stable start pair also prevents input", delegate {
                using (Rig rig = new Rig()) using (Bitmap start = SideBySide(rig.Before, rig.Unknown)) using (Bitmap result = SideBySide(rig.Before, rig.After)) {
                    SplitCheckpoints(rig, start, result); rig.Frames.Current = start; rig.Start(); rig.Tick(0);
                    Check(rig.Engine.Phase == TrainingPhase.WaitingForStart && rig.Engine.IsArmed, "distinct initial state was rejected");
                    rig.Frames.Current = result; rig.Tick(500);
                    Check(!rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && rig.Engine.Phase == TrainingPhase.NeedsAttention, "late visible result escaped transition validation");
                }
            });
            Run("Accepted inputs do not count as verified quest completion", delegate {
                using (Rig rig = new Rig()) {
                    rig.FinishActions(); rig.Tick(1000); rig.Tick(1500);
                    Check(rig.Engine.CompletedStages == 0 && rig.Engine.IsArmed && rig.Engine.TotalActions == 1, "input counters substituted for success");
                    rig.Frames.Current = rig.After; rig.Tick(2000); Check(rig.Engine.CompletedStages == 0, "one result frame was enough");
                    rig.Tick(2500); Check(rig.Engine.CompletedStages == 1 && rig.Engine.Phase == TrainingPhase.Completed && !rig.Engine.IsArmed, "stable result did not complete");
                }
            });
            Run("Multiple taught steps advance only after their own verified result", delegate {
                using (Rig rig = new Rig()) {
                    rig.Module.Stages.Add(Stage("Open next menu", rig.After, rig.Third, "Enter"));
                    rig.FinishActions(); rig.ConfirmResult();
                    Check(rig.Engine.CompletedStages == 1 && rig.Engine.CurrentStageIndex == 1 && rig.Engine.TotalActions == 1, "first completion did not gate the second step");
                    int captures = rig.Frames.Captures; rig.Tick(1500); Check(rig.Frames.Captures == captures, "next step reused an immediate extra capture");
                    rig.Tick(2000); rig.Tick(2500); rig.Tick(2500); rig.Tick(2550);
                    Check(rig.Engine.TotalActions == 2 && rig.Engine.CompletedStages == 1, "second inputs were not distinguished from second success");
                    rig.Frames.Current = rig.Third; rig.Tick(3000); rig.Tick(3500); rig.Tick(10000);
                    Check(rig.Engine.CompletedStages == 2 && rig.Engine.TotalActions == 2 && rig.Engine.Phase == TrainingPhase.Completed, "task retried or failed to finish once");
                }
            });
            Run("Practice can select a complete step while other steps are unfinished", delegate {
                using (Rig rig = new Rig()) {
                    rig.Module.Stages.Insert(0, new TrainingStage { Name = "Unfinished step" });
                    rig.Engine.Start(new IntPtr(1), rig.Module, 1, true, 0);
                    rig.Tick(0); rig.Tick(500); rig.Tick(500); rig.Tick(550); rig.ConfirmResult();
                    Check(rig.Engine.CompletedStages == 1 && rig.Engine.CurrentStageIndex == 1 && rig.Engine.Phase == TrainingPhase.Completed, "practice required or ran another draft");
                }
            });
            Run("Running all steps rejects an incomplete task before binding input", delegate {
                using (Rig rig = new Rig()) {
                    rig.Module.Stages.Add(new TrainingStage { Name = "Unfinished step" });
                    Throws(delegate { rig.Start(); });
                    Check(!rig.Engine.IsArmed && rig.Input.BindCount == 0 && rig.Input.Events.Count == 0, "an invalid draft bound or sent input");
                }
            });
            Run("Unknown start screens stop at the active wait limit without input", delegate {
                using (Rig rig = new Rig()) {
                    rig.Frames.Current = rig.Unknown; rig.Start();
                    for (int time = 0; time <= 5000; time += 500) rig.Tick(time);
                    Check(!rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.TotalActions == 0 && rig.Engine.Status.Contains("Start screen"), "unknown screen did not stop");
                }
            });
            Run("Unconfirmed result screens stop without retrying recorded actions", delegate {
                using (Rig rig = new Rig()) {
                    rig.FinishActions(); rig.Tick(5550); rig.Tick(20000);
                    Check(!rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.TotalActions == 1 && rig.Engine.CompletedStages == 0 && rig.Engine.Status.Contains("not be retried"), "unverified actions retried or counted");
                }
            });
            Run("Waiting focus pauses the budget and requires a fresh stable screen pair", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Tick(0); rig.Input.Focus = false; rig.Tick(100); rig.Tick(50000);
                    Check(rig.Engine.IsArmed && rig.Engine.TotalActions == 0, "waiting focus pause ran or exhausted the active budget");
                    rig.Input.Focus = true; rig.Tick(50100);
                    Check(rig.Engine.Phase == TrainingPhase.WaitingForStart, "pre-pause match was retained");
                    rig.Tick(50600); Check(rig.Engine.Phase == TrainingPhase.Playing && rig.Engine.ActiveDuration.TotalMilliseconds == 500, "foreground timing included time away");
                }
            });
            Run("A two-minute continuous focus absence ends waiting", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Input.Focus = false; rig.Tick(0); rig.Tick(120000);
                    Check(!rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.TotalActions == 0, "unfocused task waited indefinitely");
                }
            });
            Run("Focus loss during a recorded hold releases inputs and requires review", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); rig.Input.Focus = false; rig.Tick(510);
                    Check(!rig.Engine.IsArmed && rig.Input.Held.Count == 0 && rig.Engine.Phase == TrainingPhase.NeedsAttention, "held input survived focus loss");
                    rig.Input.Focus = true; rig.Tick(1500); Check(rig.Engine.TotalActions == 1, "interrupted segment restarted automatically");
                }
            });
            Run("Focus loss after checkpoint authorization still prevents the first action", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Tick(0); rig.Tick(500); rig.Input.Focus = false; rig.Tick(500);
                    Check(!rig.Engine.IsArmed && rig.Engine.TotalActions == 0, "stale authorization sent input after focus changed");
                }
            });
            Run("Physical-input readiness can reject the first recorded action", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Tick(0); rig.Tick(500); rig.Input.Ready = false; rig.Tick(500);
                    Check(!rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && rig.Engine.Status.Contains("interrupted"), "physical modifiers did not stop input");
                }
            });
            Run("Physical interruption while holding releases rather than replaying", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); rig.Input.Ready = false; rig.Tick(510); rig.Input.Ready = true; rig.Tick(1500);
                    Check(rig.Input.Held.Count == 0 && !rig.Engine.IsArmed && rig.Engine.TotalActions == 1, "physical interruption retained or repeated a hold");
                }
            });
            Run("Known dimension changes stop before another image or input", delegate {
                using (Rig rig = new Rig()) using (Bitmap resized = new Bitmap(64, 32)) {
                    rig.Start(); rig.Tick(0); rig.Frames.Current = resized; rig.Tick(500);
                    Check(!rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && rig.Frames.Captures == 1 && rig.Engine.Status.Contains("size changed"), "changed geometry was used");
                }
            });
            Run("Dimension changes between checkpoints release an in-progress hold", delegate {
                using (Rig rig = new Rig()) using (Bitmap resized = new Bitmap(64, 32)) {
                    rig.StartActions(); rig.Frames.Current = resized; rig.Tick(510);
                    Check(!rig.Engine.IsArmed && rig.Input.Held.Count == 0 && rig.Engine.TotalActions == 1, "resized window retained recorded actions");
                }
            });
            Run("Frame dimensions are checked even without a geometry helper", delegate {
                using (Rig rig = new Rig()) using (Bitmap resized = new Bitmap(64, 32)) {
                    rig.Engine = new TrainingEngine(rig.Input, new CaptureOnly(rig.Frames), delegate { return rig.Time; });
                    rig.Frames.Current = resized; rig.Start(); rig.Tick(0);
                    Check(!rig.Engine.IsArmed && rig.Engine.Status.Contains("size changed"), "oversized capture bypassed frame validation");
                }
            });
            Run("Ordinary capture failures wait within budget and reset stable matches", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Tick(0); rig.Frames.Available = false; rig.Tick(500);
                    Check(rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && Disposed(rig.Frames.LastIssued), "capture failure ran input or leaked its bitmap");
                    rig.Frames.Available = true; rig.Tick(1000); Check(rig.Engine.Phase == TrainingPhase.WaitingForStart, "capture failure kept an old match");
                    rig.Tick(1500); Check(rig.Engine.Phase == TrainingPhase.Playing, "recovered capture did not authorize after a new pair");
                }
            });
            Run("Persistent capture failures reach the checkpoint timeout", delegate {
                using (Rig rig = new Rig()) {
                    rig.Frames.Available = false; rig.Start(); rig.Tick(0); rig.Tick(5000);
                    Check(!rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && rig.Engine.Phase == TrainingPhase.NeedsAttention, "capture failure waited forever");
                }
            });
            Run("Capture exceptions stop and dispose an already-returned frame", delegate {
                using (Rig rig = new Rig()) {
                    rig.Frames.Fail = true; rig.Start(); rig.Tick(0);
                    Check(!rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && Disposed(rig.Frames.LastIssued), "capture exception did not fail closed");
                }
            });
            Run("Focus changes inside capture discard that observation", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Frames.Capturing = delegate { rig.Input.Focus = false; }; rig.Tick(0);
                    Check(rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && Disposed(rig.Frames.LastIssued), "racing capture was trusted");
                    rig.Frames.Capturing = null; rig.Input.Focus = true; rig.Tick(500);
                    Check(rig.Engine.Phase == TrainingPhase.WaitingForStart, "discarded frame remained stable");
                    rig.Tick(1000); Check(rig.Engine.Phase == TrainingPhase.Playing, "fresh observations failed after focus race");
                }
            });
            Run("A rejected press stops without claiming input or success", delegate {
                using (Rig rig = new Rig()) {
                    rig.Input.Accept = false; rig.StartActions();
                    Check(!rig.Engine.IsArmed && rig.Engine.TotalActions == 0 && rig.Engine.CompletedStages == 0 && rig.Input.Held.Count == 0, "rejected press counted or continued");
                }
            });
            Run("Press exceptions release any partially held input", delegate {
                using (Rig rig = new Rig()) {
                    rig.Input.FailPress = true; rig.StartActions();
                    Check(!rig.Engine.IsArmed && rig.Input.Held.Count == 0 && rig.Engine.Phase == TrainingPhase.NeedsAttention, "press exception left an owned hold");
                }
            });
            Run("The running task is detached from edits to its source module", delegate {
                using (Rig rig = new Rig()) {
                    rig.Start(); rig.Module.Stages[0].Actions[0].Input = "V"; rig.Module.Stages[0].Before.PngBase64 = "invalid"; rig.Module.Stages.Clear();
                    rig.Tick(0); rig.Tick(500); rig.Tick(500);
                    Check(rig.Input.Held.Contains("Space") && !rig.Input.Held.Contains("V"), "source edits changed the running snapshot");
                }
            });
            Run("Explicit Stop releases a hold and leaves subsequent ticks inert", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); rig.Engine.Stop(); rig.Tick(10000);
                    Check(rig.Input.Held.Count == 0 && !rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.Stopped && rig.Engine.TotalActions == 1, "Stop retained a hold or scheduled actions");
                }
            });
            Run("Recorded chords retain order and their explicit hold duration", delegate {
                using (Rig rig = new Rig()) {
                    rig.Module.Stages[0].Actions = new List<MacroStep> { Step("Ctrl", true, 0), Step("Space", true, 0), Step("Space", false, 60), Step("Ctrl", false, 0) };
                    rig.StartActions(); Check(rig.Input.Held.SetEquals(new[] { "Ctrl" }), "chord did not begin with modifier");
                    rig.Tick(500); Check(rig.Input.Held.Count == 1, "two presses escaped the minimum gap");
                    rig.Tick(520); rig.Tick(579); Check(rig.Input.Held.SetEquals(new[] { "Ctrl", "Space" }), "chord hold shortened");
                    rig.Tick(580); Check(rig.Input.Held.Count == 0 && String.Join(",", rig.Input.Events.ToArray()) == "down:Ctrl,down:Space,up:Space,up:Ctrl" && rig.Engine.Phase == TrainingPhase.WaitingForResult, "chord releases or result state differ");
                }
            });
            Run("Delayed UI ticks preserve following waits without catch-up bursts", delegate {
                using (Rig rig = new Rig()) {
                    rig.Module.Stages[0].Actions = new List<MacroStep> { Step("A", true, 0), Step("A", false, 40), Step("B", true, 100), Step("B", false, 40) };
                    rig.StartActions(); rig.Tick(2000); Check(rig.Engine.TotalActions == 1 && rig.Input.Held.Count == 0, "late tick caught up the next press");
                    rig.Tick(2099); Check(rig.Engine.TotalActions == 1, "following wait was shortened");
                    rig.Tick(2100); Check(rig.Input.Held.Contains("B") && rig.Engine.TotalActions == 2, "delayed next press missing");
                    rig.Tick(2140); Check(rig.Engine.Phase == TrainingPhase.WaitingForResult && rig.Input.Held.Count == 0, "final held input did not release normally");
                }
            });
            Run("Unavailable live geometry during actions stops with released input", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); rig.Frames.GeometryAvailable = false; rig.Tick(510);
                    Check(!rig.Engine.IsArmed && rig.Input.Held.Count == 0 && rig.Engine.Status.Contains("bounds unavailable"), "unverified geometry continued playback");
                }
            });
            Run("Starting an invalid task stops and releases an earlier session", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); Throws(delegate { rig.Engine.Start(IntPtr.Zero, rig.Module, 0, false, 0); });
                    Check(!rig.Engine.IsArmed && rig.Input.Held.Count == 0 && rig.Engine.Phase == TrainingPhase.Stopped, "invalid replacement retained the old session");
                }
            });
            Run("Supported inputs are normalized in the detached execution snapshot", delegate {
                using (Rig rig = new Rig()) {
                    rig.Module.Stages[0].Actions[0].Input = "space"; rig.Module.Stages[0].Actions[1].Input = "SPACE";
                    rig.StartActions(); Check(rig.Input.Held.Contains("Space") && rig.Module.Stages[0].Actions[0].Input == "space", "normalization changed caller data or missed canonical key");
                }
            });
            Run("Countdown prevents captures and presses until its deadline", delegate {
                using (Rig rig = new Rig()) {
                    rig.Engine.Start(new IntPtr(1), rig.Module, 0, false, 3000); rig.Tick(2999);
                    Check(rig.Frames.Captures == 0 && rig.Engine.TotalActions == 0 && rig.Engine.Phase == TrainingPhase.Countdown, "countdown observed or acted early");
                    rig.Tick(3000); rig.Tick(3500); Check(rig.Engine.Phase == TrainingPhase.Playing && rig.Frames.Captures == 2, "deadline did not begin screen checking");
                }
            });
            Run("Binding failure leaves the task stopped for review", delegate {
                using (Rig rig = new Rig()) {
                    rig.Input.FailBind = true; bool threw = false;
                    try { rig.Start(); } catch (InvalidOperationException) { threw = true; }
                    Check(threw && !rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.TotalActions == 0, "bind error armed a task");
                }
            });
            Run("Release errors remain visible and never leave an armed task", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); rig.Input.FailRelease = true; rig.Engine.Stop();
                    Check(!rig.Engine.IsArmed && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.Status.Contains("release failed"), "release failure was reported as success");
                    rig.Input.FailRelease = false;
                }
            });
            Run("Activity log snapshots cannot mutate engine history", delegate {
                using (Rig rig = new Rig()) {
                    rig.FinishActions(); rig.ConfirmResult(); int count = rig.Engine.Log.Count;
                    rig.Engine.Log.Clear(); Check(count > 3 && rig.Engine.Log.Count == count && rig.Engine.Log.Exists(delegate(string line) { return line.Contains("Verified result"); }), "history was mutable or omitted verification");
                }
            });
            Run("An excessively delayed action tick releases inputs for review", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); rig.Tick(20000);
                    Check(!rig.Engine.IsArmed && rig.Input.Held.Count == 0 && rig.Engine.Phase == TrainingPhase.NeedsAttention && rig.Engine.Status.Contains("timed out") && rig.Engine.CompletedStages == 0, "stalled playback claimed success or retained input");
                }
            });
            Run("Activity history remains bounded across repeated stop requests", delegate {
                using (Rig rig = new Rig()) {
                    for (int index = 0; index < 150; index++) rig.Engine.Stop();
                    Check(rig.Engine.Log.Count == 100 && rig.Engine.TotalActions == 0 && rig.Input.Held.Count == 0, "history grew beyond its bound");
                }
            });
            Run("Replacing a stopped draft can clear all prior execution history without input calls", delegate {
                using (Rig rig = new Rig()) {
                    rig.FinishActions(); rig.ConfirmResult();
                    Check(rig.Engine.CompletedStages == 1 && rig.Engine.TotalActions == 1 && rig.Engine.Log.Count > 0, "fixture did not produce history");
                    int events = rig.Input.Events.Count, captures = rig.Frames.Captures, binds = rig.Input.BindCount;
                    rig.Engine.ResetHistory();
                    Check(!rig.Engine.IsArmed && !rig.Engine.IsSending && rig.Engine.Phase == TrainingPhase.Stopped && rig.Engine.Status == "Stopped" && rig.Engine.CompletedStages == 0 && rig.Engine.TotalActions == 0 && rig.Engine.ActiveDuration == TimeSpan.Zero && rig.Engine.LastSimilarityPercent == 0 && rig.Engine.CurrentStageIndex == 0 && rig.Engine.Log.Count == 0, "old task history survived reset");
                    Check(rig.Input.Events.Count == events && rig.Frames.Captures == captures && rig.Input.BindCount == binds, "history reset touched input or capture");
                }
            });
            Run("Resetting history while armed rejects without changing the running task", delegate {
                using (Rig rig = new Rig()) {
                    rig.StartActions(); int events = rig.Input.Events.Count, captures = rig.Frames.Captures, logs = rig.Engine.Log.Count; bool rejected = false;
                    try { rig.Engine.ResetHistory(); } catch (InvalidOperationException) { rejected = true; }
                    Check(rejected && rig.Engine.IsArmed && rig.Engine.IsSending && rig.Engine.Phase == TrainingPhase.Playing && rig.Engine.TotalActions == 1 && rig.Input.Held.Contains("Space") && rig.Engine.Log.Count == logs && rig.Input.Events.Count == events && rig.Frames.Captures == captures, "armed reset changed playback or performed calls");
                    rig.Tick(550); Check(rig.Engine.Phase == TrainingPhase.WaitingForResult && rig.Input.Held.Count == 0, "rejected reset changed pending releases");
                }
            });
            Console.WriteLine(passed + " training engine checks passed. No OS input sent.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
