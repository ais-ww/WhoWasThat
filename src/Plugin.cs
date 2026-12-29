using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using WhoWasThat.Core;
using WhoWasThat.Game;
using WhoWasThat.Windows;
using Lumina.Excel.Sheets;

namespace WhoWasThat;

public sealed class Plugin : IDalamudPlugin
{
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IContextMenu contextMenu;
    private readonly IFramework framework;
    private readonly IPlayerState player;
    private readonly IDataManager data;
    private readonly IChatGui chat;
    private readonly Configuration configuration;
    private readonly WindowSystem windows = new("WhoWasThat");
    private readonly HistoryWindow window;
    private readonly Lodestone lodestone;
    private long nextLook;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        IContextMenu contextMenu,
        IFramework framework,
        IPlayerState player,
        IDataManager data,
        IPluginLog log,
        IChatGui chat)
    {
        this.pluginInterface = pluginInterface;
        this.contextMenu = contextMenu;
        this.framework = framework;
        this.player = player;
        this.data = data;
        this.chat = chat;

        configuration = Configuration.Load(pluginInterface);
        lodestone = new Lodestone(log);
        window = new HistoryWindow(configuration, WorldName, lodestone.Open, pluginInterface.UiBuilder.FontAtlas);
        windows.AddWindow(window);

        contextMenu.OnMenuOpened += OnMenuOpened;
        framework.Update += OnUpdate;
        pluginInterface.UiBuilder.Draw += windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += OpenMain;
        pluginInterface.UiBuilder.OpenConfigUi += OpenMain;
    }

    public void Dispose()
    {
        contextMenu.OnMenuOpened -= OnMenuOpened;
        framework.Update -= OnUpdate;
        pluginInterface.UiBuilder.Draw -= windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi -= OpenMain;
        pluginInterface.UiBuilder.OpenConfigUi -= OpenMain;
        windows.RemoveAllWindows();
        window.Dispose();
        lodestone.Dispose();
    }

    private void OpenMain() => window.Show(null);

    private void OnUpdate(IFramework _)
    {
        if (Environment.TickCount64 < nextLook)
            return;
        nextLook = Environment.TickCount64 + 1000;

        Record();
    }

    private void Record()
    {
        if (!player.IsLoaded)
            return;

        var renames = new List<Rename>();
        if (!NameHistory.Update(configuration.History, FriendReader.Read(), DateTime.UtcNow, renames))
            return;

        configuration.Save();
        if (!configuration.NotifyRenames)
            return;

        foreach (var rename in renames)
            chat.Print($"[Who Was That?] {rename.OldName} is now {rename.NewName}.");
    }

    private void OnMenuOpened(IMenuOpenedArgs args)
    {
        if (args.AddonName != "FriendList" || args.Target is not MenuTargetDefault { TargetContentId: > 0 } target)
            return;

        var id = target.TargetContentId;
        args.AddMenuItem(new MenuItem
        {
            Name = "Name History",
            UseDefaultPrefix = true,
            OnClicked = _ =>
            {
                Record();
                window.Show(id);
            },
        });
    }

    private string WorldName(uint id) =>
        data.GetExcelSheet<World>(ClientLanguage.English).GetRowOrDefault(id) is { } world
            ? world.Name.ToString()
            : "?";
}
