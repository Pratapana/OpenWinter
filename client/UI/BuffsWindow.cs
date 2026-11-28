using OpenWinter.Client.Gameplay;
using OpenWinter.Client.UI.Kit;
using Godot;

namespace OpenWinter.Client.UI;

/// <summary>
/// The player's active spells as their own window (PRC8 的做法：点状态图标弹出列表，定时轮询刷新)。
/// 每 0.5 秒向服务端要一次最新列表，因此法术名与剩余时间都是实时的。
/// </summary>
public partial class BuffsWindow : Control
{
    public ClientSession Session = null!;
    /// <summary>Current spells: name, icon resref, seconds left (-1 permanent), cast by this player.</summary>
    public Func<List<(int Spell, string Name, string Icon, double Remaining, bool Self, bool HasSpell)>>? Source;
    /// <summary>Asks the server for a fresh list.</summary>
    public Action? Poll;

    PanelContainer _panel = null!;
    VBoxContainer _list = null!;
    Label _empty = null!;
    double _next;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Theme = GameTheme.Theme;
        Visible = false;

        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.55f), AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });

        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -300, OffsetRight = 300, OffsetTop = -260, OffsetBottom = 260,
        };
        _panel.AddThemeStyleboxOverride("panel", Styles.Window(24));
        AddChild(_panel);

        var col = Ui.VBox(Palette.Space3);
        _panel.AddChild(col);

        var head = Ui.HBox(Palette.Space2);
        var title = Ui.Text(UiLanguage.T("Status effects"), Ui.TextStyle.Title, Palette.AccentBright, 24);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(title);
        head.AddChild(Ui.Button(UiLanguage.T("Close (Esc)"), () => Visible = false, "GhostButton"));
        col.AddChild(head);

        col.AddChild(new Divider { Color = Palette.Accent with { A = 0.5f }, Fade = Divider.FadeMode.None, CustomMinimumSize = new Vector2(0, 1) });

        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _list = Ui.VBox(Palette.Space2);
        _list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(_list);
        col.AddChild(scroll);

        _empty = Ui.Text(UiLanguage.T("No status effects right now."), Ui.TextStyle.Caption, Palette.TextMuted);
        col.AddChild(_empty);
    }

    public void Toggle()
    {
        if (Visible) { Visible = false; return; }
        Poll?.Invoke();
        Refresh();
        Visible = true;
        _next = 0.5;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Visible && e.IsActionPressed("ui_cancel")) { Visible = false; GetViewport().SetInputAsHandled(); }
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _next -= delta;
        if (_next > 0) return;
        _next = 0.5;                 // 轮询
        Poll?.Invoke();
        Refresh();
    }

    void Refresh()
    {
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        var items = Source?.Invoke() ?? new();
        _empty.Visible = items.Count == 0;
        var assets = Session.Content is { } content ? Classic.ClassicAssets.For(content) : null;

        foreach (bool self in new[] { true, false })
        {
            // 同一法术的多个效果合并成一行：取最长的剩余时间，永久优先
            var group = items
                .Where(i => i.Self == self && i.HasSpell)
                .GroupBy(i => i.Spell)
                .Select(g => new
                {
                    g.First().Name,
                    g.First().Icon,
                    Remaining = g.Any(x => x.Remaining < 0) ? -1 : g.Max(x => x.Remaining),
                    Count = g.Count(),
                })
                .ToList();
            if (group.Count == 0) continue;

            _list.AddChild(Ui.Text(self ? UiLanguage.T("Cast on yourself") : UiLanguage.T("Other sources"), Ui.TextStyle.Caption, Palette.Accent));
            foreach (var item in group)
            {
                var row = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
                row.AddThemeStyleboxOverride("panel", Styles.Box(new Color(0, 0, 0, 0.35f), Palette.RadiusSmall, Palette.Line with { A = 0.25f }, 1, 10, 6));
                var h = Ui.HBox(Palette.Space3);
                row.AddChild(h);

                var tex = new TextureRect
                {
                    CustomMinimumSize = new Vector2(32, 32), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
                    Texture = assets?.Texture(item.Icon),
                };
                h.AddChild(tex);

                var label = Ui.Text(item.Name.Length > 0 ? item.Name : item.Icon, Ui.TextStyle.Strong, Palette.Text, 15);
                label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                label.ClipText = true;
                h.AddChild(label);

                string time = item.Remaining < 0 ? UiLanguage.T("Permanent")
                    : item.Remaining >= 60 ? UiLanguage.F("{0} min {1:00} s", (int)(item.Remaining / 60), item.Remaining % 60)
                    : UiLanguage.F("{0:0} s", item.Remaining);
                h.AddChild(Ui.Text(time, Ui.TextStyle.Caption,
                    item.Remaining >= 0 && item.Remaining <= 6 ? Palette.Warning : Palette.TextSecondary));

                _list.AddChild(row);
            }
        }
    }
}
