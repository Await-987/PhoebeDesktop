#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
#define PHOEBE_WINDOWS
#endif

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
#if PHOEBE_WINDOWS
using System.Text;
#endif
using UnityEngine;

namespace Phoebe
{
    internal struct Ledge
    {
        internal IntPtr Id;
        internal int Left, Top, Right, Bottom, FrameLeft;
        internal bool LeftFree, RightFree;
    }

    // Physical screen coordinates, origin at the top left. Right and Bottom are exclusive.
    internal sealed class DesktopSurfaces
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Box
        {
            internal int Left, Top, Right, Bottom;
        }

        private static readonly RectInt DemoArea = new RectInt(0, 0, 1080, 640);
        private static readonly Comparison<Box> ByLeft = (a, b) => a.Left.CompareTo(b.Left);
        private readonly List<Box> above = new List<Box>();
        private readonly List<Box> blocked = new List<Box>();
        internal RectInt Area { get; private set; } = DemoArea;
        internal List<Ledge> Ledges { get; } = new List<Ledge>();

        internal DesktopSurfaces() : this(true) { }

        internal DesktopSurfaces(bool useRealWindows)
        {
#if PHOEBE_WINDOWS
            useDesktop = useRealWindows;
#endif
        }

        internal void Refresh(int petWidth, int petHeight)
        {
            int w = Math.Max(1, petWidth), h = Math.Max(1, petHeight);
            Ledges.Clear();
            above.Clear();
#if PHOEBE_WINDOWS
            if (useDesktop)
            {
                try
                {
                    // An empty desktop is valid. Let the caller use the screen edges.
                    if (ReadDesktop(w, h)) return;
                }
                catch (EntryPointNotFoundException) { useDesktop = false; }
                catch (DllNotFoundException) { useDesktop = false; }
                Ledges.Clear();
                above.Clear();
            }
#endif
            Area = DemoArea;
            Consider(new IntPtr(1), new Box { Left = 192, Top = 420, Right = 588, Bottom = 604 }, w, h);
            Consider(new IntPtr(2), new Box { Left = 516, Top = 240, Right = 888, Bottom = 504 }, w, h);
        }

        // Visit front to back. Even windows too high or too small to stand on can hide others.
        private void Consider(IntPtr id, Box b, int w, int h, bool climbable = true, bool foreground = false)
        {
            // A change in the exposed segment is not motion of the window itself.
            int frameLeft=b.Left;
            b.Left = Math.Max(b.Left, Area.xMin);
            b.Top = Math.Max(b.Top, Area.yMin);
            b.Right = Math.Min(b.Right, Area.xMax);
            b.Bottom = Math.Min(b.Bottom, Area.yMax);
            if (b.Right <= b.Left || b.Bottom <= b.Top) return;

            if (climbable && b.Right - b.Left >= w && b.Top - Area.yMin >= h)
            {
                bool left = b.Left - Area.xMin >= w;
                bool right = Area.xMax - b.Right >= w;
                blocked.Clear();
                foreach (Box cover in above)
                {
                    if (cover.Bottom <= b.Top - h || cover.Top >= b.Bottom) continue;
                    // A climbing pet needs a full-width lane up the outside of the window.
                    if (cover.Left < b.Left && cover.Right > b.Left - w) left = false;
                    if (cover.Right > b.Right && cover.Left < b.Right + w) right = false;
                    // Include both the standing space and the row of pixels supporting the pet.
                    if (cover.Top <= b.Top && cover.Left < b.Right && cover.Right > b.Left)
                        blocked.Add(cover);
                }

                // Sweep the union of the blocked intervals, retaining the longest clear run.
                blocked.Sort(ByLeft);
                int start = b.Left, end = b.Left, cursor = b.Left;
                foreach (Box cover in blocked)
                {
                    if (cover.Left - cursor > end - start) { start = cursor; end = cover.Left; }
                    cursor = Math.Max(cursor, cover.Right);
                }
                if (b.Right - cursor > end - start) { start = cursor; end = b.Right; }
                if (end - start >= w)
                {
                    var ledge = new Ledge
                    {
                        Id = id, Left = start, Right = end, Top = b.Top, Bottom = b.Bottom, FrameLeft=frameLeft,
                        LeftFree = left && start == b.Left, RightFree = right && end == b.Right
                    };
                    if (foreground) Ledges.Insert(0, ledge);
                    else Ledges.Add(ledge);
                }
            }
            above.Add(b);
        }

#if PHOEBE_WINDOWS
        private bool useDesktop;
        private readonly HashSet<IntPtr> visited = new HashSet<IntPtr>();
        private readonly StringBuilder className = new StringBuilder(256);

        private bool ReadDesktop(int w, int h)
        {
            // Match DWM's physical frame coordinates without changing the process DPI mode.
            IntPtr previous = SetThreadDpiAwarenessContext(new IntPtr(-3)); // PER_MONITOR_AWARE
            try
            {
                var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                IntPtr monitor = MonitorFromPoint(new Point(), 1); // MONITOR_DEFAULTTOPRIMARY
                if (!GetMonitorInfoW(monitor, ref info)) return false;
                Box a = info.Work;
                if (a.Right <= a.Left || a.Bottom <= a.Top) return false;
                Area = new RectInt(a.Left, a.Top, a.Right - a.Left, a.Bottom - a.Top);

                uint ownPid = GetCurrentProcessId();
                IntPtr foreground = GetForegroundWindow(), desktop = GetShellWindow();
                visited.Clear();
                // Bound the walk in case windows disappear or change Z order during the scan.
                IntPtr next = GetTopWindow(IntPtr.Zero);
                while (next != IntPtr.Zero && visited.Count < 4096 && visited.Add(next))
                {
                    IntPtr id = next;
                    next = GetWindow(id, 2); // GW_HWNDNEXT
                    if (id == desktop || !IsWindowVisible(id) || IsIconic(id)) continue;
                    if (GetWindowThreadProcessId(id, out uint pid) == 0 || pid == ownPid) continue;
                    if (ReadCloaked(id, 14, out int cloaked, 4) == 0 && cloaked != 0) continue;
                    int style = GetWindowLongW(id, -20); // GWL_EXSTYLE
                    if ((style & WS_EX_TRANSPARENT) != 0) continue;
                    if ((style & WS_EX_LAYERED) != 0)
                    {
                        // Per-pixel and color-key overlays have no reliable rectangular surface.
                        if (!GetLayeredWindowAttributes(id, out _, out byte alpha, out uint flags)
                            || (flags & 1) != 0 || ((flags & 2) != 0 && alpha < 32)) continue;
                    }
                    if (GetClassNameW(id, className, className.Capacity) == 0) continue;
                    switch (className.ToString())
                    {
                        case "Progman": case "WorkerW": case "Shell_TrayWnd":
                        case "Shell_SecondaryTrayWnd": case "SysShadow": case "tooltips_class32":
                            continue;
                    }

                    // DWMWA_EXTENDED_FRAME_BOUNDS excludes invisible resize margins.
                    if (ReadFrame(id, 9, out Box frame, 16) != 0 && !GetWindowRect(id, out frame))
                        continue;
                    bool usable = !IsZoomed(id) && (style & (WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW)) == 0;
                    Consider(id, frame, w, h, usable, id == foreground);
                    if (frame.Left <= a.Left && frame.Top <= a.Top &&
                        frame.Right >= a.Right && frame.Bottom >= a.Bottom) break;
                }
                return true;
            }
            finally
            {
                if (previous != IntPtr.Zero) SetThreadDpiAwarenessContext(previous);
            }
        }

        private const int WS_EX_TRANSPARENT = 0x20, WS_EX_LAYERED = 0x80000;
        private const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;

        [StructLayout(LayoutKind.Sequential)]
        private struct Point { internal int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { internal int Size; internal Box Monitor, Work; internal uint Flags; }

        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();
        [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Point point, uint flags);
        [DllImport("user32.dll", ExactSpelling = true)] private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr parent);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr id, uint command);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr id);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr id);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr id);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr id, out uint pid);
        [DllImport("user32.dll", ExactSpelling = true)] private static extern int GetWindowLongW(IntPtr id, int index);
        [DllImport("user32.dll")] private static extern bool GetLayeredWindowAttributes(IntPtr id, out uint key, out byte alpha, out uint flags);
        [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int GetClassNameW(IntPtr id, StringBuilder name, int length);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr id, out Box rect);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int ReadFrame(IntPtr id, uint attribute, out Box frame, uint size);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
        private static extern int ReadCloaked(IntPtr id, uint attribute, out int value, uint size);
#endif
    }
}
