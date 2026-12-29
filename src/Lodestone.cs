using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using WhoWasThat.Core;

namespace WhoWasThat;

internal sealed class Lodestone(IPluginLog log) : IDisposable
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly ConcurrentDictionary<string, string> profiles = new();

    public void Dispose() => http.Dispose();

    public void Open(string name, string world) => _ = Task.Run(async () =>
    {
        var search = LodestoneSearch.SearchUrl(name, world);
        if (!profiles.TryGetValue(search, out var url))
        {
            url = search;
            try
            {
                url = await LodestoneSearch.Resolve(http.GetStringAsync, Task.Delay, name, world);
                if (url != search)
                    profiles[search] = url;
            }
            catch (Exception error)
            {
                log.Warning($"[Who Was That?] {error.Message}");
            }
        }

        Util.OpenLink(url);
    });
}
