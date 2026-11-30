using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace FarmMacro
{
    public interface ITrainingFrameSource
    {
        // The caller owns a returned frame, including one returned on failure.
        bool TryCapture(IntPtr target, out Bitmap frame, out string reason);
    }

    // Native capture implements this cheap bounds check so a resized window
    // cannot receive a recorded coordinate between image observations.
    public interface ITrainingTargetSize
    {
        bool TryGetClientSize(IntPtr target, out Size size, out string reason);
    }

    public enum TrainingPhase
    {
        Stopped, Countdown, WaitingForStart, Playing, WaitingForResult, Completed, NeedsAttention
    }

    // A one-pass, UI-thread state machine. Image checkpoints authorize a single
    // recorded segment; only a verified result authorizes advancing the task.
    public sealed class TrainingEngine
    {
        const int ObservationIntervalMs = 500;
        const int LostFocusLimitMs = 120000;
        readonly IInputBackend backend;
        readonly ITrainingFrameSource frames;
        readonly Func<long> clock;
        readonly List<string> log = new List<string>();
        TrainingModule module;
        IntPtr target;
        int lastStageIndex;
        int stableMatches;
        int actionIndex;
        long readyAt;
        long nextCaptureAt;
        long previousTick;
        long activeMs;
        long waitingMs;
        long focusLostAt = -1;
        long nextActionAt;
        long nextPressAt;
        long playingMs;
        long playingBudgetMs;
        bool previousWasActive;

        public TrainingEngine(IInputBackend backend, ITrainingFrameSource frames)
            : this(backend, frames, CreateClock()) { }

        public TrainingEngine(IInputBackend backend, ITrainingFrameSource frames, Func<long> clockMs)
        {
            if (backend == null || frames == null || clockMs == null) throw new ArgumentNullException();
            this.backend = backend; this.frames = frames; clock = clockMs;
            Phase = TrainingPhase.Stopped; Status = "Stopped";
        }

        static Func<long> CreateClock()
        {
            Stopwatch watch = Stopwatch.StartNew();
            return delegate { return watch.ElapsedMilliseconds; };
        }

        public bool IsArmed { get; private set; }
        public bool IsSending { get; private set; }
        public string Status { get; private set; }
        public TrainingPhase Phase { get; private set; }
        public long TotalActions { get; private set; }
        public TimeSpan ActiveDuration { get { return TimeSpan.FromMilliseconds(activeMs); } }
        public int CurrentStageIndex { get; private set; }
        public int CompletedStages { get; private set; }
        public double LastSimilarityPercent { get; private set; }
        public List<string> Log { get { return new List<string>(log); } }

        public void Start(IntPtr targetWindow, TrainingModule source, int startIndex, bool singleStage, int countdownMs)
        {
            Stop();
            if (Phase == TrainingPhase.NeedsAttention) throw new InvalidOperationException(Status);
            if (targetWindow == IntPtr.Zero) throw new ArgumentException("Choose a target window.");
            if (source == null) throw new ArgumentNullException("source");
            if (countdownMs < 0 || countdownMs > 30000) throw new ArgumentException("Start delay must be 0 to 30 seconds.");
            TrainingModule snapshot = source.Clone();
            snapshot.ValidateDraft();
            if (startIndex < 0 || startIndex >= snapshot.Stages.Count) throw new ArgumentException("Choose a taught step to start.");
            int last = singleStage ? startIndex : snapshot.Stages.Count - 1;
            // Practice can target one complete step while other saved steps
            // are still drafts. Validation never silently skips a draft.
            TrainingModule selected = snapshot.Clone();
            selected.Stages = new List<TrainingStage>();
            for (int index = startIndex; index <= last; index++) selected.Stages.Add(snapshot.Stages[index].Clone());
            selected.ValidateRunnable();
            for (int index = startIndex; index <= last; index++)
                foreach (MacroStep action in snapshot.Stages[index].Actions) action.Input = NativeInput.NormalizeInput(action.Input);

            try
            {
                backend.BindTarget(targetWindow);
                backend.ReleaseAll();
                module = snapshot; target = targetWindow;
                CurrentStageIndex = startIndex; lastStageIndex = last;
                CompletedStages = 0; TotalActions = 0; activeMs = 0;
                stableMatches = 0; actionIndex = 0; waitingMs = 0; playingMs = 0;
                LastSimilarityPercent = 0; focusLostAt = -1; previousWasActive = false;
                long now = clock(); previousTick = now; readyAt = now + countdownMs;
                nextCaptureAt = readyAt; nextActionAt = readyAt; nextPressAt = readyAt;
                log.Clear(); IsArmed = true; IsSending = false;
                SetPhase(countdownMs > 0 ? TrainingPhase.Countdown : TrainingPhase.WaitingForStart,
                    countdownMs > 0 ? "Starting in " + ((countdownMs + 999) / 1000) + "s" : "Checking the taught start screen");
            }
            catch (Exception error)
            {
                Halt(TrainingPhase.NeedsAttention, "Could not start taught task: " + error.Message);
                throw;
            }
        }

        public void Stop() { Halt(TrainingPhase.Stopped, "Stopped - all held inputs released"); }

        public void ResetHistory()
        {
            if (IsArmed) throw new InvalidOperationException("Stop the taught task before resetting its history.");
            module = null; target = IntPtr.Zero;
            TotalActions = 0; activeMs = 0; CompletedStages = 0; CurrentStageIndex = 0;
            LastSimilarityPercent = 0; lastStageIndex = 0; actionIndex = 0; stableMatches = 0;
            readyAt = nextCaptureAt = previousTick = waitingMs = nextActionAt = nextPressAt = playingMs = playingBudgetMs = 0;
            previousWasActive = false; focusLostAt = -1; IsSending = false;
            Phase = TrainingPhase.Stopped; Status = "Stopped"; log.Clear();
        }

        public void Tick()
        {
            if (!IsArmed) return;
            try { TickCore(); }
            catch (Exception error) { Halt(TrainingPhase.NeedsAttention, "Task needs attention: " + error.Message); }
        }

        void TickCore()
        {
            long now = clock();
            long delta = Math.Max(0, now - previousTick); previousTick = now;
            if (now < readyAt)
            {
                Status = "Starting in " + ((readyAt - now + 999) / 1000) + "s";
                previousWasActive = false;
                return;
            }
            if (Phase == TrainingPhase.Countdown)
                SetPhase(TrainingPhase.WaitingForStart, "Checking the taught start screen");
            if (!backend.IsTargetForeground(target)) { PauseForFocus(now); return; }
            if (focusLostAt >= 0)
            {
                focusLostAt = -1; stableMatches = 0;
                AddLog("Target focus restored; checking the screen again.");
            }
            long activeDelta = previousWasActive ? delta : 0;
            activeMs += activeDelta; previousWasActive = true;
            if (Phase == TrainingPhase.Playing)
            {
                playingMs += activeDelta;
                if (playingMs > playingBudgetMs) { Halt(TrainingPhase.NeedsAttention, "Recorded actions timed out. Review the game before restarting this step."); return; }
                PlayTick(now); return;
            }
            if (Phase == TrainingPhase.WaitingForStart || Phase == TrainingPhase.WaitingForResult)
            {
                waitingMs += activeDelta;
                TrainingStage stage = module.Stages[CurrentStageIndex];
                if (waitingMs >= stage.TimeoutSeconds * 1000L)
                {
                    Halt(TrainingPhase.NeedsAttention, Phase == TrainingPhase.WaitingForStart
                        ? "Start screen was not confirmed for " + stage.Name + ". Review the game and teach or select the matching step."
                        : "Result was not confirmed for " + stage.Name + ". Review the game; actions will not be retried automatically.");
                    return;
                }
                if (now >= nextCaptureAt) Observe(now);
            }
        }

        void PauseForFocus(long now)
        {
            if (Phase == TrainingPhase.Playing)
            {
                Halt(TrainingPhase.NeedsAttention, "Target focus changed during actions. Inputs were released; review the game before restarting this step.");
                return;
            }
            previousWasActive = false; IsSending = false; stableMatches = 0;
            if (focusLostAt < 0)
            {
                focusLostAt = now; backend.ReleaseAll();
                AddLog("Paused - focus the selected target to check its screen.");
            }
            if (now - focusLostAt >= LostFocusLimitMs)
            {
                Halt(TrainingPhase.NeedsAttention, "Target stayed unfocused for two minutes. Review it before restarting the task.");
                return;
            }
            Status = "Paused - focus the selected target to check its screen";
        }

        void Observe(long now)
        {
            nextCaptureAt = now + ObservationIntervalMs;
            Bitmap frame = null;
            try
            {
                string reason;
                TrainingStage stage = module.Stages[CurrentStageIndex];
                TrainingCheckpoint checkpoint = Phase == TrainingPhase.WaitingForStart ? stage.Before : stage.After;
                ITrainingTargetSize geometry = frames as ITrainingTargetSize;
                Size size;
                if (geometry != null && geometry.TryGetClientSize(target, out size, out reason) &&
                    (size.Width != checkpoint.ClientWidth || size.Height != checkpoint.ClientHeight))
                {
                    Halt(TrainingPhase.NeedsAttention, "The target size changed. Restore its taught size or capture new checkpoints before running.");
                    return;
                }
                bool captured = frames.TryCapture(target, out frame, out reason);
                if (!backend.IsTargetForeground(target)) { PauseForFocus(now); return; }
                if (!captured || frame == null)
                {
                    stableMatches = 0;
                    Status = "Waiting for screen capture: " + (String.IsNullOrWhiteSpace(reason) ? "keep the selected window visible" : reason);
                    return;
                }
                if (frame.Width != checkpoint.ClientWidth || frame.Height != checkpoint.ClientHeight)
                {
                    Halt(TrainingPhase.NeedsAttention, "The target size changed. Restore its taught size or capture new checkpoints before running.");
                    return;
                }
                TrainingMatchResult result = TrainingImages.Match(frame, checkpoint);
                if (result == null) throw new InvalidOperationException("Screen comparison returned no result.");
                LastSimilarityPercent = result.SimilarityPercent;
                if (Phase == TrainingPhase.WaitingForStart && result.IsMatch && TrainingImages.Match(frame, stage.After).IsMatch)
                {
                    Halt(TrainingPhase.NeedsAttention, "Start and result both match. Teach a distinct result before running this step.");
                    return;
                }
                stableMatches = result.IsMatch ? stableMatches + 1 : 0;
                string check = Phase == TrainingPhase.WaitingForStart ? "start" : "result";
                Status = "Step " + (CurrentStageIndex + 1) + " - checking " + check + ": " + LastSimilarityPercent.ToString("0.0") + "% (" + stableMatches + "/2)";
                if (stableMatches < 2) return;
                stableMatches = 0;
                if (Phase == TrainingPhase.WaitingForStart) BeginActions(now);
                else FinishStage();
            }
            finally { if (frame != null) frame.Dispose(); }
        }

        bool HasTaughtSize(TrainingCheckpoint checkpoint)
        {
            ITrainingTargetSize geometry = frames as ITrainingTargetSize;
            if (geometry == null) return true;
            Size size; string reason;
            if (!geometry.TryGetClientSize(target, out size, out reason))
            {
                Halt(TrainingPhase.NeedsAttention, "Target bounds unavailable: " + (String.IsNullOrWhiteSpace(reason) ? "review the selected window" : reason));
                return false;
            }
            if (size.Width == checkpoint.ClientWidth && size.Height == checkpoint.ClientHeight) return true;
            Halt(TrainingPhase.NeedsAttention, "The target size changed. Inputs were released; restore its taught size before restarting.");
            return false;
        }

        void BeginActions(long now)
        {
            TrainingStage stage = module.Stages[CurrentStageIndex];
            actionIndex = 0; playingMs = 0; waitingMs = 0;
            playingBudgetMs = 15000;
            foreach (MacroStep step in stage.Actions) playingBudgetMs += step.DelayMs + (step.IsDown ? 20 : 0);
            nextActionAt = now + stage.Actions[0].DelayMs; nextPressAt = now;
            IsSending = true;
            SetPhase(TrainingPhase.Playing, "Start confirmed - playing " + stage.Name);
        }

        void PlayTick(long now)
        {
            TrainingStage stage = module.Stages[CurrentStageIndex];
            if (!HasTaughtSize(stage.Before)) return;
            Status = "Step " + (CurrentStageIndex + 1) + " - playing event " + (actionIndex + 1) + "/" + stage.Actions.Count + ": " + stage.Name;
            IInputReadiness readiness = backend as IInputReadiness;
            // Check unexpected physical modifiers even while waiting for the
            // next recorded release. An interrupted segment is never replayed.
            string waitReason;
            MacroStep pending = stage.Actions[actionIndex];
            MacroAction probe = Action(pending);
            if (readiness != null && !readiness.CanSend(probe, out waitReason))
            {
                Halt(TrainingPhase.NeedsAttention, "Recorded actions interrupted: " + waitReason + ". Review the game before restarting this step.");
                return;
            }
            bool pressedThisTick = false;
            while (IsArmed && Phase == TrainingPhase.Playing && now >= nextActionAt)
            {
                MacroStep step = stage.Actions[actionIndex];
                if (!backend.IsTargetForeground(target)) { PauseForFocus(now); return; }
                if (step.IsDown)
                {
                    if (pressedThisTick || now < nextPressAt) return;
                    if (!HasTaughtSize(stage.Before)) return;
                    MacroAction action = Action(step);
                    if (readiness != null && !readiness.CanSend(action, out waitReason))
                    {
                        Halt(TrainingPhase.NeedsAttention, "Recorded actions interrupted: " + waitReason + ". Review the game before restarting this step.");
                        return;
                    }
                    if (!backend.Press(target, action))
                    {
                        Halt(TrainingPhase.NeedsAttention, "Recorded input was not accepted safely. Review the game before restarting this step.");
                        return;
                    }
                    TotalActions++; pressedThisTick = true; nextPressAt = now + 20;
                }
                else backend.Release(step.Input);
                actionIndex++;
                if (actionIndex == stage.Actions.Count)
                {
                    backend.ReleaseAll(); IsSending = false; waitingMs = 0;
                    SetPhase(TrainingPhase.WaitingForResult, "Actions finished - checking the result for " + stage.Name);
                    return;
                }
                nextActionAt = now + stage.Actions[actionIndex].DelayMs;
            }
        }

        static MacroAction Action(MacroStep step)
        {
            return new MacroAction { Enabled = true, Input = step.Input, IntervalMs = 100, HoldMs = 10, Burst = 1, X = step.X, Y = step.Y };
        }

        void FinishStage()
        {
            TrainingStage stage = module.Stages[CurrentStageIndex];
            CompletedStages++;
            AddLog("Verified result: " + stage.Name + ".");
            if (CurrentStageIndex >= lastStageIndex)
            {
                Halt(TrainingPhase.Completed, "Completed - " + CompletedStages + (CompletedStages == 1 ? " step verified" : " steps verified"));
                return;
            }
            CurrentStageIndex++; waitingMs = 0; LastSimilarityPercent = 0; IsSending = false;
            SetPhase(TrainingPhase.WaitingForStart, "Checking the taught start screen for " + module.Stages[CurrentStageIndex].Name);
        }

        void SetPhase(TrainingPhase phase, string message)
        {
            Phase = phase; Status = message; AddLog(message);
        }

        void AddLog(string message)
        {
            log.Add(ActiveDuration.ToString(@"hh\:mm\:ss") + "  " + message);
            if (log.Count > 100) log.RemoveAt(0);
        }

        void Halt(TrainingPhase phase, string message)
        {
            IsArmed = false; IsSending = false; previousWasActive = false;
            stableMatches = 0; focusLostAt = -1;
            try { backend.ReleaseAll(); }
            catch (Exception error) { phase = TrainingPhase.NeedsAttention; message += " - release failed: " + error.Message; }
            SetPhase(phase, message);
        }
    }
}
