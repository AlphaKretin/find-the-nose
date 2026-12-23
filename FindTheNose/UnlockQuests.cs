using Dalamud.Plugin.Services;
using FindTheNose.Core;
using Lumina.Excel.Sheets;

namespace FindTheNose;

internal static class UnlockQuests
{
    /// <summary>"Tricks and Stones", which unlocks the Moogle allied society.</summary>
    private const uint UnlockQuestId = 67856;

    private const uint SidequestIconType = 1;
    private const uint MainScenarioIconType = 3;
    private const uint FeatureIconType = 8;

    public static List<Quest> Load(IDataManager dataManager)
    {
        var sheet = dataManager.GetExcelSheet<Quest>();
        return [.. QuestChain.FindSidequests(UnlockQuestId, id => ToNode(sheet.GetRow(id))).Select(sheet.GetRow)];
    }

    /// <summary>Builds a swap from sidequest icons to feature quest icons.</summary>
    /// <param name="getSets">Picks the first icon of the available and locked sets.</param>
    public static IconSwap CreateIconSwap(
        IDataManager dataManager,
        Func<EventIconType, (uint Available, uint Locked)> getSets)
    {
        var sheet = dataManager.GetExcelSheet<EventIconType>();
        var sidequest = sheet.GetRow(SidequestIconType);
        var from = getSets(sidequest);
        var to = getSets(sheet.GetRow(FeatureIconType));
        return new([(from.Available, to.Available), (from.Locked, to.Locked)], sidequest.IconRange);
    }

    private static QuestNode ToNode(Quest quest)
    {
        var kind = quest.EventIconType.RowId switch
        {
            SidequestIconType => QuestKind.Sidequest,
            MainScenarioIconType => QuestKind.MainScenario,
            _ => QuestKind.Other,
        };
        return new(kind, [.. quest.PreviousQuest.Select(previous => previous.RowId).Where(id => id != 0)]);
    }
}
