using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FarmMacro
{
    // Visible client pixels only. No process memory, hidden-window rendering or
    // background capture is used. The NativeInput binding verifies identity.
    public sealed class NativeTrainingFrameSource : ITrainingFrameSource, ITrainingTargetSize
    {
        readonly NativeInput native;
        public NativeTrainingFrameSource(NativeInput native)
        {
            if (native == null) throw new ArgumentNullException("native");
            this.native = native;
        }

        public bool TryGetClientSize(IntPtr target, out Size size, out string reason)
        {
            size = Size.Empty;
            try
            {
                Size canonical;
                if (!TryGetCanonicalSize(target, out canonical, out reason)) return false;
                using (new TrainingDpiScope())
                {
                    Rectangle physical;
                    if (!TryGetPhysicalBounds(target, out physical, out reason)) return false;
                    if (!TrainingCaptureGeometry.HasConsistentScale(canonical, physical.Size))
                    { reason = "The target's display scale changed unexpectedly. Try capturing its checkpoint again."; return false; }
                }
                Size after;
                if (!TryGetCanonicalSize(target, out after, out reason) || after != canonical)
                { if (reason == null) reason = "The target resized while checking its bounds."; return false; }
                size = canonical;
                return true;
            }
            catch (DllNotFoundException) { reason = "This Windows version cannot safely read scaled screen bounds."; return false; }
            catch (EntryPointNotFoundException) { reason = "This Windows version cannot safely read scaled screen bounds."; return false; }
            catch (Win32Exception error) { reason = "Window bounds are unavailable: " + error.Message; return false; }
            catch (ExternalException error) { reason = "Window bounds are unavailable: " + error.Message; return false; }
            catch (ArgumentException error) { reason = "Window bounds are unavailable: " + error.Message; return false; }
        }

        bool TryGetCanonicalSize(IntPtr target, out Size size, out string reason)
        {
            size = Size.Empty;
            reason = "Focus the selected window to read its screen.";
            if (!native.IsTargetForeground(target) || IsIconic(target)) return false;
            RECT client;
            if (!GetClientRect(target, out client))
            { reason = "The selected window's client area is unavailable."; return false; }
            long width = (long)client.Right - client.Left, height = (long)client.Bottom - client.Top;
            if (width < 8 || height < 8 || width > 8192 || height > 8192 || width * height > 20000000)
            { reason = "Use a visible window between 8 pixels and 20 megapixels for teaching."; return false; }
            size = new Size((int)width, (int)height); reason = null; return true;
        }

        // Call only within TrainingDpiScope. Monitor rectangles, window bounds
        // and the screen blit must all describe physical screen pixels.
        bool TryGetPhysicalBounds(IntPtr target, out Rectangle bounds, out string reason)
        {
            bounds = Rectangle.Empty;
            Size physical;
            if (!TryGetCanonicalSize(target, out physical, out reason)) return false;
            POINT origin = new POINT();
            if (!ClientToScreen(target, ref origin))
            { reason = "The selected window's screen position is unavailable."; return false; }
            if ((long)origin.X + physical.Width > Int32.MaxValue || (long)origin.Y + physical.Height > Int32.MaxValue)
            { reason = "The selected window's screen bounds are unsupported."; return false; }
            bounds = new Rectangle(origin.X, origin.Y, physical.Width, physical.Height);
            List<Rectangle> monitors = new List<Rectangle>();
            bool valid = true;
            bool enumerated = EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr monitor, IntPtr dc, ref RECT rectangle, IntPtr unused)
            {
                long width = (long)rectangle.Right - rectangle.Left, height = (long)rectangle.Bottom - rectangle.Top;
                if (width <= 0 || height <= 0 || width > Int32.MaxValue || height > Int32.MaxValue)
                { valid = false; return false; }
                monitors.Add(new Rectangle(rectangle.Left, rectangle.Top, (int)width, (int)height)); return true;
            }, IntPtr.Zero);
            if (!enumerated || !valid || monitors.Count == 0)
            { reason = "Could not read the display bounds. Keep the target visible and try again."; return false; }
            if (!TrainingCaptureGeometry.IsFullyVisible(bounds, monitors))
            { reason = "Keep the whole selected window on screen before reading a checkpoint."; return false; }
            reason = null;
            return true;
        }

        static bool IsUncovered(IntPtr target, Rectangle client, out string reason)
        {
            bool found = false, covered = false, unknown = false;
            EnumWindows(delegate(IntPtr window, IntPtr unused)
            {
                if (window == target) { found = true; return false; }
                if (!IsWindowVisible(window) || IsIconic(window)) return true;
                int cloaked;
                try { if (DwmGetWindowAttribute(window, 14, out cloaked, sizeof(int)) == 0 && cloaked != 0) return true; }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
                RECT rectangle;
                if (!GetWindowRect(window, out rectangle)) { unknown = true; return false; }
                Rectangle overlap = Rectangle.Intersect(client, Rectangle.FromLTRB(rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom));
                if (overlap.Width > 0 && overlap.Height > 0) { covered = true; return false; }
                return true;
            }, IntPtr.Zero);
            reason = unknown ? "Could not verify that the selected app is uncovered. Try again." : covered ? "Another window covers the selected app. Move it away before reading the screen." : !found ? "The selected window is no longer available." : null;
            return found && !covered && !unknown;
        }

        public bool TryCapture(IntPtr target, out Bitmap frame, out string reason)
        {
            frame = null;
            Bitmap candidate = null;
            try
            {
                // Preserve the exact client-coordinate grid used by recording
                // and NativeInput. Only the capture work switches DPI context.
                Size canonical;
                if (!TryGetCanonicalSize(target, out canonical, out reason)) return false;
                using (new TrainingDpiScope())
                {
                    Rectangle before;
                    if (!TryGetPhysicalBounds(target, out before, out reason) || !IsUncovered(target, before, out reason)) return false;
                    if (!TrainingCaptureGeometry.HasConsistentScale(canonical, before.Size))
                    { reason = "The target's display scale changed unexpectedly. Try capturing its checkpoint again."; return false; }
                    candidate = new Bitmap(before.Width, before.Height, PixelFormat.Format24bppRgb);
                    using (Graphics graphics = Graphics.FromImage(candidate))
                        graphics.CopyFromScreen(before.Location, Point.Empty, before.Size, CopyPixelOperation.SourceCopy);
                    Rectangle after;
                    if (!TryGetPhysicalBounds(target, out after, out reason) || before != after || !IsUncovered(target, after, out reason))
                    {
                        if (reason == null) reason = "The target moved or resized during capture. Try again.";
                        return false;
                    }
                }
                // The original context is restored before resizing or any UI.
                Size canonicalAfter;
                if (!TryGetCanonicalSize(target, out canonicalAfter, out reason) || canonical != canonicalAfter)
                { if (reason == null) reason = "The target resized during capture. Try again."; return false; }
                frame = TrainingCaptureGeometry.Normalize(candidate, canonical);
                reason = null;
                return true;
            }
            catch (DllNotFoundException) { reason = "This Windows version cannot safely capture scaled screens."; return false; }
            catch (EntryPointNotFoundException) { reason = "This Windows version cannot safely capture scaled screens."; return false; }
            catch (Win32Exception error) { reason = "Could not read the visible screen: " + error.Message; return false; }
            catch (ExternalException error) { reason = "Screen capture is unavailable: " + error.Message; return false; }
            catch (ArgumentException error) { reason = "Screen capture failed: " + error.Message; return false; }
            finally { if (candidate != null) candidate.Dispose(); }
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        delegate bool WindowVisitor(IntPtr window, IntPtr parameter);
        delegate bool MonitorVisitor(IntPtr monitor, IntPtr dc, ref RECT rectangle, IntPtr parameter);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out RECT rectangle);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref POINT point);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out RECT rectangle);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor, IntPtr parameter);
        [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorVisitor visitor, IntPtr parameter);
        [DllImport("dwmapi.dll", PreserveSig = true)] static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    }

    // No windows or controls are created while this scope is active. Restoring
    // the original context also keeps all existing input coordinates unchanged.
    internal sealed class TrainingDpiScope : IDisposable
    {
        readonly Func<IntPtr, IntPtr> setter;
        IntPtr previous;
        public TrainingDpiScope() : this(SetThreadDpiAwarenessContext) { }
        internal TrainingDpiScope(Func<IntPtr, IntPtr> setter)
        {
            if (setter == null) throw new ArgumentNullException("setter");
            this.setter = setter;
            previous = setter(new IntPtr(-4));
            if (previous == IntPtr.Zero) previous = setter(new IntPtr(-3));
            if (previous == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "A safe screen-capture DPI context is unavailable.");
        }
        public void Dispose()
        {
            if (previous == IntPtr.Zero) return;
            IntPtr restore = previous; previous = IntPtr.Zero;
            if (setter(restore) == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not restore the screen-capture DPI context.");
        }
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    }

    internal static class TrainingCaptureGeometry
    {
        static bool ValidRectangle(Rectangle rectangle)
        {
            return rectangle.Width > 0 && rectangle.Height > 0 &&
                (long)rectangle.X + rectangle.Width <= Int32.MaxValue && (long)rectangle.Y + rectangle.Height <= Int32.MaxValue;
        }
        internal static bool IsFullyVisible(Rectangle target, IEnumerable<Rectangle> monitors)
        {
            if (!ValidRectangle(target) || monitors == null) return false;
            List<Rectangle> uncovered = new List<Rectangle> { target };
            foreach (Rectangle monitor in monitors)
            {
                if (!ValidRectangle(monitor)) continue;
                List<Rectangle> next = new List<Rectangle>();
                foreach (Rectangle piece in uncovered)
                {
                    Rectangle overlap = Rectangle.Intersect(piece, monitor);
                    if (overlap.Width <= 0 || overlap.Height <= 0) { next.Add(piece); continue; }
                    if (piece.Top < overlap.Top) next.Add(Rectangle.FromLTRB(piece.Left, piece.Top, piece.Right, overlap.Top));
                    if (overlap.Bottom < piece.Bottom) next.Add(Rectangle.FromLTRB(piece.Left, overlap.Bottom, piece.Right, piece.Bottom));
                    if (piece.Left < overlap.Left) next.Add(Rectangle.FromLTRB(piece.Left, overlap.Top, overlap.Left, overlap.Bottom));
                    if (overlap.Right < piece.Right) next.Add(Rectangle.FromLTRB(overlap.Right, overlap.Top, piece.Right, overlap.Bottom));
                }
                uncovered = next;
                if (uncovered.Count == 0) return true;
            }
            return false;
        }
        internal static bool HasConsistentScale(Size canonical, Size physical)
        {
            if (!SupportedSize(canonical) || !SupportedSize(physical)) return false;
            // Allow integer rounding of client edges, but not unrelated aspect
            // ratios that could make a recorded click point mean another place.
            long difference = Math.Abs((long)canonical.Width * physical.Height - (long)canonical.Height * physical.Width);
            return difference <= 2L * Math.Max(Math.Max(canonical.Width, canonical.Height), Math.Max(physical.Width, physical.Height));
        }
        static bool SupportedSize(Size size)
        {
            return size.Width >= 8 && size.Height >= 8 && size.Width <= 8192 && size.Height <= 8192 && (long)size.Width * size.Height <= 20000000;
        }
        internal static Bitmap Normalize(Bitmap physical, Size canonical)
        {
            if (physical == null) throw new ArgumentNullException("physical");
            if (!HasConsistentScale(canonical, physical.Size)) throw new ArgumentException("The physical capture does not match the taught coordinate grid.");
            Bitmap normalized = new Bitmap(canonical.Width, canonical.Height, PixelFormat.Format24bppRgb);
            try
            {
                using (Graphics graphics = Graphics.FromImage(normalized))
                using (ImageAttributes attributes = new ImageAttributes())
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    graphics.DrawImage(physical, new Rectangle(Point.Empty, canonical), 0, 0, physical.Width, physical.Height, GraphicsUnit.Pixel, attributes);
                }
                return normalized;
            }
            catch { normalized.Dispose(); throw; }
        }
    }
}
