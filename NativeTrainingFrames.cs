using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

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
                Rectangle bounds;
                if (!TryGetBounds(target, out bounds, out reason)) return false;
                size = bounds.Size;
                return true;
            }
            catch (Win32Exception error) { reason = "Window bounds are unavailable: " + error.Message; return false; }
            catch (ExternalException error) { reason = "Window bounds are unavailable: " + error.Message; return false; }
            catch (ArgumentException error) { reason = "Window bounds are unavailable: " + error.Message; return false; }
        }

        bool TryGetBounds(IntPtr target, out Rectangle bounds, out string reason)
        {
            bounds = Rectangle.Empty;
            reason = "Focus the selected window to read its screen.";
            if (!native.IsTargetForeground(target) || IsIconic(target)) return false;
            RECT client;
            POINT origin = new POINT();
            if (!GetClientRect(target, out client) || !ClientToScreen(target, ref origin))
            { reason = "The selected window's client area is unavailable."; return false; }
            int width = client.Right - client.Left, height = client.Bottom - client.Top;
            if (width < 8 || height < 8 || width > 8192 || height > 8192 || (long)width * height > 20000000)
            { reason = "Use a visible window between 8 pixels and 20 megapixels for teaching."; return false; }
            bounds = new Rectangle(origin.X, origin.Y, width, height);
            long visiblePixels = 0;
            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle intersection = Rectangle.Intersect(bounds, screen.Bounds);
                visiblePixels += (long)intersection.Width * intersection.Height;
            }
            if (visiblePixels < (long)width * height)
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
                Rectangle before;
                if (!TryGetBounds(target, out before, out reason) || !IsUncovered(target, before, out reason)) return false;
                candidate = new Bitmap(before.Width, before.Height, PixelFormat.Format24bppRgb);
                using (Graphics graphics = Graphics.FromImage(candidate))
                    graphics.CopyFromScreen(before.Location, Point.Empty, before.Size, CopyPixelOperation.SourceCopy);
                Rectangle after;
                if (!TryGetBounds(target, out after, out reason) || before != after || !IsUncovered(target, after, out reason))
                {
                    if (reason == null) reason = "The target moved or resized during capture. Try again.";
                    return false;
                }
                frame = candidate;
                candidate = null;
                reason = null;
                return true;
            }
            catch (Win32Exception error) { reason = "Could not read the visible screen: " + error.Message; return false; }
            catch (ExternalException error) { reason = "Screen capture is unavailable: " + error.Message; return false; }
            catch (ArgumentException error) { reason = "Screen capture failed: " + error.Message; return false; }
            finally { if (candidate != null) candidate.Dispose(); }
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        delegate bool WindowVisitor(IntPtr window, IntPtr parameter);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out RECT rectangle);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref POINT point);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out RECT rectangle);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor, IntPtr parameter);
        [DllImport("dwmapi.dll", PreserveSig = true)] static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    }
}
