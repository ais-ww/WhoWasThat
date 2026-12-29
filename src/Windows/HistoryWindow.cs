using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using WhoWasThat.Core;

namespace WhoWasThat.Windows;

internal sealed class HistoryWindow : Window, IDisposable
{
    private const float Width = 300;

    private static readonly Vector4 Gold = new(0.87f, 0.74f, 0.48f, 1f);

    private readonly Configuration configuration;
    private readonly Func<uint, string> worldName;
    private readonly Action<string, string> openLodestone;
    private readonly IFontHandle nameFont;
    private ulong? selected;

    public HistoryWindow(Configuration configuration, Func<uint, string> worldName, Action<string, string> openLodestone,
        IFontAtlas fonts)
        : base("Who Was That?", ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.configuration = configuration;
        this.worldName = worldName;
        this.openLodestone = openLodestone;
        nameFont = fonts.NewGameFontHandle(new GameFontStyle(GameFontFamilyAndSize.Axis18));
    }

    public void Dispose() => nameFont.Dispose();

    public void Show(ulong? friend)
    {
        selected = friend;
        IsOpen = true;
        BringToFront();
    }

    public override void Draw()
    {
        if (selected is not { } id)
        {
            Reserve(Width * ImGuiHelpers.GlobalScale);
            ImGui.TextUnformatted("Right-click a friend and see their name history.");
            ImGui.TextDisabled($"Friends recorded: {configuration.History.Count}");
            if (configuration.History.Count == 0)
                ImGui.TextDisabled("Open your friend list once to record them.");

            ImGui.Separator();
            var notify = configuration.NotifyRenames;
            if (ImGui.Checkbox("Notify me in chat when a friend changes name", ref notify))
            {
                configuration.NotifyRenames = notify;
                configuration.Save();
            }

            return;
        }

        if (!configuration.History.TryGetValue(id, out var names) || names.Count == 0)
        {
            Reserve(Width * ImGuiHelpers.GlobalScale);
            ImGui.TextUnformatted("Nothing recorded for this friend yet.");
            return;
        }

        DrawHistory(names);
    }

    private void DrawHistory(List<NameRecord> names)
    {
        var current = names[^1];
        var world = worldName(current.WorldId);
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        Vector2 nameSize;
        using (nameFont.Push())
            nameSize = ImGui.CalcTextSize(current.Name);
        var side = nameSize.Y;

        var older = new List<(string Name, string Detail)>();
        for (var i = names.Count - 2; i >= 0; i--)
            older.Add((names[i].Name, $"{worldName(names[i].WorldId)}, changed before {Date(names[i + 1].FirstSeen)}"));

        var width = MathF.Max(Width * ImGuiHelpers.GlobalScale,
            nameSize.X + TextWidth(world) + side + (2 * spacing));
        foreach (var (name, detail) in older)
            width = MathF.Max(width, TextWidth(name) + spacing + TextWidth(detail));

        Reserve(width);
        var start = ImGui.GetCursorPos();
        using (nameFont.Push())
        using (ImRaii.PushColor(ImGuiCol.Text, Gold))
            ImGui.TextUnformatted(current.Name);
        ImGui.SameLine();
        ImGui.SetCursorPosY(start.Y + ((side - ImGui.GetTextLineHeight()) / 2));
        ImGui.TextDisabled(world);
        ImGui.SameLine();
        ImGui.SetCursorPos(new Vector2(start.X + width - side, start.Y));
        DrawLodestoneButton(current.Name, world, side);
        ImGui.Separator();

        if (older.Count == 0)
        {
            ImGui.TextUnformatted($"No name change seen since {Date(current.FirstSeen)}.");
            return;
        }

        foreach (var (name, detail) in older)
        {
            ImGui.TextUnformatted(name);
            ImGui.SameLine();
            ImGui.TextDisabled(detail);
        }
    }

    private void DrawLodestoneButton(string name, string world, float side)
    {
        bool clicked;
        using (ImRaii.PushStyle(ImGuiStyleVar.FramePadding, Vector2.Zero))
        using (ImRaii.PushFont(UiBuilder.IconFont))
            clicked = ImGui.Button(FontAwesomeIcon.Globe.ToIconString(), new Vector2(side, side));

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Open on the Lodestone");
        if (clicked)
            openLodestone(name, world);
    }

    private static void Reserve(float width) => ImGui.Dummy(new Vector2(width, 0));

    private static float TextWidth(string text) => ImGui.CalcTextSize(text).X;

    private static string Date(DateTime utc) => utc.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture);
}
