//https://github.com/justcoding121/windows-user-action-hook
using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Threading;

namespace TqkLibrary.WinApi.HookEvents
{
    /// <summary>
    /// 
    /// </summary>
    public abstract class BaseHook : IHook
    {
        /// <summary>
        /// 
        /// </summary>
        internal static FreeLibrarySafeHandle GetUser32Module()
        {
            return PInvoke.GetModuleHandle("user32");
        }



        private UnhookWindowsHookExSafeHandle? _windowsHookExHandle;
        /// <summary>
        /// 
        /// </summary>
        internal UnhookWindowsHookExSafeHandle? WindowsHookExHandle
        {
            get { return _windowsHookExHandle; }
            set
            {
                _windowsHookExHandle = value;
            }
        }


        /// <summary>
        /// 
        /// </summary>
        ~BaseHook()
        {
            UnHook();
        }
        /// <summary>
        /// 
        /// </summary>
        public void Dispose()
        {
            UnHook();
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// 
        /// </summary>
        public abstract void SetupHook();
        /// <summary>
        /// 
        /// </summary>
        public void UnHook()
        {
            if (_windowsHookExHandle is not null &&
               !_windowsHookExHandle.IsClosed &&
               !_windowsHookExHandle.IsInvalid)
                _windowsHookExHandle.Dispose();
            _windowsHookExHandle = null;
        }

        internal void SetWindowsHookExHandle(UnhookWindowsHookExSafeHandle handle)
        {
            if (handle.IsInvalid)
            {
                int error = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                handle.Dispose();
                throw new Win32Exception(error);
            }
            WindowsHookExHandle = handle;
        }

        // Su kien duoc day qua mot hang doi va xu ly tuan tu (mot consumer tai mot thoi diem)
        // de handler nhan dung thu tu va khong bi goi song song.
        private readonly ConcurrentQueue<Action> _pendingEvents = new ConcurrentQueue<Action>();
        private int _isDraining = 0;
        internal void EnqueueEvent(Action action)
        {
            _pendingEvents.Enqueue(action);
            if (Interlocked.CompareExchange(ref _isDraining, 1, 0) == 0)
                ThreadPool.QueueUserWorkItem(_ => DrainEvents());
        }
        private void DrainEvents()
        {
            while (true)
            {
                try
                {
                    while (_pendingEvents.TryDequeue(out Action? action))
                        action();
                }
                finally
                {
                    // nha co ke ca khi handler nem exception de co khong bi ket.
                    Volatile.Write(ref _isDraining, 0);
                }
                if (_pendingEvents.IsEmpty || Interlocked.CompareExchange(ref _isDraining, 1, 0) != 0)
                    return;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="nCode"></param>
        /// <param name="wParam"></param>
        /// <param name="lParam"></param>
        /// <returns></returns>
        internal virtual LRESULT HookCallback(int nCode, WPARAM wParam, LPARAM lParam)
        {
            return PInvoke.CallNextHookEx(WindowsHookExHandle, nCode, wParam, lParam);
        }
    }
}