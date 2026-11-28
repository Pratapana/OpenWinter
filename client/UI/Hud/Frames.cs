using OpenWinter.Client.Gameplay;
using OpenWinter.Client.UI.Kit;
using Godot;

namespace OpenWinter.Client.UI.HudParts;

/// <summary>
/// Top-left: the player's portrait, name, level, hit points and experience, with the active
/// effect icons beneath. The level badge glows when a level-up is waiting; clicking it opens the level-up.
/// </summary>
public partial class PlayerFrame : PanelContainer
{
    public ClientSession Session = null!;
    public HudState State = null!;
    public Action? OpenCharacter, OpenLevelUp;
    public Func<uint, bool>? TargetPortrait;
    /// <summary>Effect icons go here (PlayerFx fills it).</summary>
    public HBoxContainer Effects = null!;

    TextureRect _portrait = null!;
    Label _name = null!, _level = null!;
    PanelContainer _badge = null!;
    Bar _hp = null!, _xp = null!;
    string _shownPortrait = "\0";
    double _pulse;
    StyleBoxFlat? _glow;

    public override void _Ready()
    {
        // DragonUI HD 玩家框：BACKGROUND 打底 → 血条/经验填进两个框 → BORDER 压在最上层
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        MouseFilter = MouseFilterEnum.Stop;
        const int topPad = 24;                     // 顶部留给名字/等级
        const float k = 0.82f;                     // 整体缩放（1 = 原生大小）
        var holder = new Control { CustomMinimumSize = new Vector2(384 * k, 176 * k) };
        AddChild(holder);
        var root = new Control { Size = new Vector2(384, 176), Scale = new Vector2(k, k), PivotOffset = Vector2.Zero };
        holder.AddChild(root);

        var artPos = new Vector2(-8, topPad - 4);

        var bgArt = new PlayerFrameArt { Tex = Icons.Get("playerbg", 1024), Offset = artPos };
        root.AddChild(bgArt);
        bgArt.SetAnchorsPreset(LayoutPreset.FullRect);

        _portrait = Portraits.View(new Vector2(112, 112), 56);
        _portrait.Position = new Vector2(10, topPad + 10);
        _portrait.MouseFilter = MouseFilterEnum.Pass;
        _portrait.TooltipText = "Character (C)";
        _portrait.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
            && TargetPortrait?.Invoke(Session.ControlledId) != true) OpenCharacter?.Invoke();
        };
        root.AddChild(_portrait);

        // 上格：血量（DragonUI 绿色材质，按进度采样）
        // 上格内沿：贴图 y 52..91 → 根坐标 y 72..111
        _hp = new Bar { CustomMinimumSize = new Vector2(248, 39), FontSize = 14, FillTexture = Icons.Get("barhealth", 256) };
        _hp.Position = new Vector2(128, topPad + 48);
        _hp.Size = new Vector2(248, 39);
        root.AddChild(_hp);

        // 下格：经验
        _xp = new Bar
        {
            CustomMinimumSize = new Vector2(248, 19), ShowText = false, Radius = 1,
            Fill = Palette.Xp.Darkened(0.1f), FillTop = Palette.Xp.Lightened(0.25f), Trail = Palette.Xp,
            Track = new Color(0, 0, 0, 0.35f),
        };
        // 下格内沿：贴图 y 94..113 → 根坐标 y 114..133
        _xp.Position = new Vector2(128, topPad + 90);
        _xp.Size = new Vector2(248, 19);
        _xp.MouseFilter = MouseFilterEnum.Pass;
        root.AddChild(_xp);

        // 边框压在最上层（框内的分割线要盖住血条）
        var borderArt = new PlayerFrameArt { Tex = Icons.Get("playerborder_hd", 1024), Offset = artPos };
        root.AddChild(borderArt);
        borderArt.SetAnchorsPreset(LayoutPreset.FullRect);

        _name = Ui.Text("", Ui.TextStyle.Title, Palette.Text, 17);
        // 名字放进框内、绿条正上方
        _name.Position = new Vector2(129, 46);
        _name.Size = new Vector2(180, 20);
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        root.AddChild(_name);

        _badge = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, TooltipText = "Level" };
        var badgeBox = new StyleBoxEmpty();
        badgeBox.ContentMarginLeft = 2; badgeBox.ContentMarginRight = 2;
        badgeBox.ContentMarginTop = 0; badgeBox.ContentMarginBottom = 0;
        _badge.AddThemeStyleboxOverride("panel", badgeBox);
        _level = Ui.Text("", Ui.TextStyle.Caption, Palette.AccentBright, 12);
        _level.AddThemeFontOverride("font", Fonts.UiBold);
        _badge.AddChild(_level);
        // 等级和名字同一行，只显示数字，放在框内右侧
        _badge.Position = new Vector2(330, 49);
        _badge.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && State.CanLevelUp) OpenLevelUp?.Invoke(); };
        root.AddChild(_badge);

        Effects = Ui.HBox(4);
        Effects.Position = new Vector2(10, topPad + 132);
        root.AddChild(Effects);

        State.Changed += Refresh;
        Refresh();
    }

    void Refresh()
    {
        var self = State.Self;
        Visible = self != null;
        if (self == null) return;
        _name.Text = self.Name;
        _level.Text = State.CanLevelUp ? $"{State.Level} ▲" : $"{State.Level}";
        _badge.TooltipText = State.CanLevelUp ? "A new level is waiting: click to level up" : $"Level {State.Level}";
        _hp.Set(Math.Max(0, self.Hp), self.MaxHp, self.TempHp);
        _hp.TextOverride = self.TempHp > 0 ? $"{self.Hp} (+{self.TempHp}) / {self.MaxHp}" : $"{self.Hp} / {self.MaxHp}";
        int span = Math.Max(1, State.XpNext - State.XpLevel);
        _xp.Set(Math.Clamp(State.Xp - State.XpLevel, 0, span), span);
        _xp.TooltipText = $"Experience {State.Xp:N0} / {State.XpNext:N0}";
        string key = self.Portrait + (self.Dead ? "!" : "");
        if (key != _shownPortrait)
        {
            _shownPortrait = key;
            Portraits.Show(_portrait, Session.Content, self.Portrait, self.Dead);
        }
    }

    public override void _Process(double delta)
    {
        if (!State.CanLevelUp)
        {
            if (_glow != null) { _glow = null; _badge.AddThemeStyleboxOverride("panel", Styles.Box(new Color(0, 0, 0, 0.45f), 10, Palette.AccentDim, 1, 8, 1)); }
            return;
        }
        _pulse += delta * 3;
        float a = 0.65f + 0.35f * MathF.Sin((float)_pulse);
        _glow ??= Styles.Box(Palette.Accent, 10, Palette.AccentBright, 1, 8, 1);
        _glow.BgColor = Palette.Accent with { A = 0.25f + 0.2f * a };
        if (_badge.GetThemeStylebox("panel") != _glow) _badge.AddThemeStyleboxOverride("panel", _glow);
    }
}

/// <summary>Party members and associates under the player frame: portrait, name and health; click selects.</summary>
public partial class PartyFrames : VBoxContainer
{
    public ClientSession Session = null!;
    public HudState State = null!;
    public Func<uint, bool>? TargetPortrait;
    /// <summary>Right-click on a member: its radial menu (an associate's commands, docs/ASSOCIATE_COMMANDS.md).</summary>
    public Action<uint, Vector2>? OpenRadial;
    string _layout = "";
    readonly Dictionary<uint, (Bar Hp, TextureRect Portrait, Label Name, PanelContainer Row)> _rows = new();

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        MouseFilter = MouseFilterEnum.Ignore;
        State.Changed += Refresh;
    }

    void Refresh()
    {
        var layout = string.Join(",", State.Party.Select(p => p.Id));
        if (layout != _layout)
        {
            _layout = layout;
            foreach (var c in GetChildren()) c.QueueFree();
            _rows.Clear();
            foreach (var p in State.Party) _rows[p.Id] = Build(p);
        }
        foreach (var p in State.Party)
        {
            if (!_rows.TryGetValue(p.Id, out var r)) continue;
            r.Hp.Set(Math.Max(0, p.Hp), p.MaxHp);
            r.Name.Text = (p.Id == State.Leader ? "★ " : "") + p.Name;
            r.Row.AddThemeStyleboxOverride("panel", Styles.Hud(6, 8) is var s && State.Selected == p.Id ? WithBorder(s) : s);
            Portraits.Show(r.Portrait, Session.Content, p.Portrait, p.Dead);
        }
    }

    static StyleBoxFlat WithBorder(StyleBoxFlat s) { s.BorderColor = Palette.Accent; return s; }

    (Bar, TextureRect, Label, PanelContainer) Build(Vitals p)
    {
        var row = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, CustomMinimumSize = new Vector2(214, 0) };
        Ui.Glass(row, Styles.Hud(6, 8));
        uint id = p.Id;
        row.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }
                && TargetPortrait?.Invoke(id) != true) State.Select(id);
            else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } right)
            {
                OpenRadial?.Invoke(id, right.GlobalPosition);
                row.AcceptEvent();
            }
        };
        var h = Ui.HBox(8);
        row.AddChild(h);
        var portrait = Portraits.View(new Vector2(30, 38), 5);
        h.AddChild(portrait);
        var col = Ui.VBox(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        h.AddChild(col);
        var name = Ui.Text(p.Name, Ui.TextStyle.Small, Palette.Text, 13);
        name.ClipText = true;
        col.AddChild(name);
        var bar = new Bar { CustomMinimumSize = new Vector2(0, 7), ShowText = false, Radius = 3 };
        col.AddChild(bar);
        row.TooltipText = p.Associate switch { 1 => "Henchman", 2 => "Animal companion", 3 => "Familiar", 4 => "Summoned", 5 => "Dominated", _ => p.Pc ? "Party member" : "" };
        AddChild(row);
        return (bar, portrait, name, row);
    }
}

/// <summary>Top centre: the selected creature or object — name in its attitude colour, level and health.</summary>
public partial class TargetFrame : PanelContainer
{
    public ClientSession Session = null!;
    public HudState State = null!;
    TextureRect _portrait = null!;
    Label _name = null!, _sub = null!;
    Bar _hp = null!;
    string _shownPortrait = "\0";

    public override void _Ready()
    {
        Ui.Glass(this, Styles.Hud(8, Palette.Radius));
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(340, 0);
        var row = Ui.HBox(10);
        AddChild(row);
        _portrait = Portraits.View(new Vector2(40, 40), 20);
        row.AddChild(_portrait);
        var col = Ui.VBox(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(col);
        var top = Ui.HBox(8);
        col.AddChild(top);
        _name = Ui.Text("", Ui.TextStyle.Title, Palette.Text, 16);
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _name.ClipText = true;
        top.AddChild(_name);
        _sub = Ui.Text("", Ui.TextStyle.Caption);
        top.AddChild(_sub);
        _hp = new Bar { CustomMinimumSize = new Vector2(0, 12), FontSize = 10 };
        col.AddChild(_hp);
        State.Changed += Refresh;
        Refresh();
    }

    static readonly string[] HealthWords = ["Dead", "Near death", "Badly wounded", "Wounded", "Slightly wounded", "Healthy"];
    /// <summary>没有生命值/不可破坏的物体（等级 0 且满血）显示这个，而不是"完好"。</summary>
    const string IndestructibleWord = "Indestructible";

    void Refresh()
    {
        var t = State.Target;
        Visible = t != null;
        if (t == null) return;
        var color = t.Attitude switch { "hostile" => Palette.Hostile, "friendly" => Palette.Friendly, "neutral" => Palette.Neutral, _ => Palette.Text };
        _name.Text = t.Name;
        _name.AddThemeColorOverride("font_color", color);
        _sub.Text = t.Level > 0 ? UiLanguage.F("LEVEL {0}", t.Level) : "";
        _hp.Fill = t.Attitude == "friendly" ? Palette.Success.Darkened(0.25f) : t.Attitude == "neutral" ? Palette.Warning.Darkened(0.3f) : Palette.Health;
        _hp.FillTop = _hp.Fill.Lightened(0.35f);
        if (t.Hp >= 0) { _hp.Set(t.Hp, t.MaxHp); _hp.TextOverride = null; }
        else
        {
            _hp.Set(t.Health * 100, 100);
            int word = t.Dead ? 0 : t.Health >= 1 ? 5 : t.Health >= 0.75f ? 4 : t.Health >= 0.5f ? 3 : t.Health >= 0.25f ? 2 : 1;
            _hp.TextOverride = UiLanguage.T(word == 5 && t.Level <= 0 ? IndestructibleWord : HealthWords[word]);
        }
        bool hasPortrait = t.Portrait.Length > 0;
        _portrait.Visible = hasPortrait;
        if (hasPortrait && t.Portrait + t.Dead != _shownPortrait)
        {
            _shownPortrait = t.Portrait + t.Dead;
            Portraits.Show(_portrait, Session.Content, t.Portrait, t.Dead);
        }
    }
}

/// <summary>把玩家框底图按 1:1 像素画出来（不经 TextureRect 的拉伸规则）。</summary>
public partial class PlayerFrameArt : Godot.Control
{
    public Texture2D? Tex;
    public Vector2 Offset;
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        if (Tex != null) DrawTextureRect(Tex, new Rect2(Offset, Tex.GetSize()), false);
    }
}
