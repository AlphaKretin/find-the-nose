using FindTheNose.Core;
using NUnit.Framework;

namespace FindTheNose.Tests;

public class IconSwapTests
{
    private static readonly IconSwap Swap = new([(100, 500), (110, 510)], 6);

    [TestCase(100u, 500u)]
    [TestCase(106u, 506u)]
    [TestCase(113u, 513u)]
    public void KeepsTheIconStateBothWays(uint original, uint replacement)
    {
        Assert.Multiple(() =>
        {
            Assert.That(Swap.Replace(original), Is.EqualTo(replacement));
            Assert.That(Swap.Restore(replacement), Is.EqualTo(original));
        });
    }

    [TestCase(0u)]
    [TestCase(99u)]
    [TestCase(107u)]
    [TestCase(500u, Description = "Already replaced")]
    public void IgnoresOtherIcons(uint iconId)
    {
        Assert.That(Swap.Replace(iconId), Is.Null);
    }
}
