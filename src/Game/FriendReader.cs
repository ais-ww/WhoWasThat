using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using WhoWasThat.Core;

namespace WhoWasThat.Game;

internal static class FriendReader
{
    public static unsafe List<Friend> Read()
    {
        var friends = new List<Friend>();
        var list = InfoProxyFriendList.Instance();
        if (list == null)
            return friends;

        var count = list->GetEntryCount();
        for (var i = 0u; i < count; i++)
        {
            var entry = list->GetEntry(i);
            if (entry != null)
                friends.Add(new Friend(entry->ContentId, entry->NameString, entry->HomeWorld));
        }

        return friends;
    }
}
