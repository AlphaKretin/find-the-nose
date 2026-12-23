using Dalamud.Game.Gui.NamePlate;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FindTheNose.Core;
using Lumina.Excel.Sheets;

namespace FindTheNose;

/// <summary>Replaces the quest icons above NPCs.</summary>
internal sealed class NamePlateIcons : IDisposable
{
    private readonly INamePlateGui namePlateGui;
    private readonly IconSwap swap;
    private readonly ILookup<uint, uint> questsByIssuer;
    private readonly ILookup<uint, uint> questsByParticipant;

    public NamePlateIcons(INamePlateGui namePlateGui, IDataManager dataManager, List<Quest> quests)
    {
        this.namePlateGui = namePlateGui;
        swap = UnlockQuests.CreateIconSwap(dataManager, type => (type.NpcIconAvailable, type.NpcIconInvalid));
        questsByIssuer = quests.ToLookup(quest => quest.IssuerStart.RowId, quest => quest.RowId);
        questsByParticipant = quests
            .SelectMany(quest => quest.QuestListenerParams
                .Select(listener => listener.Listener)
                .Append(quest.TargetEnd.RowId)
                .Where(id => id != 0)
                .Distinct()
                .Select(id => (NpcId: id, QuestId: quest.RowId)))
            .ToLookup(pair => pair.NpcId, pair => pair.QuestId);

        // The game resets marker icons every frame, so OnNamePlateUpdate wouldn't run often enough.
        namePlateGui.OnDataUpdate += OnDataUpdate;
    }

    public void Dispose()
    {
        namePlateGui.OnDataUpdate -= OnDataUpdate;
    }

    private void OnDataUpdate(INamePlateUpdateContext context, IReadOnlyList<INamePlateUpdateHandler> handlers)
    {
        foreach (var handler in handlers)
        {
            if (swap.Replace((uint)handler.MarkerIconId) is { } icon
                && handler.GameObject is { } npc
                && HasUnlockQuest(npc.BaseId))
            {
                handler.MarkerIconId = (int)icon;
            }
        }
    }

    private unsafe bool HasUnlockQuest(uint npcId)
    {
        return questsByIssuer[npcId].Any(id => !QuestManager.IsQuestComplete(id))
            || questsByParticipant[npcId].Any(id => QuestManager.Instance()->IsQuestAccepted(id));
    }
}
