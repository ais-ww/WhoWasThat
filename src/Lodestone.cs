using System;
using System.Net.Http;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using WhoWasThat.Core;

namespace WhoWasThat;

internal sealed class Lodestone(IPluginLog log) : IDisposable
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public void Dispose() => http.Dispose();

    public void Open(string name, string world) => _ = Task.Run(async () =>
    {
        var url = LodestoneSearch.SearchUrl(name, world);
        try
        {
            url = LodestoneSearch.FindProfile(await http.GetStringAsync(url), name, world) ?? url;
        }
        catch (Exception error)
        {
            log.Warning($"[Who Was That?] {error.Message}");
        }

        Util.OpenLink(url);
    });
}
