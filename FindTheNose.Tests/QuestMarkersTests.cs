using FindTheNose.Core;
using NUnit.Framework;

namespace FindTheNose.Tests;

public class QuestMarkersTests
{
    private const uint Yellow = 100;
    private const uint Blue = 500;

    private static readonly IconSwap Swap = new([(Yellow, Blue)], 6);

    private static readonly QuestMarker[] Quests =
    [
        new(364.095f, 678.034f, Yellow, IsUnlock: true),
        new(363.241f, 678.431f, Yellow, IsUnlock: false),
        new(-47.04f, 165.971f, Blue, IsUnlock: false),
    ];

    [TestCase(Yellow, 5825, 10848, ExpectedResult = Blue, Description = "Unlock quest")]
    [TestCase(Yellow + 2, 5825, 10848, ExpectedResult = Blue + 2, Description = "Keeps the icon's state")]
    [TestCase(Blue, 5825, 10848, ExpectedResult = null, Description = "Already replaced")]
    [TestCase(Yellow, 5811, 10854, ExpectedResult = null, Description = "Another quest under a yalm away")]
    [TestCase(Blue, 5811, 10854, ExpectedResult = Yellow, Description = "Reused marker")]
    [TestCase(Blue, -752, 2655, ExpectedResult = null, Description = "Real feature quest")]
    [TestCase(Blue, 0, 0, ExpectedResult = null, Description = "No quest there")]
    public uint? ConvertsByPosition(uint iconId, int x, int z)
    {
        return QuestMarkers.Convert(Quests, Swap, iconId, x / 16f, z / 16f);
    }

    [Test]
    public void PrefersTheUnlockQuestAtASharedPosition()
    {
        QuestMarker[] quests = [new(1, 1, Yellow, IsUnlock: false), new(1, 1, Yellow + 1, IsUnlock: true)];

        Assert.That(QuestMarkers.Convert(quests, Swap, Yellow, 1, 1), Is.EqualTo(Blue));
    }
}
