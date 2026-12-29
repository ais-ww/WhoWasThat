using System;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace WhoWasThat.Core;

public static class LodestoneSearch
{
    private const string Host = "https://eu.finalfantasyxiv.com";
    private const int Attempts = 4;

    private static readonly Regex Entry = new(
        """href="/lodestone/character/(\d+)/" class="entry__link".*?<p class="entry__name">([^<]*)</p><p class="entry__world">(?:<i[^>]*></i>)?([^<\[]*?) \[""");

    public static string SearchUrl(string name, string world) =>
        $"{Host}/lodestone/character/?q={Uri.EscapeDataString(name)}&worldname={Uri.EscapeDataString(world)}";

    public static async Task<string> Resolve(Func<string, Task<string>> fetch, Func<TimeSpan, Task> wait, string name, string world)
    {
        var search = SearchUrl(name, world);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return FindProfile(await fetch(search), name, world) ?? search;
            }
            catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.TooManyRequests && attempt < Attempts)
            {
                await wait(TimeSpan.FromSeconds(2 * attempt));
            }
        }
    }

    public static string? FindProfile(string html, string name, string world)
    {
        foreach (Match match in Entry.Matches(html))
        {
            if (string.Equals(WebUtility.HtmlDecode(match.Groups[2].Value), name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(match.Groups[3].Value, world, StringComparison.OrdinalIgnoreCase))
                return $"{Host}/lodestone/character/{match.Groups[1].Value}/";
        }

        return null;
    }
}
