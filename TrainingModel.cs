using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace FarmMacro
{
    // A taught task is a local, editable draft. Loading one never starts input.
    public sealed class TrainingModule
    {
        public const int MaximumStages = 20;
        public const int MaximumActionsPerStage = 2000;
        public const int MaximumStageDurationMs = 600000;
        public int Version = 1;
        public string Name = "My taught task";
        public string ProcessName;
        public List<TrainingStage> Stages = new List<TrainingStage>();

        public void ValidateDraft()
        {
            if (Version != 1) throw new ArgumentException("Unsupported taught-task version.");
            NormalizeName(Name);
            if (ProcessName != null)
            {
                if (ProcessName.Length > 128) throw new ArgumentException("The target application name is too long.");
                foreach (char character in ProcessName)
                    if (Char.IsControl(character) || character == '/' || character == '\\' || character == ':')
                        throw new ArgumentException("Use an application name, without a folder path.");
            }
            if (Stages == null || Stages.Count > MaximumStages) throw new ArgumentException("Use at most 20 taught steps.");
            foreach (TrainingStage stage in Stages)
            {
                if (stage == null) throw new ArgumentException("Taught steps cannot be empty.");
                NormalizeName(stage.Name);
                if (stage.TimeoutSeconds < 5 || stage.TimeoutSeconds > 600) throw new ArgumentException("A screen wait must be 5 to 600 seconds.");
                if (stage.Before != null) TrainingImages.ValidateCheckpoint(stage.Before);
                if (stage.After != null) TrainingImages.ValidateCheckpoint(stage.After);
                ValidateActions(stage);
            }
        }
        public void ValidateRunnable()
        {
            ValidateDraft();
            if (Stages.Count == 0) throw new ArgumentException("Add a taught step first.");
            int clientWidth = 0, clientHeight = 0;
            foreach (TrainingStage stage in Stages)
            {
                if (stage.Before == null || stage.After == null || stage.Actions.Count == 0)
                    throw new ArgumentException("Finish the start screen, actions and result screen for '" + stage.Name + "'.");
                if (stage.Before.ClientWidth != stage.After.ClientWidth || stage.Before.ClientHeight != stage.After.ClientHeight)
                    throw new ArgumentException("Capture the start and result screens at the same target-window size.");
                if (IdenticalCheckpoint(stage.Before, stage.After))
                    throw new ArgumentException("Choose a distinct result checkpoint for '" + stage.Name + "'.");
                if (clientWidth != 0 && (stage.Before.ClientWidth != clientWidth || stage.Before.ClientHeight != clientHeight))
                    throw new ArgumentException("Capture all steps at the same target-window size.");
                clientWidth = stage.Before.ClientWidth; clientHeight = stage.Before.ClientHeight;
                foreach (MacroStep action in stage.Actions)
                    if (action.X.HasValue && (action.X.Value >= stage.Before.ClientWidth || action.Y.Value >= stage.Before.ClientHeight))
                        throw new ArgumentException("A recorded click is outside the taught target-window size.");
            }
        }
        static bool IdenticalCheckpoint(TrainingCheckpoint before, TrainingCheckpoint after)
        {
            if (before.X != after.X || before.Y != after.Y || before.Width != after.Width || before.Height != after.Height || before.ClientWidth != after.ClientWidth || before.ClientHeight != after.ClientHeight) return false;
            if (String.Equals(before.PngBase64, after.PngBase64, StringComparison.Ordinal)) return true;
            byte[] first = Convert.FromBase64String(before.PngBase64), second = Convert.FromBase64String(after.PngBase64);
            if (first.Length != second.Length) return false;
            for (int index = 0; index < first.Length; index++) if (first[index] != second[index]) return false;
            return true;
        }
        static void ValidateActions(TrainingStage stage)
        {
            if (stage.Actions == null || stage.Actions.Count > MaximumActionsPerStage) throw new ArgumentException("Use at most 2000 recorded events in each taught step.");
            HashSet<string> held = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long elapsed = 0;
            foreach (MacroStep action in stage.Actions)
            {
                if (action == null) throw new ArgumentException("Recorded events cannot be empty.");
                string input = NativeInput.NormalizeInput(action.Input);
                if (input == null) throw new ArgumentException("A recorded event uses an unsupported input.");
                if (action.DelayMs < 0 || action.DelayMs > MaximumStageDurationMs) throw new ArgumentException("Recorded delays must be 0 to 600000 milliseconds.");
                elapsed += action.DelayMs;
                if (elapsed > MaximumStageDurationMs) throw new ArgumentException("Keep each recorded step within 10 minutes.");
                if (action.X.HasValue != action.Y.HasValue || action.X.HasValue &&
                    (!action.IsDown || !NativeInput.IsMouseInput(input) || action.X.Value < 0 || action.Y.Value < 0 || action.X.Value >= 8192 || action.Y.Value >= 8192))
                    throw new ArgumentException("Only mouse-down events can include valid X and Y click coordinates.");
                if (action.IsDown && NativeInput.IsMouseInput(input) && !action.X.HasValue)
                    throw new ArgumentException("Record a fixed click position for every mouse-down event.");
                if (action.IsDown)
                {
                    if (!held.Add(input)) throw new ArgumentException(input + " is pressed twice without a release.");
                }
                else if (!held.Remove(input)) throw new ArgumentException(input + " is released without a preceding press.");
            }
            if (held.Count != 0) throw new ArgumentException("Finish recording so every input has a matching release.");
        }
        internal static string NormalizeName(string value)
        {
            if (value == null) throw new ArgumentException("Enter a name for the taught task and each step.");
            foreach (char character in value)
                if (Char.IsControl(character)) throw new ArgumentException("Names cannot contain control characters.");
            string normalized = value.Trim().Normalize(NormalizationForm.FormC);
            if (normalized.Length < 1 || normalized.Length > 60) throw new ArgumentException("Names must be 1 to 60 characters.");
            return normalized;
        }
        public TrainingModule Clone()
        {
            TrainingModule copy = new TrainingModule { Version = Version, Name = Name, ProcessName = ProcessName, Stages = Stages == null ? null : new List<TrainingStage>() };
            if (Stages != null) foreach (TrainingStage stage in Stages) copy.Stages.Add(stage == null ? null : stage.Clone());
            return copy;
        }
    }

    public sealed class TrainingStage
    {
        public string Name = "New step";
        public TrainingCheckpoint Before;
        public TrainingCheckpoint After;
        public List<MacroStep> Actions = new List<MacroStep>();
        public int TimeoutSeconds = 30;
        public TrainingStage Clone()
        {
            TrainingStage copy = new TrainingStage { Name = Name, Before = Before == null ? null : Before.Clone(), After = After == null ? null : After.Clone(), TimeoutSeconds = TimeoutSeconds, Actions = Actions == null ? null : new List<MacroStep>() };
            if (Actions != null) foreach (MacroStep action in Actions) copy.Actions.Add(action == null ? null : action.Clone());
            return copy;
        }
    }
    public sealed class TrainingCheckpoint
    {
        public int X, Y, Width, Height, ClientWidth, ClientHeight;
        public string PngBase64;
        public int ThresholdPercent = 92;
        public TrainingCheckpoint Clone() { return (TrainingCheckpoint)MemberwiseClone(); }
    }
    public sealed class TrainingMatchResult
    {
        public bool IsMatch;
        public double SimilarityPercent;
        public string Detail;
    }

    // Small templates describe a visible checkpoint, not the semantic meaning
    // of a quest. Keep the crop tight around stable, distinctive text or icons.
    public static class TrainingImages
    {
        public const int MinimumThresholdPercent = 85;
        public const int MaximumThresholdPercent = 99;
        public const int MaxTemplateWidth = 160;
        public const int MaxTemplateHeight = 100;
        public const int MaxPngBytes = 100000;

        public static TrainingCheckpoint CreateCheckpoint(Bitmap frame, Rectangle region, int thresholdPercent)
        {
            if (frame == null) throw new ArgumentNullException("frame");
            TrainingCheckpoint checkpoint = new TrainingCheckpoint { X = region.X, Y = region.Y, Width = region.Width, Height = region.Height, ClientWidth = frame.Width, ClientHeight = frame.Height, ThresholdPercent = thresholdPercent };
            ValidateMetadata(checkpoint);
            Size size = TemplateSize(region.Size);
            using (Bitmap template = Crop(frame, region, size))
            {
                RequireFeatures(template);
                using (MemoryStream stream = new MemoryStream())
                {
                    template.Save(stream, ImageFormat.Png);
                    if (stream.Length > MaxPngBytes) throw new ArgumentException("Choose a smaller checkpoint region.");
                    checkpoint.PngBase64 = Convert.ToBase64String(stream.ToArray());
                }
            }
            return checkpoint;
        }
        static Size TemplateSize(Size region)
        {
            double ratio = Math.Min(1D, Math.Min((double)MaxTemplateWidth / region.Width, (double)MaxTemplateHeight / region.Height));
            return new Size(Math.Max(1, (int)Math.Round(region.Width * ratio)), Math.Max(1, (int)Math.Round(region.Height * ratio)));
        }
        static void ValidateMetadata(TrainingCheckpoint checkpoint)
        {
            if (checkpoint == null) throw new ArgumentNullException("checkpoint");
            if (checkpoint.ClientWidth < 8 || checkpoint.ClientHeight < 8 || checkpoint.ClientWidth > 8192 || checkpoint.ClientHeight > 8192 || (long)checkpoint.ClientWidth * checkpoint.ClientHeight > 20000000)
                throw new ArgumentException("The taught window size is unsupported.");
            if (checkpoint.X < 0 || checkpoint.Y < 0 || checkpoint.Width < 8 || checkpoint.Height < 8 ||
                (long)checkpoint.X + checkpoint.Width > checkpoint.ClientWidth || (long)checkpoint.Y + checkpoint.Height > checkpoint.ClientHeight)
                throw new ArgumentException("Choose a checkpoint region of at least 8 × 8 pixels inside the target.");
            if (checkpoint.ThresholdPercent < MinimumThresholdPercent || checkpoint.ThresholdPercent > MaximumThresholdPercent)
                throw new ArgumentException("Checkpoint matching must be 85 to 99 percent.");
        }
        public static void ValidateCheckpoint(TrainingCheckpoint checkpoint)
        {
            using (Bitmap template = OpenTemplate(checkpoint)) RequireFeatures(template);
        }
        public static Bitmap OpenTemplate(TrainingCheckpoint checkpoint)
        {
            ValidateMetadata(checkpoint);
            if (String.IsNullOrWhiteSpace(checkpoint.PngBase64) || checkpoint.PngBase64.Length > ((MaxPngBytes + 2) / 3) * 4)
                throw new ArgumentException("The checkpoint image is missing or too large.");
            byte[] png;
            try { png = Convert.FromBase64String(checkpoint.PngBase64); }
            catch (FormatException ex) { throw new ArgumentException("The checkpoint image is not valid base64.", ex); }
            if (png.Length > MaxPngBytes || png.Length < 33 || png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71 || png[4] != 13 || png[5] != 10 || png[6] != 26 || png[7] != 10 ||
                ReadUInt32(png, 8) != 13 || png[12] != 73 || png[13] != 72 || png[14] != 68 || png[15] != 82)
                throw new ArgumentException("The checkpoint must contain a bounded PNG image.");
            uint width = ReadUInt32(png, 16), height = ReadUInt32(png, 20);
            Size expected = TemplateSize(new Size(checkpoint.Width, checkpoint.Height));
            if (width != expected.Width || height != expected.Height || width > MaxTemplateWidth || height > MaxTemplateHeight)
                throw new ArgumentException("The checkpoint image dimensions do not match its region.");
            try
            {
                using (MemoryStream stream = new MemoryStream(png, false))
                using (Image image = Image.FromStream(stream, true, true))
                {
                    if (image.Width != expected.Width || image.Height != expected.Height || image.RawFormat.Guid != ImageFormat.Png.Guid)
                        throw new ArgumentException("The checkpoint image dimensions are invalid.");
                    return new Bitmap(image);
                }
            }
            catch (ArgumentException) { throw; }
            catch (Exception ex)
            {
                // GDI+ also reports some malformed, bounded PNGs as an out-of-
                // memory error. Their dimensions were checked above; isolate a
                // bad checkpoint instead of letting it break the library list.
                if (ex is StackOverflowException || ex is AccessViolationException || ex is System.Threading.ThreadAbortException) throw;
                throw new ArgumentException("The checkpoint image could not be read.", ex);
            }
        }
        static uint ReadUInt32(byte[] bytes, int offset)
        {
            return ((uint)bytes[offset] << 24) | ((uint)bytes[offset + 1] << 16) | ((uint)bytes[offset + 2] << 8) | bytes[offset + 3];
        }
        static Bitmap Crop(Bitmap frame, Rectangle region, Size output)
        {
            Bitmap bitmap = new Bitmap(output.Width, output.Height, PixelFormat.Format24bppRgb);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                graphics.CompositingMode = CompositingMode.SourceCopy;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                attributes.SetWrapMode(WrapMode.TileFlipXY);
                graphics.DrawImage(frame, new Rectangle(Point.Empty, output), region.X, region.Y, region.Width, region.Height, GraphicsUnit.Pixel, attributes);
            }
            return bitmap;
        }
        static int Difference(Color a, Color b)
        {
            return Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
        }
        static int EdgeStrength(Bitmap image, int x, int y, Color color)
        {
            int right = x + 1 < image.Width ? Difference(color, image.GetPixel(x + 1, y)) : 0;
            int below = y + 1 < image.Height ? Difference(color, image.GetPixel(x, y + 1)) : 0;
            return Math.Max(right, below);
        }
        static void RequireFeatures(Bitmap image)
        {
            int features = 0;
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    if (EdgeStrength(image, x, y, image.GetPixel(x, y)) >= 24) features++;
            if (features < Math.Max(4, image.Width * image.Height / 500))
                throw new ArgumentException("This region is too plain to recognize. Include stable text or a distinctive icon.");
        }
        public static TrainingMatchResult Match(Bitmap frame, TrainingCheckpoint checkpoint)
        {
            if (frame == null) throw new ArgumentNullException("frame");
            ValidateMetadata(checkpoint);
            if (frame.Width != checkpoint.ClientWidth || frame.Height != checkpoint.ClientHeight)
                return new TrainingMatchResult { Detail = "The target window changed size. Recapture both checkpoints before running.", SimilarityPercent = 0, IsMatch = false };
            using (Bitmap reference = OpenTemplate(checkpoint))
            using (Bitmap current = Crop(frame, new Rectangle(checkpoint.X, checkpoint.Y, checkpoint.Width, checkpoint.Height), reference.Size))
            {
                double error = 0, weightTotal = 0, agreed = 0;
                for (int y = 0; y < reference.Height; y++)
                    for (int x = 0; x < reference.Width; x++)
                    {
                        Color expected = reference.GetPixel(x, y), observed = current.GetPixel(x, y);
                        double weight = EdgeStrength(reference, x, y, expected) >= 24 ? 4 : 1;
                        error += weight * (Math.Abs(expected.R - observed.R) + Math.Abs(expected.G - observed.G) + Math.Abs(expected.B - observed.B));
                        weightTotal += weight;
                        if (Difference(expected, observed) <= 32) agreed += weight;
                    }
                double colorScore = 100D * (1D - error / (weightTotal * 3D * 255D));
                double agreementScore = 100D * agreed / weightTotal;
                double score = Math.Max(0, Math.Min(100, Math.Min(colorScore, agreementScore)));
                bool matches = score >= checkpoint.ThresholdPercent;
                return new TrainingMatchResult { IsMatch = matches, SimilarityPercent = score, Detail = matches ? "Checkpoint matched." : "Waiting for the taught screen." };
            }
        }
    }
}
