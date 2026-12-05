using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using Windows.Win32.Graphics.Dwm;

namespace TqkLibrary.WinApi.Helpers
{
    /// <summary>
    /// 
    /// </summary>
    public class WindowHelper
    {
        /// <summary>
        /// 
        /// </summary>
        public IntPtr WindowHandle { get; }

        internal HWND HWND { get; }

        const uint SMTO_ABORTIFHUNG = 0x0002;
        const uint SendMessageTimeoutMs = 1000;
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", SetLastError = true)]
        static extern IntPtr SendMessageTimeoutNative(IntPtr hWnd, uint msg, UIntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);
        nint SendMessageWithTimeout(uint msg, nuint wParam, nint lParam)
        {
            if (SendMessageTimeoutNative(WindowHandle, msg, wParam, lParam, SMTO_ABORTIFHUNG, SendMessageTimeoutMs, out UIntPtr result) == IntPtr.Zero)
                return 0;
            return (nint)(nuint)result;
        }

        /// <summary>
        /// 
        /// </summary>
        public unsafe Rectangle? GetArea()
        {
            RECT rect;
            HRESULT hr = PInvoke.DwmGetWindowAttribute(HWND, DWMWINDOWATTRIBUTE.DWMWA_EXTENDED_FRAME_BOUNDS, &rect, (uint)sizeof(RECT));
            if (hr.Succeeded)
                return rect;
            if (PInvoke.GetWindowRect(HWND, out rect))
            {
                return new global::System.Drawing.Rectangle(rect.left, rect.top, rect.Width, rect.Height);
            }
            return null;
        }

        /// <summary>
        /// 
        /// </summary>
        public unsafe string Title
        {
            get
            {
                //window title 
                int maxLength = PInvoke.GetWindowTextLength(HWND);
                if (maxLength > 0)
                {
                    char[] text = new char[maxLength + 1];
                    int finalLength = 0;
                    fixed (char* textPtr = text)
                    {
                        finalLength = PInvoke.GetWindowText(HWND, textPtr, maxLength + 1);
                        if (finalLength > 0)
                        {
                            return new string(text, 0, finalLength);
                        }
                    }
                }

                //from control of another process
                //https://stackoverflow.com/a/7740920/5034139
                // SendMessageTimeout + SMTO_ABORTIFHUNG: cua so dich bi treo thi khong treo theo
                nint titleSize = SendMessageWithTimeout(PInvoke.WM_GETTEXTLENGTH, 0, 0);
                if (titleSize > 0)
                {
                    char[] text = new char[titleSize + 1];
                    nint finalLength = 0;
                    fixed (char* textPtr = text)
                    {
                        finalLength = SendMessageWithTimeout(PInvoke.WM_GETTEXT, (nuint)text.Length, (IntPtr)textPtr);
                        if (finalLength > 0)
                        {
                            return new string(text, 0, (int)finalLength);
                        }
                    }
                }

                return string.Empty;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public unsafe string ClassName
        {
            get
            {
                char[] text = new char[129];
                int finalLength = 0;
                fixed (char* textPtr = text)
                {
                    finalLength = PInvoke.GetClassName(HWND, textPtr, text.Length);
                    if (finalLength == 0)
                    {
                        return string.Empty;
                    }
                }
                return new string(text, 0, finalLength);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public bool IsWindowVisible
        {
            get
            {
                return PInvoke.IsWindowVisible(HWND);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public bool IsWindowUnicode
        {
            get
            {
                return PInvoke.IsWindowUnicode(HWND);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public bool IsWindow
        {
            get
            {
                return PInvoke.IsWindow(HWND);
            }
        }

        /// <summary>
        /// Determines whether the specified window is minimized (iconic).
        /// </summary>
        public bool IsIconic
        {
            get
            {
                return PInvoke.IsIconic(HWND);
            }
        }

        /// <summary>
        /// Examines the Z order of the child windows associated with the specified parent window and retrieves a handle to the child window at the top of the Z order.
        /// </summary>
        public WindowHelper? GetTopWindow
        {
            get
            {
                IntPtr handle = PInvoke.GetTopWindow(HWND);
                if (handle == IntPtr.Zero) return null;
                return new WindowHelper(handle);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public WindowHelper? ParentWindow
        {
            get
            {
                IntPtr handle = PInvoke.GetParent(HWND);
                if (handle == IntPtr.Zero) return null;
                return new WindowHelper(handle);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public IEnumerable<WindowHelper> ChildrenWindows
        {
            get
            {
                foreach (HWND item in HWND.GetChildWindows())
                {
                    IntPtr handle = PInvoke.GetParent(item);
                    if (handle == WindowHandle)
                    {
                        yield return new WindowHelper(item);
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public IEnumerable<WindowHelper> AllChildrenWindows
        {
            get
            {
                foreach (HWND item in HWND.GetChildWindows())
                {
                    yield return new WindowHelper(item);
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public unsafe ProcessHelper? Process
        {
            get
            {
                //System.win
                uint ProcessId = 0;
                uint res = PInvoke.GetWindowThreadProcessId(HWND, &ProcessId);
                if (res != 0)
                {
                    return new ProcessHelper(ProcessId);
                }
                return null;
            }
        }




        /// <summary>
        /// 
        /// </summary>
        /// <param name="windowHandle"></param>
        public WindowHelper(IntPtr windowHandle)
        {
            WindowHandle = windowHandle;
            HWND = new HWND(windowHandle);
        }




        /// <summary>
        /// 
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public override bool Equals(object? obj)
        {
            if (obj is WindowHelper windowHelper)
            {
                return windowHelper.WindowHandle == WindowHandle;
            }
            return base.Equals(obj);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public override int GetHashCode()
        {
            return WindowHandle.GetHashCode();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return $"{nameof(WindowHandle)}:{WindowHandle}, {nameof(Title)}: '{Title}', {nameof(ClassName)}: '{ClassName}'";
        }






        /// <summary>
        /// 
        /// </summary>
        public enum GetAncestorFlags : uint
        {
            /// <summary>
            /// Retrieves the parent window. This does not include the owner, as it does with the <see cref="ParentWindow"/> function.
            /// </summary>
            GA_PARENT = 1U,
            /// <summary>
            /// Retrieves the root window by walking the chain of parent windows.
            /// </summary>
            GA_ROOT = 2U,
            /// <summary>
            /// Retrieves the owned root window by walking the chain of parent and owner windows returned by <see cref="ParentWindow"/>.
            /// </summary>
            GA_ROOTOWNER = 3U,
        }
        /// <summary>
        /// Retrieves the handle to the ancestor of the specified window.
        /// </summary>
        /// <param name="getAncestorFlags">The ancestor to be retrieved. This parameter can be one of the following values.</param>
        /// <returns>The return value is the handle to the ancestor window.</returns>
        public WindowHelper? GetAncestor(GetAncestorFlags getAncestorFlags)
        {
            IntPtr handle = PInvoke.GetAncestor(HWND, (GET_ANCESTOR_FLAGS)getAncestorFlags);
            if (handle == IntPtr.Zero) return null;
            return new WindowHelper(handle);
        }



        /// <summary>
        /// 
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="wParam"></param>
        /// <param name="lParam"></param>
        /// <returns></returns>
        public nint SendMessage(uint msg, nuint wParam, nint lParam)
        {
            return PInvoke.SendMessage(HWND, msg, (WPARAM)wParam, (LPARAM)lParam);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="wParam"></param>
        /// <param name="lParam"></param>
        /// <returns></returns>
        public nint PostMessage(uint msg, nuint wParam, nint lParam)
        {
            return PInvoke.PostMessage(HWND, msg, (WPARAM)wParam, (LPARAM)lParam);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public bool SetWindowText(string text)
        {
            return PInvoke.SetWindowText(HWND, text);
        }

#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
        public enum SHOW_WINDOW_CMD
        {
            SW_HIDE = 0,
            SW_SHOWNORMAL = 1,
            SW_NORMAL = 1,
            SW_SHOWMINIMIZED = 2,
            SW_SHOWMAXIMIZED = 3,
            SW_MAXIMIZE = 3,
            SW_SHOWNOACTIVATE = 4,
            SW_SHOW = 5,
            SW_MINIMIZE = 6,
            SW_SHOWMINNOACTIVE = 7,
            SW_SHOWNA = 8,
            SW_RESTORE = 9,
            SW_SHOWDEFAULT = 10,
            SW_FORCEMINIMIZE = 11,
            SW_MAX = 11,
        }
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member
        /// <summary>
        /// Sets the specified window's show state.
        /// </summary>
        /// <param name="nCmdShow">Controls how the window is to be shown. This parameter is ignored the first time an application calls ShowWindow, if the program that launched the application provides a STARTUPINFO structure. Otherwise, the first time ShowWindow is called, the value should be the value obtained by the WinMain function in its nCmdShow parameter. In subsequent calls, this parameter can be one of the following values.</param>
        /// <returns></returns>
        public bool ShowWindow(SHOW_WINDOW_CMD nCmdShow)
        {
            return PInvoke.ShowWindow(HWND, (Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD)nCmdShow);
        }

        /// <summary>
        /// 
        /// </summary>
        public bool IsAltTabWindow => _CheckIsAltTabWindow(ShellWindow);
        unsafe bool _CheckIsAltTabWindow(WindowHelper shellWindow)
        {
            if (this == shellWindow) return false;
            if (!this.IsWindowVisible) return false;


            // 1. Kiểm tra Cloaked (Dành cho các ứng dụng Universal App/Virtual Desktops)
            UInt32 cloaked = 0;
            HRESULT hr = PInvoke.DwmGetWindowAttribute(this.HWND, DWMWINDOWATTRIBUTE.DWMWA_CLOAKED, &cloaked, sizeof(UInt32));
            // Nếu cửa sổ bị Cloaked bởi Shell (đang ở Desktop khác chẳng hạn) thì ẩn
            if (hr.Succeeded && cloaked != 0) return false;
            if (hr.Succeeded && cloaked == PInvoke.DWM_CLOAKED_SHELL) return false;


            //int style = PInvoke.GetWindowLong(hwnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE);
            int exStyle = PInvoke.GetWindowLong(this.HWND, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOOLWINDOW) != 0) return false;//Tool windows không bao giờ hiện trong Alt-Tab

            HWND owner = PInvoke.GetWindow(this.HWND, GET_WINDOW_CMD.GW_OWNER);
            bool isTopLevel = this.GetAncestor(GetAncestorFlags.GA_ROOT) == this;
            bool hasAppWindow = (exStyle & (int)WS_EX_APPWINDOW) != 0;
            if (isTopLevel)
            {
                if (owner != HWND.Null && !hasAppWindow) return false;
            }
            else
            {
                return false;
            }


            if (string.IsNullOrWhiteSpace(this.Title)) return false;

            return true;
        }











        /// <summary>
        /// 
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static bool operator ==(WindowHelper? a, WindowHelper? b)
        {
            if (a is null && b is null)
                return true;
            if (ReferenceEquals(a, b))
                return true;

            if (a is not null && b is not null)
            {
                return a.WindowHandle == b.WindowHandle;
            }
            return false;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static bool operator !=(WindowHelper? a, WindowHelper b)
        {
            return !(a == b);
        }


        /// <summary>
        /// 
        /// </summary>
        public static IReadOnlyList<WindowHelper> AllWindows
        {
            get
            {
                return Extensions.EnumWindows()
                    .Select(x => new WindowHelper(x))
                    .ToList();
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static WindowHelper? FocusWindow
        {
            get
            {
                HWND hwnd = PInvoke.GetFocus();
                if (hwnd.IsNull) return null;
                return new WindowHelper(hwnd);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static WindowHelper? ActiveWindow
        {
            get
            {
                HWND hwnd = PInvoke.GetActiveWindow();
                if (hwnd.IsNull) return null;
                return new WindowHelper(hwnd);
            }
        }
        /// <summary>
        /// 
        /// </summary>
        public static WindowHelper ShellWindow => new WindowHelper(PInvoke.GetShellWindow());

        const int WS_DISABLED = 0x08000000;
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_APPWINDOW = 0x00040000;
        /// <summary>
        /// 
        /// </summary>
        public static unsafe IEnumerable<WindowHelper> AllAltTabWindows
        {
            get
            {
                WindowHelper shellWindow = ShellWindow;
                return AllWindows.Where(x => x._CheckIsAltTabWindow(shellWindow));
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="point"></param>
        /// <returns></returns>
        public static WindowHelper? GetWindowFromPoint(Point point)
        {
            HWND hwnd = PInvoke.WindowFromPoint(point);
            if (hwnd.IsNull) return null;
            return new WindowHelper(hwnd);
        }
    }
}
