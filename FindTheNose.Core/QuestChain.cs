namespace FindTheNose.Core;

public enum QuestKind
{
    Other,
    Sidequest,
    MainScenario,
}

public sealed record QuestNode(QuestKind Kind, IReadOnlyList<uint> Prerequisites);

public static class QuestChain
{
    /// <summary>
    /// Finds the sidequests needed to unlock a quest. Each branch ends at its first main scenario
    /// quest, which would otherwise lead back to the start of the game.
    /// </summary>
    public static HashSet<uint> FindSidequests(uint unlockQuestId, Func<uint, QuestNode> getQuest)
    {
        var sidequests = new HashSet<uint>();
        var visited = new HashSet<uint>();
        var pending = new Queue<uint>([unlockQuestId]);

        while (pending.TryDequeue(out var questId))
        {
            if (!visited.Add(questId))
            {
                continue;
            }

            var quest = getQuest(questId);
            if (quest.Kind == QuestKind.MainScenario)
            {
                continue;
            }

            if (quest.Kind == QuestKind.Sidequest)
            {
                sidequests.Add(questId);
            }

            foreach (var prerequisite in quest.Prerequisites)
            {
                pending.Enqueue(prerequisite);
            }
        }

        return sidequests;
    }
}
