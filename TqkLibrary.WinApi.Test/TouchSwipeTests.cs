using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Drawing;
using System.Threading.Tasks;

namespace TqkLibrary.WinApi.Test
{
    [TestClass]
    public class TouchSwipeTests
    {
        [TestMethod]
        public async Task ControlTouchSwipeAsync_DurationShorterThanStep_DoesNotThrow()
        {
            // IntPtr.Zero: SendMessage toi NULL hwnd khong lam gi, chi kiem phep tinh buoc
            await IntPtr.Zero.ControlTouchSwipeAsync(new Point(0, 0), new Point(100, 100), duration: 5, step: 10);
        }
    }
}
