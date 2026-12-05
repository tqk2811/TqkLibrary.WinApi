using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TqkLibrary.WinApi.Test
{
    [TestClass]
    public class ScriptEngineTests
    {
        [TestMethod]
        public void Eval_ThenDispose_Works()
        {
            using (ScriptEngine engine = new ScriptEngine("jscript"))
            {
                Assert.AreEqual(3, System.Convert.ToInt32(engine.Eval("1+2")));
                Assert.AreEqual(5, System.Convert.ToInt32(engine.Eval("2+3")));
            }
        }

        [TestMethod]
        public void Parse_CallMethod_ThenDispose_Works()
        {
            using (ScriptEngine engine = new ScriptEngine("jscript"))
            {
                ParsedScript parsed = engine.Parse("function add(a,b){return a+b;}");
                Assert.AreEqual(7, System.Convert.ToInt32(parsed.CallMethod("add", 3, 4)));
            }
        }
    }
}
