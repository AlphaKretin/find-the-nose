using FindTheNose.Core;
using NUnit.Framework;

namespace FindTheNose.Tests;

public class QuestChainTests
{
    [Test]
    public void FollowsEveryBranchAndLeavesOutTheUnlockQuest()
    {
        var quests = new Dictionary<uint, QuestNode>
        {
            [1] = new(QuestKind.Other, [2, 3]),
            [2] = new(QuestKind.Sidequest, [4]),
            [3] = new(QuestKind.Sidequest, [4]),
            [4] = new(QuestKind.Sidequest, []),
        };

        Assert.That(Find(quests), Is.EquivalentTo(new uint[] { 2, 3, 4 }));
    }

    [Test]
    public void StopsAtMainScenarioQuests()
    {
        var quests = new Dictionary<uint, QuestNode>
        {
            [1] = new(QuestKind.Other, [2]),
            [2] = new(QuestKind.Sidequest, [3]),
            [3] = new(QuestKind.MainScenario, [4]),
            [4] = new(QuestKind.Sidequest, []),
        };

        Assert.That(Find(quests), Is.EquivalentTo(new uint[] { 2 }));
    }

    private static HashSet<uint> Find(Dictionary<uint, QuestNode> quests)
    {
        return QuestChain.FindSidequests(1, id => quests[id]);
    }
}
