using Microsoft.VisualStudio.TestTools.UnitTesting;
using TqkLibrary.WinApi.Structs;

namespace TqkLibrary.WinApi.Test
{
    [TestClass]
    public class KeyStateTests
    {
        [TestMethod]
        public void IsDown_UsesHighOrderBit()
        {
            Assert.IsTrue(new KeyState(unchecked((short)0x8000)).IsDown);
            Assert.IsTrue(new KeyState(unchecked((short)0xFF81)).IsDown);
            Assert.IsFalse(new KeyState(0x0100).IsDown);
            Assert.IsFalse(new KeyState(0x0001).IsDown);
        }

        [TestMethod]
        public void IsToggled_UsesLowOrderBit()
        {
            Assert.IsTrue(new KeyState(0x0001).IsToggled);
            Assert.IsFalse(new KeyState(unchecked((short)0x8000)).IsToggled);
        }
    }
}
