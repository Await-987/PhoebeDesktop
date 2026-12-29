using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Phoebe
{
    // Construct, present, show menus and dispose on the Unity player main thread.
    // The system STATIC class uses the player's message pump, without a managed WndProc.
    internal sealed class WinPetWindow : IDisposable
    {
        const uint WS_POPUP = 0x80000000, SS_NOTIFY = 0x0100;
        const uint WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80,
                   WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x08000000;
        const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOACTIVATE = 0x10,
                   SWP_SHOWWINDOW = 0x40, SWP_HIDEWINDOW = 0x80, SWP_NOOWNERZORDER = 0x200,
                   SWP_ASYNCWINDOWPOS = 0x4000;
        const uint KeepBounds = SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE | SWP_NOOWNERZORDER;
        const uint ULW_ALPHA = 2, MF_CHECKED = 8, MF_POPUP = 0x10, MF_SEPARATOR = 0x800;
        const uint TPM_RIGHTBUTTON = 2, TPM_NONOTIFY = 0x80, TPM_RETURNCMD = 0x100;
        static readonly IntPtr Topmost = new IntPtr(-1);
        static readonly IntPtr PerMonitorV2 = new IntPtr(-4);

        readonly uint thread;
        readonly IntPtr player;
        readonly bool background;
        bool restorePlayer,passThrough;
        IntPtr dc, bitmap, stockBitmap, bits;
        int[] bgra;

        internal IntPtr Handle { get; private set; }

        internal WinPetWindow()
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer)
                throw new PlatformNotSupportedException("WinPetWindow requires a standalone Windows player.");

            thread = GetCurrentThreadId();
            player = FindPlayer();
            background = Application.runInBackground;
            try
            {
                Application.runInBackground = true;
                HidePlayer();
                using (PixelCoordinates.Enter())
                {
                    // SS_NOTIFY makes STATIC return HTCLIENT at opaque pixels during normal play.
                    Handle = CreateWindowExW(WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST,
                        "STATIC", "", WS_POPUP | SS_NOTIFY, 0, 0, 1, 1,
                        IntPtr.Zero, IntPtr.Zero, GetModuleHandleW(null), IntPtr.Zero);
                    if (Handle == IntPtr.Zero) throw Error("CreateWindowExW");
                    dc = CreateCompatibleDC(IntPtr.Zero);
                    if (dc == IntPtr.Zero) throw Error("CreateCompatibleDC");
                }
            }
            catch
            {
                Release();
                throw;
            }
        }

        static IntPtr FindPlayer()
        {
            uint pid = GetCurrentProcessId();
            IntPtr candidate = IntPtr.Zero, window = IntPtr.Zero;
            while ((window = FindWindowExW(IntPtr.Zero, window, "UnityWndClass", null)) != IntPtr.Zero)
            {
                if (GetWindowThreadProcessId(window, out uint owner) == 0 || owner != pid) continue;
                if (IsWindowVisible(window)) return window;
                candidate = window;
            }
            if (candidate == IntPtr.Zero)
                throw new InvalidOperationException("Cannot find a UnityWndClass window in this player process.");
            return candidate;
        }

        void HidePlayer()
        {
            if (!IsWindowVisible(player)) return;
            if (GetWindowThreadProcessId(player, out uint owner) == 0 || owner != GetCurrentProcessId())
                throw new InvalidOperationException("The Unity player window is no longer available.");
            // Hide without minimising or changing the rendering surface's size.
            if (!SetWindowPos(player, IntPtr.Zero, 0, 0, 0, 0,
                KeepBounds | SWP_NOZORDER | SWP_ASYNCWINDOWPOS | SWP_HIDEWINDOW))
                throw Error("Hide Unity window");
            restorePlayer = true;
        }

        // While pouncing on the cursor even opaque pixels must pass clicks to the application below.
        [DllImport("user32.dll",SetLastError=true)]static extern int GetWindowLongW(IntPtr hwnd,int index);
        [DllImport("user32.dll",SetLastError=true)]static extern int SetWindowLongW(IntPtr hwnd,int index,int value);
        internal void PassClicks(bool value)
        {
            if(passThrough==value)return;
            const int exStyle=-20,transparent=0x20;
            int style=GetWindowLongW(Handle,exStyle);
            if(style==0||SetWindowLongW(Handle,exStyle,value?style|transparent:style&~transparent)==0)return;
            passThrough=value;
        }

        internal void Present(Color32[] pixels, int size, int left, int top)
        {
            CheckAccess();
            if (pixels == null) throw new ArgumentNullException(nameof(pixels));
            if (size <= 0 || (long)size * size != pixels.Length)
                throw new ArgumentException("Expected size × size pixels.", nameof(pixels));

            HidePlayer(); // Unity may show its own HWND again on startup or a display change.
            using (PixelCoordinates.Enter())
            {
                if (bgra == null || bgra.Length != pixels.Length) Resize(size);
                // Positive DIB height and Unity readback both start on the bottom row.
                // The input is already premultiplied. Little-endian ARGB ints are BGRA bytes.
                for (int i = 0; i < pixels.Length; ++i)
                {
                    Color32 p = pixels[i];
                    bgra[i] = p.a == 0 ? 0 : p.b | (p.g << 8) | (p.r << 16) | (p.a << 24);
                }
                Marshal.Copy(bgra, 0, bits, bgra.Length);
                var dst = new Point { x = left, y = top };
                var src = new Point();
                var extent = new Size { cx = size, cy = size };
                var blend = new Blend { sourceConstantAlpha = 255, alphaFormat = 1 }; // AC_SRC_OVER, AC_SRC_ALPHA
                if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref extent, dc, ref src, 0, ref blend, ULW_ALPHA))
                    throw Error("UpdateLayeredWindow");
                // Delay the first show until there are real pixels to display.
                if (!IsWindowVisible(Handle) &&
                    !SetWindowPos(Handle, Topmost, 0, 0, 0, 0, KeepBounds | SWP_SHOWWINDOW))
                    throw Error("Show layered window");
            }
        }

        void Resize(int size)
        {
            var buffer = new int[checked(size * size)];
            var header = new BitmapHeader
            {
                size = (uint)Marshal.SizeOf(typeof(BitmapHeader)),
                width = size, height = size, planes = 1, bitCount = 32 // BI_RGB
            };
            IntPtr next = CreateDIBSection(dc, ref header, 0, out IntPtr data, IntPtr.Zero, 0);
            if (next == IntPtr.Zero) throw Error("CreateDIBSection");
            IntPtr previous = SelectObject(dc, next);
            if (previous == IntPtr.Zero || previous == new IntPtr(-1))
            {
                var failure = Error("SelectObject");
                DeleteObject(next);
                throw failure;
            }
            if (bitmap == IntPtr.Zero) stockBitmap = previous;
            bitmap = next;
            bits = data;
            bgra = buffer;
            if (previous != stockBitmap && !DeleteObject(previous)) throw Error("Release previous DIB");
        }

        internal int Popup(int x, int y, bool paused, int scale, string status, bool visits,PetVoice voice)
        {
            CheckAccess();
            using (PixelCoordinates.Enter())
            {
                IntPtr menu = CreatePopupMenu();
                if (menu == IntPtr.Zero) throw Error("CreatePopupMenu");
                try
                {
                    if(!AppendMenuW(menu,1,new UIntPtr(13u),"菲比  ·  "+status))throw Error("AppendMenuW");
                    Add(menu, 11, "来找我玩");
                    Add(menu, 12, "允许主动来找我",visits);
                    Add(menu, 1, paused ? "恢复自动活动" : "暂停自动活动");
                    Add(menu, 0, null);
                    Add(menu, 2, "蹦一蹦");
                    Add(menu, 3, "爬窗口");
                    Add(menu, 4, "小睡");
                    Add(menu, 5, "挥手");
                    AddActionMenu(menu);
                    AddMore(menu,"日常和互动",30,new[]{"整理帽子","摸摸头","戳脸颊","击掌","小跑摔跤","抓鼠标","打哈欠",
                        "捧杯喝茶","吃饼干","蝴蝶停在手上","抱小兔","送你一朵花","窗沿偷看","盖被子"});
                    AddMore(menu,"小表情",44,new[]{"半眯眼怀疑","委屈掉泪","得意扬头","捂嘴偷笑"});
                    AddVoiceMenu(menu,voice);
                    Add(menu, 6, "回到任务栏");
                    Add(menu, 0, null);
                    Add(menu, 8, "缩放 75%", scale == 75);
                    Add(menu, 9, "缩放 100%", scale == 100);
                    Add(menu, 10, "缩放 125%", scale == 125);
                    Add(menu, 0, null);
                    Add(menu, 7, "退出");
                    // Modal Win32 menu loop. Never force the foreground window to change.
                    // A cancellation returns zero. Do not treat the thread's last error
                    // after dispatching arbitrary menu messages as a fatal player error.
                    return TrackPopupMenuEx(menu, TPM_RIGHTBUTTON | TPM_RETURNCMD | TPM_NONOTIFY,
                        x, y, Handle, IntPtr.Zero);
                }
                finally { DestroyMenu(menu); }
            }
        }

        static void AddMore(IntPtr parent,string title,uint first,string[] labels)
        {
            var menu=CreatePopupMenu();
            if(menu==IntPtr.Zero)throw Error("CreatePopupMenu");
            try
            {
                foreach(var label in labels)Add(menu,first++,label);
                if(!AppendMenuW(parent,MF_POPUP,menu,title))throw Error("AppendMenuW");
            }
            catch{DestroyMenu(menu);throw;}
        }

        static void AddVoiceMenu(IntPtr parent,PetVoice voice)
        {
            var menu=CreatePopupMenu();
            if(menu==IntPtr.Zero)throw Error("CreatePopupMenu");
            try
            {
                Add(menu,60,"关闭自动语音",voice.Level==0);
                Add(menu,61,"轻声",voice.Level==1);
                Add(menu,62,"正常音量",voice.Level==2);
                Add(menu,0,null);
                for(int i=0;i<PetVoice.Names.Length;i++)
                {
                    if(!voice.Available(i))continue;
                    Add(menu,(uint)(70+i),"试听  ·  "+(i<4?"菲比啾比":"菲比比")+"  ·  "+PetVoice.Labels[i]);
                }
                if(!AppendMenuW(parent,MF_POPUP,menu,"菲比的声音"))throw Error("AppendMenuW");
            }
            catch{DestroyMenu(menu);throw;}
        }

        static void AddActionMenu(IntPtr parent)
        {
            IntPtr actions = CreatePopupMenu();
            if (actions == IntPtr.Zero) throw Error("CreatePopupMenu");
            try
            {
                Add(actions, 20, "飞吻");
                Add(actions, 21, "害羞捂脸");
                Add(actions, 22, "眼冒金星");
                Add(actions, 23, "伸懒腰");
                Add(actions, 24, "做鬼脸");
                Add(actions, 25, "读星星绘本");
                Add(actions, 26, "跳支舞");
                Add(actions, 27, "打喷嚏");
                Add(actions, 0, null);
                Add(actions, 28, "向左走");
                Add(actions, 29, "向右走");
                // Once attached, the parent destroys this submenu recursively.
                if (!AppendMenuW(parent, MF_POPUP, actions, "动作和表情")) throw Error("AppendMenuW");
            }
            catch
            {
                DestroyMenu(actions);
                throw;
            }
        }

        static void Add(IntPtr menu, uint id, string label, bool selected = false)
        {
            uint flags = id == 0 ? MF_SEPARATOR : selected ? MF_CHECKED : 0u;
            if (!AppendMenuW(menu, flags, new UIntPtr(id), label)) throw Error("AppendMenuW");
        }

        void CheckAccess()
        {
            if (Handle == IntPtr.Zero) throw new ObjectDisposedException(nameof(WinPetWindow));
            if (thread != GetCurrentThreadId())
                throw new InvalidOperationException("WinPetWindow must be used and disposed on its creating thread.");
        }

        public void Dispose()
        {
            if (Handle == IntPtr.Zero) return;
            CheckAccess();
            Release();
        }

        void Release()
        {
            if (Handle != IntPtr.Zero) DestroyWindow(Handle);
            Handle = IntPtr.Zero;
            if (stockBitmap != IntPtr.Zero) SelectObject(dc, stockBitmap);
            if (dc != IntPtr.Zero) DeleteDC(dc);
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
            dc = bitmap = stockBitmap = bits = IntPtr.Zero;
            bgra = null;
            if (restorePlayer && GetWindowThreadProcessId(player, out uint owner) != 0 && owner == GetCurrentProcessId())
                SetWindowPos(player, IntPtr.Zero, 0, 0, 0, 0,
                    KeepBounds | SWP_NOZORDER | SWP_ASYNCWINDOWPOS | SWP_SHOWWINDOW);
            Application.runInBackground = background;
        }

        // Keep physical coordinates even across differently scaled monitors, but leave
        // Unity's thread DPI awareness untouched outside the native calls.
        readonly struct PixelCoordinates : IDisposable
        {
            readonly IntPtr previous;
            PixelCoordinates(IntPtr previous) { this.previous = previous; }
            internal static PixelCoordinates Enter()
            {
                IntPtr previous = SetThreadDpiAwarenessContext(PerMonitorV2);
                if (previous == IntPtr.Zero) throw Error("SetThreadDpiAwarenessContext");
                return new PixelCoordinates(previous);
            }
            public void Dispose() { SetThreadDpiAwarenessContext(previous); }
        }

        static Win32Exception Error(string operation) => Failure(operation, Marshal.GetLastWin32Error());
        static Win32Exception Failure(string operation, int code) =>
            new Win32Exception(code, operation + " failed (Win32 " + code + "): " + new Win32Exception(code).Message);

        [StructLayout(LayoutKind.Sequential)] struct Point { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct Size { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend { public byte blendOp, blendFlags, sourceConstantAlpha, alphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader
        {
            public uint size;
            public int width, height;
            public ushort planes, bitCount;
            public uint compression, sizeImage;
            public int xPelsPerMeter, yPelsPerMeter;
            public uint clrUsed, clrImportant;
        }

        const string User = "user32.dll", Gdi = "gdi32.dll", Kernel = "kernel32.dll";
        [DllImport(Kernel)] static extern uint GetCurrentProcessId();
        [DllImport(Kernel)] static extern uint GetCurrentThreadId();
        [DllImport(Kernel, ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern IntPtr GetModuleHandleW(string name);
        [DllImport(User, ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string className, string title);
        [DllImport(User)] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport(User)] static extern bool IsWindowVisible(IntPtr window);
        [DllImport(User, SetLastError = true)] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport(User, ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr CreateWindowExW(uint exStyle, string className, string title, uint style,
            int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport(User, SetLastError = true)]
        static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport(User, SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dstDC, ref Point dst, ref Size extent,
            IntPtr srcDC, ref Point src, uint colorKey, ref Blend blend, uint flags);
        [DllImport(User)] static extern bool DestroyWindow(IntPtr window);
        [DllImport(User, SetLastError = true)] static extern IntPtr CreatePopupMenu();
        [DllImport(User, ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool AppendMenuW(IntPtr menu, uint flags, UIntPtr id, string text);
        [DllImport(User, ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool AppendMenuW(IntPtr menu, uint flags, IntPtr submenu, string text);
        [DllImport(User, SetLastError = true)]
        static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr owner, IntPtr parameters);
        [DllImport(User)] static extern bool DestroyMenu(IntPtr menu);
        [DllImport(Gdi, SetLastError = true)] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport(Gdi, SetLastError = true)]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header, uint usage,
            out IntPtr bits, IntPtr section, uint offset);
        [DllImport(Gdi, SetLastError = true)] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport(Gdi, SetLastError = true)] static extern bool DeleteObject(IntPtr obj);
        [DllImport(Gdi)] static extern bool DeleteDC(IntPtr dc);
    }
}
