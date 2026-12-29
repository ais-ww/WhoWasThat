using System;
using System.Collections.Generic;

namespace WhoWasThat.Core;

public readonly record struct Friend(ulong Id, string Name, uint WorldId);

public sealed record NameRecord(string Name, uint WorldId, DateTime FirstSeen);

public readonly record struct Rename(string OldName, string NewName);

public static class NameHistory
{
    public static bool Update(Dictionary<ulong, List<NameRecord>> history, IEnumerable<Friend> friends, DateTime now,
        ICollection<Rename>? renames = null)
    {
        var changed = false;
        foreach (var friend in friends)
        {
            if (friend.Id == 0 || friend.Name.Length == 0)
                continue;

            if (!history.TryGetValue(friend.Id, out var names))
                history[friend.Id] = names = [];

            if (names.Count == 0 || names[^1].Name != friend.Name)
            {
                if (names.Count > 0)
                    renames?.Add(new Rename(names[^1].Name, friend.Name));
                names.Add(new NameRecord(friend.Name, friend.WorldId, now));
            }
            else if (names[^1].WorldId != friend.WorldId)
                names[^1] = names[^1] with { WorldId = friend.WorldId };
            else
                continue;

            changed = true;
        }

        return changed;
    }
}
