using WhoWasThat.Core;

var failures = 0;
var day = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
var history = new Dictionary<ulong, List<NameRecord>>();

void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}");
    if (!ok) failures++;
}

bool See(string name, uint world = 1, int after = 0, ulong id = 7) =>
    NameHistory.Update(history, [new Friend(id, name, world)], day.AddDays(after));

Check("a new friend is recorded", See("Old Name") && history[7] is [{ Name: "Old Name" }]);
Check("seeing the same name changes nothing", !See("Old Name", after: 1) && history[7] is [{ FirstSeen.Day: 1 }]);
Check("a new name is added after the old one", See("New Name", after: 2) && history[7] is [{ Name: "Old Name" }, { Name: "New Name", FirstSeen.Day: 3 }]);
Check("a world change alone adds no name", See("New Name", world: 2, after: 3) && history[7] is [_, { WorldId: 2, FirstSeen.Day: 3 }]);
Check("taking an old name back is recorded", See("Old Name", world: 2, after: 4) && history[7].Count == 3);
Check("an entry with no name is ignored", !See("", id: 8) && !history.ContainsKey(8));
Check("an entry with no id is ignored", !See("Nobody", id: 0) && !history.ContainsKey(0));
Check("leaving the list keeps the history", !NameHistory.Update(history, [], day) && history[7].Count == 3);

var renames = new List<Rename>();
var seen = new Dictionary<ulong, List<NameRecord>>();
void Look(string name, uint world = 1) => NameHistory.Update(seen, [new Friend(9, name, world)], day, renames);

Look("First");
Look("First", world: 2);
Check("a new friend or a world change is not a rename", renames.Count == 0);
Look("Second", world: 2);
Look("Second", world: 2);
Check("a rename is reported once", renames is [{ OldName: "First", NewName: "Second" }]);

static string Entry(string id, string name, string world) =>
    $"""<div class="entry"><a href="/lodestone/character/{id}/" class="entry__link"><p class="entry__name">{name}</p><p class="entry__world"><i class="xiv-lds js__tooltip" data-tooltip="Home World"></i>{world} [Chaos]</p></a></div>""";

var page = Entry("1", "Sample Personson", "Phantom") + "\n" + Entry("2", "Sample Person", "Omega") + "\n" + Entry("3", "Sample Person", "Phantom") + "\n" + Entry("4", "O&#39;Sample Person", "Phantom");

Check("the profile with the exact name and world is picked", LodestoneSearch.FindProfile(page, "Sample Person", "Phantom") == "https://eu.finalfantasyxiv.com/lodestone/character/3/");
Check("apostrophes in names are matched", LodestoneSearch.FindProfile(page, "O'Sample Person", "Phantom")?.EndsWith("/4/") == true);
Check("nobody found gives no profile", LodestoneSearch.FindProfile(page, "Missing Person", "Phantom") is null);
Check("the search address is escaped", LodestoneSearch.SearchUrl("Sample Person", "Phantom").EndsWith("?q=Sample%20Person&worldname=Phantom"));

var waits = new List<double>();
Task Wait(TimeSpan time)
{
    waits.Add(time.TotalSeconds);
    return Task.CompletedTask;
}

var refusals = 2;
Task<string> Busy(string url) => refusals-- > 0
    ? Task.FromException<string>(new HttpRequestException("busy", null, System.Net.HttpStatusCode.TooManyRequests))
    : Task.FromResult(page);

Check("a busy Lodestone is asked again until it answers", (await LodestoneSearch.Resolve(Busy, Wait, "Sample Person", "Phantom")).EndsWith("/3/") && waits is [2, 4]);

waits.Clear();
refusals = 100;
var gaveUp = false;
try
{
    await LodestoneSearch.Resolve(Busy, Wait, "Sample Person", "Phantom");
}
catch (HttpRequestException)
{
    gaveUp = true;
}

Check("a Lodestone that stays busy is given up on", gaveUp && waits is [2, 4, 6]);

return failures == 0 ? 0 : 1;
