using System.Collections.Generic;
using Dalamud.Configuration;
using Dalamud.Plugin;
using WhoWasThat.Core;

namespace WhoWasThat;

public sealed class Configuration : IPluginConfiguration
{
    private IDalamudPluginInterface? pluginInterface;

    public int Version { get; set; } = 1;
    public Dictionary<ulong, List<NameRecord>> History { get; set; } = [];
    public bool NotifyRenames { get; set; }

    public static Configuration Load(IDalamudPluginInterface pluginInterface)
    {
        var configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        configuration.pluginInterface = pluginInterface;
        return configuration;
    }

    public void Save() => pluginInterface?.SavePluginConfig(this);
}
