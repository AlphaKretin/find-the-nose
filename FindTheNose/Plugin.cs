using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace FindTheNose;

public sealed class Plugin : IDalamudPlugin
{
    private readonly NamePlateIcons namePlateIcons;
    private readonly MapIcons mapIcons;
    private readonly WindowIcons windowIcons;

    public Plugin(
        IDataManager dataManager,
        INamePlateGui namePlateGui,
        IAddonLifecycle addonLifecycle,
        IGameGui gameGui,
        IPluginLog log)
    {
        var quests = UnlockQuests.Load(dataManager);
        log.Information("Marking {Count} quests", quests.Count);

        namePlateIcons = new(namePlateGui, dataManager, quests);
        mapIcons = new(addonLifecycle, gameGui, dataManager, quests);
        windowIcons = new(addonLifecycle, gameGui, quests);
    }

    public void Dispose()
    {
        windowIcons.Dispose();
        mapIcons.Dispose();
        namePlateIcons.Dispose();
    }
}
