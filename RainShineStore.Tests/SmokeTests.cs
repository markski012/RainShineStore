using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RainShineStore.Tests;

[TestClass]
public class SmokeTests
{
    [TestMethod]
    public void BasicAssertionPasses()
    {
        Assert.IsTrue(Environment.CurrentDirectory.Length > 0);
    }
}
