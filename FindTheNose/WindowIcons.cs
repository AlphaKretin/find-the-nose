using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FindTheNose.Core;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace FindTheNose;

/// <summary>Replaces the quest icons in the journal, duty list and quest accept window.</summary>
/// <remarks>
/// These windows don't expose which quest a row is for, so an icon is matched to the quest title
/// beside it.
/// </remarks>
internal sealed unsafe class WindowIcons : IDisposable
{
    private static readonly string[] AddonNames = ["Journal", "JournalDetail", "JournalAccept", "_ToDoList"];

    // Sidequest and feature quest icons, in the small and large styles. No sheet links them.
    private static readonly IconSwap Swap = new([(61411, 61419), (61421, 61424)], 0);

    private readonly IAddonLifecycle addonLifecycle;
    private readonly IGameGui gameGui;
    private readonly List<string> questNames;

    public WindowIcons(IAddonLifecycle addonLifecycle, IGameGui gameGui, List<Quest> quests)
    {
        this.addonLifecycle = addonLifecycle;
        this.gameGui = gameGui;
        questNames = [.. quests.Select(quest => quest.Name.ExtractText())];

        // Scrolling refills rows without a refresh event, so this checks before every draw.
        addonLifecycle.RegisterListener(AddonEvent.PreDraw, AddonNames, OnPreDraw);
    }

    public void Dispose()
    {
        addonLifecycle.UnregisterListener(AddonEvent.PreDraw, AddonNames, OnPreDraw);

        foreach (var name in AddonNames)
        {
            var addon = gameGui.GetAddonByName<AtkUnitBase>(name);
            if (addon != null)
            {
                ConvertIcons(&addon->UldManager, Swap.Restore);
            }
        }
    }

    private void OnPreDraw(AddonEvent type, AddonArgs args)
    {
        var addon = (AtkUnitBase*)args.Addon.Address;
        ConvertIcons(&addon->UldManager, Swap.Replace);
    }

    /// <summary>Converts the icon in each component that also holds a matching quest title.</summary>
    /// <returns>
    /// The component's only convertible icon if it has no text, since the title may be in the parent.
    /// </returns>
    private AtkImageNode* ConvertIcons(AtkUldManager* component, Func<uint, uint?> convert)
    {
        AtkImageNode* icon = null;
        var iconCount = 0;
        var hasText = false;

        foreach (var pointer in component->Nodes)
        {
            var node = pointer.Value;
            if (node == null || !node->IsVisible())
            {
                continue;
            }

            AtkImageNode* found = null;
            if (node->Type == NodeType.Image)
            {
                var image = (AtkImageNode*)node;
                found = convert(GetIconId(image)) != null ? image : null;
            }
            else if (node->Type == NodeType.Text)
            {
                hasText |= !((AtkTextNode*)node)->NodeText.IsEmpty;
            }
            else if (node->GetComponent() is var child && child != null)
            {
                found = ConvertIcons(&child->UldManager, convert);
            }

            if (found != null)
            {
                icon = found;
                iconCount++;
            }
        }

        if (iconCount != 1)
        {
            return null;
        }

        if (!hasText)
        {
            return icon;
        }

        if (HasQuestTitle(component) && convert(GetIconId(icon)) is { } iconId)
        {
            icon->LoadIconTexture(iconId, 0);
        }

        return null;
    }

    private bool HasQuestTitle(AtkUldManager* component)
    {
        foreach (var pointer in component->Nodes)
        {
            var node = pointer.Value;
            if (node == null || node->Type != NodeType.Text || !node->IsVisible())
            {
                continue;
            }

            // The title can share its text with other details, such as the quest's level.
            var text = new ReadOnlySeStringSpan(((AtkTextNode*)node)->NodeText.AsSpan()).ExtractText();
            if (questNames.Exists(name => text.Contains(name, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    internal static uint GetIconId(AtkImageNode* image)
    {
        var parts = image->PartsList;
        if (parts == null || image->PartId >= parts->PartCount)
        {
            return 0;
        }

        var asset = parts->Parts[image->PartId].UldAsset;
        if (asset == null
            || asset->AtkTexture.TextureType != TextureType.Resource
            || asset->AtkTexture.Resource == null)
        {
            return 0;
        }

        return asset->AtkTexture.Resource->IconId;
    }
}
