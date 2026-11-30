using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using FarmMacro;

static class TrainingModelTests
{
    static int passed;
    static readonly string root = Path.Combine(Path.GetTempPath(), "FlowTrainingTests-" + Guid.NewGuid().ToString("N"));
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Run(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    static bool Rejected(Action action) { try { action(); return false; } catch (ArgumentException) { return true; } }
    static bool InvalidFile(string file) { try { TrainingTransfer.Import(file); return false; } catch (InvalidDataException) { return true; } }
    static string PathForFile() { return Path.Combine(root, Guid.NewGuid().ToString("N") + ".json"); }
    static Bitmap Frame(bool result)
    {
        Bitmap frame = new Bitmap(320, 200);
        using (Graphics graphics = Graphics.FromImage(frame))
        {
            graphics.Clear(Color.FromArgb(19, 30, 47));
            graphics.FillRectangle(result ? Brushes.OrangeRed : Brushes.MintCream, 16, 18, 108, 58);
            graphics.FillRectangle(result ? Brushes.Gold : Brushes.DarkSlateBlue, 28, 27, 35, 38);
            graphics.FillRectangle(result ? Brushes.Purple : Brushes.MediumSeaGreen, 74, 31, 34, 12);
            graphics.FillRectangle(Brushes.Black, 74, 50, 28, 12);
        }
        return frame;
    }
    static TrainingCheckpoint Checkpoint(bool result)
    {
        using (Bitmap frame = Frame(result)) return TrainingImages.CreateCheckpoint(frame, new Rectangle(10, 10, 120, 80), 92);
    }
    static TrainingModule Module(string name)
    {
        return new TrainingModule {
            Name = name, ProcessName = " Game ", Stages = new List<TrainingStage> {
                new TrainingStage { Name = " Claim rewards ", Before = Checkpoint(false), After = Checkpoint(true), Actions = new List<MacroStep> {
                    new MacroStep { Input = " shift ", IsDown = true },
                    new MacroStep { Input = "Left click", IsDown = true, DelayMs = 100, X = 60, Y = 70 },
                    new MacroStep { Input = "Left click", IsDown = false, DelayMs = 40 },
                    new MacroStep { Input = "Shift", IsDown = false }
                }}
            }
        };
    }
    static Dictionary<string, object> Document()
    {
        string path = PathForFile(); TrainingTransfer.Export(Module("Fixture"), path);
        return (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(File.ReadAllText(path));
    }
    static Dictionary<string, object> FirstStage(Dictionary<string, object> document)
    {
        return (Dictionary<string, object>)((object[])document["Stages"])[0];
    }
    static string WriteDocument(Dictionary<string, object> document)
    {
        string path = PathForFile(); File.WriteAllText(path, new JavaScriptSerializer().Serialize(document), new UTF8Encoding(false)); return path;
    }
    static string Encode(Bitmap image)
    {
        using (MemoryStream stream = new MemoryStream()) { image.Save(stream, ImageFormat.Png); return Convert.ToBase64String(stream.ToArray()); }
    }
    [STAThread] static int Main()
    {
        Directory.CreateDirectory(root);
        try
        {
            Run("Checkpoint recognizes its taught screen and rejects a different result screen", delegate {
                TrainingCheckpoint checkpoint = Checkpoint(false);
                using (Bitmap frame = Frame(false)) { TrainingMatchResult match = TrainingImages.Match(frame, checkpoint); Check(match.IsMatch && match.SimilarityPercent >= 99.9, "identical screen did not match"); }
                using (Bitmap frame = Frame(true)) Check(!TrainingImages.Match(frame, checkpoint).IsMatch, "different result was accepted as start");
            });
            Run("Small color variation is tolerated while a changed window size fails with a useful reason", delegate {
                TrainingCheckpoint checkpoint = Checkpoint(false);
                using (Bitmap frame = Frame(false))
                {
                    for (int y = 0; y < frame.Height; y++) for (int x = 0; x < frame.Width; x++) { Color color = frame.GetPixel(x, y); frame.SetPixel(x, y, Color.FromArgb(Math.Min(255, color.R + 3), Math.Min(255, color.G + 3), Math.Min(255, color.B + 3))); }
                    Check(TrainingImages.Match(frame, checkpoint).IsMatch, "minor color variation was rejected");
                }
                using (Bitmap resized = new Bitmap(321, 200)) { TrainingMatchResult match = TrainingImages.Match(resized, checkpoint); Check(!match.IsMatch && match.Detail.IndexOf("size", StringComparison.OrdinalIgnoreCase) >= 0, "resize was not explicit"); }
            });
            Run("Large teaching regions become bounded templates without losing client coordinates", delegate {
                using (Bitmap frame = new Bitmap(1000, 800))
                {
                    using (Graphics graphics = Graphics.FromImage(frame)) { graphics.Clear(Color.Navy); graphics.FillRectangle(Brushes.White, 100, 100, 400, 200); graphics.FillRectangle(Brushes.MintCream, 240, 280, 200, 170); }
                    TrainingCheckpoint checkpoint = TrainingImages.CreateCheckpoint(frame, new Rectangle(40, 60, 700, 500), 94);
                    using (Bitmap template = TrainingImages.OpenTemplate(checkpoint)) Check(template.Width <= 160 && template.Height <= 100 && template.Width > 0 && template.Height > 0, "template bounds differ");
                    Check(checkpoint.X == 40 && checkpoint.Y == 60 && checkpoint.Width == 700 && checkpoint.Height == 500 && checkpoint.ClientWidth == 1000 && checkpoint.ClientHeight == 800, "teaching coordinates changed");
                    Check(TrainingImages.Match(frame, checkpoint).IsMatch, "resized reference could not match original crop");
                }
            });
            Run("Featureless or invalid checkpoint regions are rejected before teaching", delegate {
                using (Bitmap frame = new Bitmap(320, 200))
                {
                    Check(Rejected(delegate { TrainingImages.CreateCheckpoint(frame, new Rectangle(10, 10, 80, 40), 92); }), "plain region accepted");
                    Check(Rejected(delegate { TrainingImages.CreateCheckpoint(frame, new Rectangle(-1, 10, 80, 40), 92); }), "negative crop accepted");
                    Check(Rejected(delegate { TrainingImages.CreateCheckpoint(frame, new Rectangle(300, 180, 80, 40), 92); }), "out of bounds crop accepted");
                    Check(Rejected(delegate { TrainingImages.CreateCheckpoint(frame, new Rectangle(0, 0, 5, 5), 92); }), "tiny crop accepted");
                }
            });
            Run("Malformed PNGs and spoofed dimensions reject without allocating a large image", delegate {
                TrainingCheckpoint checkpoint = Checkpoint(false); checkpoint.PngBase64 = "not base64!";
                Check(Rejected(delegate { TrainingImages.ValidateCheckpoint(checkpoint); }), "bad base64 accepted");
                checkpoint = Checkpoint(false); byte[] png = Convert.FromBase64String(checkpoint.PngBase64); png[16] = 0x7f; png[17] = 0xff; png[18] = 0xff; png[19] = 0xff; checkpoint.PngBase64 = Convert.ToBase64String(png);
                Check(Rejected(delegate { TrainingImages.ValidateCheckpoint(checkpoint); }), "huge IHDR accepted");
                checkpoint = Checkpoint(false); png = Convert.FromBase64String(checkpoint.PngBase64); Array.Resize(ref png, 33); checkpoint.PngBase64 = Convert.ToBase64String(png);
                Check(Rejected(delegate { TrainingImages.ValidateCheckpoint(checkpoint); }), "header-only PNG accepted");
            });
            Run("Decoded featureless images and unsupported thresholds cannot enter saved tasks", delegate {
                TrainingCheckpoint checkpoint = Checkpoint(false);
                using (Bitmap plain = new Bitmap(120, 80)) checkpoint.PngBase64 = Encode(plain);
                Check(Rejected(delegate { TrainingImages.ValidateCheckpoint(checkpoint); }), "plain imported PNG accepted");
                checkpoint = Checkpoint(false); checkpoint.ThresholdPercent = 84;
                Check(Rejected(delegate { TrainingImages.ValidateCheckpoint(checkpoint); }), "overly permissive threshold accepted");
                checkpoint = Checkpoint(false); checkpoint.ThresholdPercent = 100;
                Check(Rejected(delegate { TrainingImages.ValidateCheckpoint(checkpoint); }), "unsupported threshold accepted");
            });
            Run("Incomplete teaching can save as a draft but cannot run", delegate {
                TrainingModule module = new TrainingModule(); module.ValidateDraft(); Check(Rejected(module.ValidateRunnable), "empty task could run");
                module.Stages.Add(new TrainingStage()); module.ValidateDraft(); Check(Rejected(module.ValidateRunnable), "empty step could run");
                module.Stages[0].Before = Checkpoint(false); module.Stages[0].After = Checkpoint(true); module.ValidateDraft(); Check(Rejected(module.ValidateRunnable), "step without actions could run");
                string path = PathForFile(); TrainingTransfer.Export(module, path); Check(TrainingTransfer.Import(path).Stages[0].Actions.Count == 0, "draft did not round-trip");
            });
            Run("Runnable actions require balanced inputs and explicit mouse-down positions", delegate {
                TrainingModule module = Module("Fixture"); module.ValidateRunnable();
                module.Stages[0].Actions.RemoveAt(3); Check(Rejected(module.ValidateDraft), "held modifier could save");
                module = Module("Fixture"); module.Stages[0].Actions[1].X = module.Stages[0].Actions[1].Y = null; Check(Rejected(module.ValidateDraft), "current-cursor click accepted");
                module = Module("Fixture"); module.Stages[0].Actions[0].Input = "F9"; Check(Rejected(module.ValidateDraft), "reserved control key accepted");
                module = Module("Fixture"); module.Stages[0].Actions[0].X = 1; module.Stages[0].Actions[0].Y = 2; Check(Rejected(module.ValidateDraft), "key with click coordinates accepted");
                module = Module("Fixture"); module.Stages[0].Actions[2].X = 1; module.Stages[0].Actions[2].Y = 2; Check(Rejected(module.ValidateDraft), "mouse release with coordinates accepted");
            });
            Run("Runnable steps reject out-of-range clicks and changing taught window dimensions", delegate {
                TrainingModule module = Module("Fixture"); module.Stages[0].Actions[1].X = 320; Check(Rejected(module.ValidateRunnable), "boundary click accepted");
                module = Module("Fixture"); module.Stages[0].After.ClientWidth++; Check(Rejected(module.ValidateRunnable), "before/after window sizes differ");
                module = Module("Fixture"); TrainingStage second = module.Stages[0].Clone(); second.Before.ClientWidth++; second.After.ClientWidth++; module.Stages.Add(second); Check(Rejected(module.ValidateRunnable), "task permits changing client size");
            });
            Run("An identical result checkpoint remains a draft and cannot falsely verify a run", delegate {
                TrainingModule module = Module("Fixture"); module.Stages[0].After = module.Stages[0].Before.Clone();
                module.ValidateDraft(); Check(Rejected(module.ValidateRunnable), "identical checkpoint could run");
                module.Stages[0].After.PngBase64 += "\r\n"; Check(Rejected(module.ValidateRunnable), "base64 whitespace bypassed identical-result check");
                string path = PathForFile(); TrainingTransfer.Export(module, path); Check(TrainingTransfer.Import(path).Stages.Count == 1, "identical draft could not save for correction");
            });
            Run("Task clones detach steps, recorded actions and checkpoint metadata", delegate {
                TrainingModule source = Module("Fixture"), clone = source.Clone();
                source.Stages[0].Actions[1].X = 99; source.Stages[0].Before.X = 11; source.Stages.Add(new TrainingStage());
                Check(clone.Stages.Count == 1 && clone.Stages[0].Actions[1].X == 60 && clone.Stages[0].Before.X == 10, "clone shared mutable state");
            });
            Run("Teaching duration, wait and stage limits reject unusable drafts", delegate {
                TrainingModule module = Module("Fixture"); module.Stages[0].TimeoutSeconds = 4; Check(Rejected(module.ValidateDraft), "short wait accepted");
                module = Module("Fixture"); module.Stages[0].TimeoutSeconds = 601; Check(Rejected(module.ValidateDraft), "unbounded wait accepted");
                module = Module("Fixture"); module.Stages[0].Actions[1].DelayMs = 600000; Check(Rejected(module.ValidateDraft), "long total duration accepted");
                module = new TrainingModule(); for (int i = 0; i < 21; i++) module.Stages.Add(new TrainingStage()); Check(Rejected(module.ValidateDraft), "too many stages accepted");
                module = Module("Fixture"); for (int i = 0; i < 1000; i++) { module.Stages[0].Actions.Add(new MacroStep { Input = "Space", IsDown = true }); module.Stages[0].Actions.Add(new MacroStep { Input = "Space", IsDown = false }); } Check(Rejected(module.ValidateDraft), "too many events accepted");
            });
            Run("Portable tasks preserve images, action ordering and normalized detached names", delegate {
                TrainingModule source = Module("  Café / Daily  "); string path = PathForFile(); TrainingTransfer.Export(source, path);
                TrainingModule loaded = TrainingTransfer.Import(path); loaded.ValidateRunnable();
                Check(loaded.Name == "Café / Daily" && loaded.ProcessName == "Game" && loaded.Stages[0].Name == "Claim rewards" && loaded.Stages[0].Actions[0].Input == "Shift", "normalization differs");
                Check(loaded.Stages[0].Before.PngBase64 == source.Stages[0].Before.PngBase64 && loaded.Stages[0].After.PngBase64 == source.Stages[0].After.PngBase64 && loaded.Stages[0].Actions[1].X == 60 && loaded.Stages[0].Actions[2].DelayMs == 40, "portable contents differ");
                Check(source.Name.StartsWith("  ") && source.ProcessName == " Game " && source.Stages[0].Actions[0].Input == " shift ", "export mutated source");
                source.Stages[0].Actions.Clear(); Check(TrainingTransfer.Import(path).Stages[0].Actions.Count == 4, "portable file remained attached");
            });
            Run("Invalid replacement preserves an existing portable task", delegate {
                string path = PathForFile(); TrainingTransfer.Export(Module("Original"), path); byte[] original = File.ReadAllBytes(path);
                TrainingModule invalid = Module("Invalid"); invalid.Stages[0].Actions.Clear(); invalid.Stages[0].Before.PngBase64 = "bad";
                Check(Rejected(delegate { TrainingTransfer.Export(invalid, path); }), "invalid export succeeded");
                Check(Convert.ToBase64String(File.ReadAllBytes(path)) == Convert.ToBase64String(original), "failed export changed previous file");
            });
            Run("Strict portable validation rejects missing fields, case aliases and coerced values", delegate {
                Dictionary<string, object> document = Document(); document["Version"] = 2; Check(InvalidFile(WriteDocument(document)), "future version accepted");
                document = Document(); document["Version"] = "1"; Check(InvalidFile(WriteDocument(document)), "string version coerced");
                document = Document(); FirstStage(document).Remove("Actions"); Check(InvalidFile(WriteDocument(document)), "missing actions accepted");
                document = Document(); ((Dictionary<string, object>)FirstStage(document)["Before"])["x"] = 10; Check(InvalidFile(WriteDocument(document)), "case alias accepted");
                document = Document(); ((Dictionary<string, object>)FirstStage(document)["Before"])["X"] = true; Check(InvalidFile(WriteDocument(document)), "boolean coordinate coerced");
                document = Document(); ((Dictionary<string, object>)((object[])FirstStage(document)["Actions"])[0])["IsDown"] = "true"; Check(InvalidFile(WriteDocument(document)), "string direction coerced");
                document = Document(); ((Dictionary<string, object>)((object[])FirstStage(document)["Actions"])[0]).Remove("DelayMs"); Check(InvalidFile(WriteDocument(document)), "missing delay accepted");
            });
            Run("Portable file limits and invalid UTF-8 fail before deserialization", delegate {
                string path = PathForFile(); using (FileStream stream = File.Create(path)) stream.SetLength(TrainingTransfer.MaximumBytes + 1L); Check(InvalidFile(path), "oversized task accepted");
                path = PathForFile(); File.WriteAllBytes(path, new byte[] { 0xff, 0xfe, 0xff }); Check(InvalidFile(path), "invalid UTF-8 accepted");
            });
            Run("Named library hashes filenames and keeps loaded copies detached", delegate {
                string folder = Path.Combine(root, "named"); TrainingLibrary library = new TrainingLibrary(folder); TrainingModule source = Module("../Café / Daily"); library.Save(source);
                string[] files = Directory.GetFiles(folder, "*.json"); Check(files.Length == 1 && Path.GetFileNameWithoutExtension(files[0]).Length == 64 && library.ListNames()[0] == "../Café / Daily", "name affected file path");
                TrainingModule loaded = library.Load(source.Name); loaded.Stages[0].Before.X = 11; loaded.Stages[0].Actions[1].X = 88;
                Check(library.Load(source.Name).Stages[0].Before.X == 10 && library.Load(source.Name).Stages[0].Actions[1].X == 60, "loaded copies changed storage");
                source.Stages[0].TimeoutSeconds = 40; library.Save(source); Check(library.Load(source.Name).Stages[0].TimeoutSeconds == 40 && Directory.GetFiles(folder, "*.tmp").Length == 0, "replacement left partial files");
            });
            Run("Corrupt library entries are skipped with a warning rather than hiding good tasks", delegate {
                string folder = Path.Combine(root, "corrupt"); TrainingLibrary library = new TrainingLibrary(folder); library.Save(new TrainingModule { Name = "Good" }); library.Save(new TrainingModule { Name = "Broken" });
                foreach (string file in Directory.GetFiles(folder, "*.json")) if (TrainingTransfer.Import(file).Name == "Broken") File.WriteAllText(file, "{not valid}");
                List<string> names = library.ListNames(); Check(names.Count == 1 && names[0] == "Good" && !String.IsNullOrEmpty(library.LastWarning), "corrupt task broke good list");
                bool invalid = false; try { library.Load("Broken"); } catch (InvalidDataException) { invalid = true; } Check(invalid, "corrupt named load accepted");
            });
            Run("Library limit protects existing tasks and deletion frees a slot", delegate {
                TrainingLibrary library = new TrainingLibrary(Path.Combine(root, "capacity"));
                for (int i = 0; i < 100; i++) library.Save(new TrainingModule { Name = "Task " + i });
                bool full = false; try { library.Save(new TrainingModule { Name = "Overflow" }); } catch (IOException) { full = true; } Check(full && library.ListNames().Count == 100, "library capacity failed");
                library.Save(new TrainingModule { Name = "Task 0", ProcessName = "Updated" }); Check(library.Load("Task 0").ProcessName == "Updated", "full library prevented replacing existing task");
                library.Delete("Task 1"); library.Save(new TrainingModule { Name = "Overflow" }); Check(library.ListNames().Count == 100 && library.Load("Overflow").Name == "Overflow", "delete did not free slot");
            });
            Console.WriteLine(passed + " taught-task model, image and storage checks passed."); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        finally
        {
            string cleanupRoot = Path.GetFullPath(root), temporaryRoot = Path.GetFullPath(Path.GetTempPath());
            if (!cleanupRoot.StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(cleanupRoot).StartsWith("FlowTrainingTests-", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected training-test cleanup directory.");
            if (Directory.Exists(cleanupRoot)) Directory.Delete(cleanupRoot, true);
        }
    }
}
