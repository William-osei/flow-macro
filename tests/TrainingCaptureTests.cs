using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using FarmMacro;

static class TrainingCaptureTests
{
    static int passed;
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Run(string name, Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
    static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }
    static bool Visible(Rectangle target, params Rectangle[] monitors) { return TrainingCaptureGeometry.IsFullyVisible(target, monitors); }
    static bool Near(Color actual, Color expected) { return Math.Abs(actual.R - expected.R) <= 2 && Math.Abs(actual.G - expected.G) <= 2 && Math.Abs(actual.B - expected.B) <= 2; }

    static int Main()
    {
        try
        {
            Run("Physical 150 percent screen bounds cover the whole physical client", delegate {
                Check(Visible(new Rectangle(0, 0, 1920, 1080), new Rectangle(0, 0, 1920, 1080)), "physical desktop did not cover client");
                Check(!Visible(new Rectangle(0, 0, 1920, 1080), new Rectangle(0, 0, 1280, 720)), "logical desktop unexpectedly covered a physical client");
            });
            Run("Negative-origin monitor supports a fully visible client", delegate {
                Check(Visible(new Rectangle(-1700, 100, 1200, 700), new Rectangle(-1920, 0, 1920, 1080)), "left monitor client rejected");
            });
            Run("A client across adjacent monitors remains fully visible", delegate {
                Check(Visible(new Rectangle(-100, 100, 300, 200), new Rectangle(-1920, 0, 1920, 1080), new Rectangle(0, 0, 1920, 1080)), "adjacent monitor union rejected");
            });
            Run("A gap between monitors cannot count as visible screen", delegate {
                Check(!Visible(new Rectangle(-100, 100, 500, 200), new Rectangle(-1920, 0, 1920, 1080), new Rectangle(200, 0, 1920, 1080)), "desktop gap was accepted");
            });
            Run("Overlapping or duplicate monitor rectangles cannot double-count coverage", delegate {
                Check(!Visible(new Rectangle(0, 0, 100, 100), new Rectangle(0, 0, 50, 100), new Rectangle(0, 0, 50, 100)), "duplicate monitors hid an uncovered half");
                Check(Visible(new Rectangle(0, 0, 100, 100), new Rectangle(0, 0, 70, 100), new Rectangle(30, 0, 70, 100)), "overlapping complete union rejected");
            });
            Run("A partly off-screen or empty target is rejected", delegate {
                Check(!Visible(new Rectangle(100, 900, 1000, 300), new Rectangle(0, 0, 1920, 1080)), "off-screen bottom accepted");
                Check(!Visible(Rectangle.Empty, new Rectangle(0, 0, 1920, 1080)), "empty target accepted");
                Check(!TrainingCaptureGeometry.IsFullyVisible(new Rectangle(0, 0, 100, 100), null), "missing monitors accepted");
            });
            Run("Coverage subtracts monitor intersections in both axes", delegate {
                Rectangle target = new Rectangle(-100, -100, 200, 200);
                Check(Visible(target, new Rectangle(-100, -100, 100, 100), new Rectangle(0, -100, 100, 100), new Rectangle(-100, 0, 200, 100)), "three-piece coverage rejected");
                Check(!Visible(target, new Rectangle(-100, -100, 100, 100), new Rectangle(0, 0, 100, 100)), "diagonal holes were accepted");
            });
            Run("Scaling accepts 100 and 150 percent and ordinary integer edge rounding", delegate {
                Check(TrainingCaptureGeometry.HasConsistentScale(new Size(1280, 720), new Size(1280, 720)), "100 percent rejected");
                Check(TrainingCaptureGeometry.HasConsistentScale(new Size(1280, 720), new Size(1920, 1080)), "150 percent rejected");
                Check(TrainingCaptureGeometry.HasConsistentScale(new Size(1263, 647), new Size(1895, 971)), "edge rounding rejected");
            });
            Run("Unrelated aspect ratios and excessive allocations fail closed", delegate {
                Check(!TrainingCaptureGeometry.HasConsistentScale(new Size(1280, 720), new Size(1920, 1000)), "wrong aspect ratio accepted");
                Check(!TrainingCaptureGeometry.HasConsistentScale(new Size(9000, 720), new Size(9000, 720)), "oversized width accepted");
                Check(!TrainingCaptureGeometry.HasConsistentScale(new Size(6000, 4000), new Size(6000, 4000)), "over 20 megapixels accepted");
            });
            Run("Normalization maps physical content to the original client grid", delegate {
                using (Bitmap physical = new Bitmap(192, 108))
                {
                    using (Graphics graphics = Graphics.FromImage(physical))
                    {
                        graphics.Clear(Color.DarkBlue);
                        using (SolidBrush red = new SolidBrush(Color.Red)) graphics.FillRectangle(red, 0, 0, 96, 54);
                        using (SolidBrush green = new SolidBrush(Color.Lime)) graphics.FillRectangle(green, 96, 0, 96, 54);
                        using (SolidBrush gold = new SolidBrush(Color.Gold)) graphics.FillRectangle(gold, 0, 54, 96, 54);
                        using (SolidBrush white = new SolidBrush(Color.White)) graphics.FillRectangle(white, 120, 60, 24, 24);
                    }
                    using (Bitmap normalized = TrainingCaptureGeometry.Normalize(physical, new Size(128, 72)))
                    {
                        Check(normalized.Size == new Size(128, 72), "canonical output size changed");
                        Check(Near(normalized.GetPixel(20, 10), Color.Red) && Near(normalized.GetPixel(100, 10), Color.Lime), "top quadrants moved");
                        Check(Near(normalized.GetPixel(20, 60), Color.Gold) && Near(normalized.GetPixel(115, 65), Color.DarkBlue), "bottom quadrants moved");
                        Check(Near(normalized.GetPixel(88, 48), Color.White), "marker lost its 150-percent coordinate mapping");
                        Check(Near(normalized.GetPixel(75, 48), Color.DarkBlue), "marker spilled into an unrelated canonical point");
                    }
                }
            });
            Run("Normalized template crops retain canonical positions across captures", delegate {
                using (Bitmap physical = new Bitmap(192, 108))
                {
                    using (Graphics graphics = Graphics.FromImage(physical))
                    {
                        graphics.Clear(Color.Navy);
                        for (int index = 0; index < 6; index++)
                            using (SolidBrush ink = new SolidBrush(index % 2 == 0 ? Color.White : Color.Black)) graphics.FillRectangle(ink, 120 + index * 4, 60, 4, 24);
                    }
                    using (Bitmap first = TrainingCaptureGeometry.Normalize(physical, new Size(128, 72)))
                    using (Bitmap second = TrainingCaptureGeometry.Normalize(physical, new Size(128, 72)))
                    {
                        TrainingCheckpoint crop = TrainingImages.CreateCheckpoint(first, new Rectangle(80, 40, 16, 16), 92);
                        Check(crop.X == 80 && crop.Y == 40 && crop.ClientWidth == 128 && crop.ClientHeight == 72, "checkpoint metadata switched to physical coordinates");
                        Check(TrainingImages.Match(second, crop).IsMatch, "the same normalized crop did not match");
                    }
                }
            });
            Run("Normalization returns a detached frame even without scaling", delegate {
                using (Bitmap source = new Bitmap(32, 32))
                {
                    source.SetPixel(8, 8, Color.Red);
                    using (Bitmap copy = TrainingCaptureGeometry.Normalize(source, source.Size))
                    {
                        source.SetPixel(8, 8, Color.Blue);
                        Check(Near(copy.GetPixel(8, 8), Color.Red), "returned image aliases the physical frame");
                    }
                    Check(source.GetPixel(8, 8).ToArgb() == Color.Blue.ToArgb(), "normalization disposed caller's frame");
                }
            });
            Run("Normalization rejects missing images or mismatched grids", delegate {
                Throws<ArgumentNullException>(delegate { TrainingCaptureGeometry.Normalize(null, new Size(128, 72)); });
                using (Bitmap source = new Bitmap(192, 108))
                    Throws<ArgumentException>(delegate { TrainingCaptureGeometry.Normalize(source, new Size(128, 100)); });
            });
            Run("DPI scope restores the original context after an exception", delegate {
                IntPtr context = new IntPtr(-1); List<IntPtr> calls = new List<IntPtr>();
                Func<IntPtr, IntPtr> setter = delegate(IntPtr value) { calls.Add(value); IntPtr old = context; context = value; return old; };
                Throws<InvalidOperationException>(delegate { using (new TrainingDpiScope(setter)) { Check(context == new IntPtr(-4), "physical context not entered"); throw new InvalidOperationException("test body"); } });
                Check(context == new IntPtr(-1) && calls.Count == 2 && calls[1] == new IntPtr(-1), "previous context was not restored");
            });
            Run("DPI scope falls back to supported per-monitor context and restores once", delegate {
                IntPtr context = new IntPtr(-2); List<IntPtr> calls = new List<IntPtr>();
                TrainingDpiScope scope = new TrainingDpiScope(delegate(IntPtr value) { calls.Add(value); if (value == new IntPtr(-4)) return IntPtr.Zero; IntPtr old = context; context = value; return old; });
                Check(context == new IntPtr(-3), "fallback was not entered"); scope.Dispose(); scope.Dispose();
                Check(context == new IntPtr(-2) && calls.Count == 3, "restore was not idempotent");
            });
            Run("Unavailable DPI contexts fail before entering a capture body", delegate {
                int calls = 0;
                Throws<Win32Exception>(delegate { using (new TrainingDpiScope(delegate(IntPtr value) { calls++; return IntPtr.Zero; })) { throw new Exception("unavailable scope entered"); } });
                Check(calls == 2, "unsupported contexts were not checked");
            });
            Run("DPI context restoration failures are reported rather than hidden", delegate {
                int calls = 0;
                TrainingDpiScope scope = new TrainingDpiScope(delegate(IntPtr value) { calls++; return calls == 1 ? new IntPtr(-1) : IntPtr.Zero; });
                Throws<Win32Exception>(delegate { scope.Dispose(); }); Check(calls == 2, "restore was not attempted");
            });
            Console.WriteLine(passed + " capture geometry and DPI checks passed. No screen capture or OS input sent."); return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
