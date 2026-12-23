using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FindTheNose.Core;
using Lumina.Excel.Sheets;
using Map = FFXIVClientStructs.FFXIV.Client.Game.UI.Map;
using MarkerInfo = FFXIVClientStructs.FFXIV.Client.Game.UI.MarkerInfo;

namespace FindTheNose;

/// <summary>Replaces the quest icons drawn on the map and minimap.</summary>
/// <remarks>
/// This changes the drawn icons and not the game's marker data. With changed data, the game no
/// longer recognises a nearby quest NPC as already marked, and adds a second marker for it.
/// </remarks>
internal sealed unsafe class MapIcons : IDisposable
{
    private const string MinimapName = "_NaviMap";
    private const string MapName = "AreaMap";

    /// <summary>Marker coordinates are stored in fractions of a yalm.</summary>
    private const float MarkerUnitsPerYalm = 16;

    private const uint MinimapIconNodeId = 3;
    private const uint MapIconNodeId = 5;

    // The map's marker nodes have consecutive IDs, in the same order as part of its marker array.
    private const uint FirstMapNodeId = 50000;
    private const int FirstMapMarkerIndex = 64;

    private readonly IAddonLifecycle addonLifecycle;
    private readonly IGameGui gameGui;
    private readonly IconSwap swap;
    private readonly HashSet<ushort> questIds;
    private readonly List<QuestMarker> questMarkers = [];

    public MapIcons(IAddonLifecycle addonLifecycle, IGameGui gameGui, IDataManager dataManager, List<Quest> quests)
    {
        this.addonLifecycle = addonLifecycle;
        this.gameGui = gameGui;
        swap = UnlockQuests.CreateIconSwap(dataManager, type => (type.MapIconAvailable, type.MapIconInvalid));
        questIds = [.. quests.Select(quest => ToShortId(quest.RowId))];

        addonLifecycle.RegisterListener(AddonEvent.PreDraw, MinimapName, OnMinimapPreDraw);
        addonLifecycle.RegisterListener(AddonEvent.PreDraw, MapName, OnMapPreDraw);
    }

    /// <summary>Returns the icon to change a marker to, or null to leave it alone.</summary>
    private delegate uint? IconConverter(uint iconId, float x, float z);

    public void Dispose()
    {
        addonLifecycle.UnregisterListener(AddonEvent.PreDraw, MinimapName, OnMinimapPreDraw);
        addonLifecycle.UnregisterListener(AddonEvent.PreDraw, MapName, OnMapPreDraw);

        var minimap = gameGui.GetAddonByName<AddonNaviMap>(MinimapName);
        if (minimap != null)
        {
            ConvertMinimap(minimap, RestoreIcon);
        }

        var map = gameGui.GetAddonByName<AddonAreaMap>(MapName);
        if (map != null)
        {
            ConvertMap(map, RestoreIcon);
        }
    }

    private void OnMinimapPreDraw(AddonEvent type, AddonArgs args)
    {
        ConvertMinimap((AddonNaviMap*)args.Addon.Address, ReplaceIcon);
    }

    private void OnMapPreDraw(AddonEvent type, AddonArgs args)
    {
        ConvertMap((AddonAreaMap*)args.Addon.Address, ReplaceIcon);
    }

    private uint? ReplaceIcon(uint iconId, float x, float z)
    {
        return QuestMarkers.Convert(questMarkers, swap, iconId, x, z);
    }

    /// <summary>Restores only unlock quests, as other quests can have the same icon by right.</summary>
    private uint? RestoreIcon(uint iconId, float x, float z)
    {
        return swap.Restore(iconId) is { } original && QuestMarkers.Convert(questMarkers, swap, original, x, z) == iconId
            ? original
            : null;
    }

    private void ConvertMinimap(AddonNaviMap* addon, IconConverter convert)
    {
        LoadQuestMarkers(AgentMap.Instance()->CurrentMapId);
        foreach (ref var marker in addon->NaviMap.NaviMapMarkers)
        {
            ConvertNode(
                marker.ComponentNode,
                MinimapIconNodeId,
                marker.X / MarkerUnitsPerYalm,
                marker.Y / MarkerUnitsPerYalm,
                convert);
        }
    }

    private void ConvertMap(AddonAreaMap* addon, IconConverter convert)
    {
        var agent = AgentMap.Instance();
        var component = addon->ComponentMap;
        if (component == null || agent->SelectedMapSizeFactor == 0)
        {
            return;
        }

        LoadQuestMarkers(agent->SelectedMapId);

        // Unlike the minimap's, these coordinates include the map's own scale.
        var unitsPerYalm = MarkerUnitsPerYalm * agent->SelectedMapSizeFactor / 100f;
        var markers = addon->AreaMap.Markers;
        foreach (var pointer in component->UldManager.Nodes)
        {
            var node = pointer.Value;
            if (node == null || node->NodeId < FirstMapNodeId)
            {
                continue;
            }

            var index = node->NodeId - FirstMapNodeId + FirstMapMarkerIndex;
            if (index < markers.Length)
            {
                ref var marker = ref markers[(int)index];
                ConvertNode(node, MapIconNodeId, marker.X / unitsPerYalm, marker.Y / unitsPerYalm, convert);
            }
        }
    }

    private static void ConvertNode(void* markerNode, uint iconNodeId, float x, float z, IconConverter convert)
    {
        var node = (AtkResNode*)markerNode;

        // Hidden nodes count too, or one could keep a replaced icon after the plugin unloads.
        var component = node == null ? null : node->GetComponent();
        var image = component == null ? null : (AtkImageNode*)component->GetImageNodeById(iconNodeId);
        if (image != null && convert(WindowIcons.GetIconId(image), x, z) is { } iconId)
        {
            image->LoadIconTexture(iconId, 0);
        }
    }

    /// <summary>Collects the quests that the game marks on a map.</summary>
    private void LoadQuestMarkers(uint mapId)
    {
        questMarkers.Clear();
        var map = Map.Instance();
        if (map == null)
        {
            return;
        }

        foreach (ref var marker in map->QuestMarkers)
        {
            AddQuestMarkers(ref marker, mapId);
        }

        foreach (ref var marker in map->UnacceptedQuestMarkers)
        {
            AddQuestMarkers(ref marker, mapId);
        }
    }

    private void AddQuestMarkers(ref MarkerInfo marker, uint mapId)
    {
        var isUnlock = questIds.Contains(ToShortId(marker.ObjectiveId));
        foreach (ref var data in marker.MarkerData.AsSpan())
        {
            if (data.MapId == mapId)
            {
                questMarkers.Add(new(data.Position.X, data.Position.Z, data.IconId, isUnlock));
            }
        }
    }

    /// <summary>
    /// Drops the upper half of a quest ID, which the sheet always sets but the game's own structures
    /// often leave out.
    /// </summary>
    private static ushort ToShortId(uint questId)
    {
        return (ushort)questId;
    }
}
