using OpenWinter.Client.Gameplay;
using OpenWinter.Client.UI.Kit;
using OpenWinter.Game.Progression;
using Godot;

namespace OpenWinter.Client.UI.CharGen;

/// <summary>
/// The search row over a grid of class cards (creation and level-up; creation's races too), and the cards' source tag. PRC and translated
/// class tables run to hundreds of rows. The window keeps the instance: picking a card redraws the step, and what was
/// typed has to survive that.
/// </summary>
public class ClassCards
{
    string _query = "";
    bool _availableOnly;
    readonly List<(Control Card, string[] Keys, bool Available, string Origin, bool Prestige, bool Caster)> _cards = new();
    readonly HashSet<string> _origins = new(), _kinds = new();
    bool _casterOnly;

    /// <summary>The search box (and, where some classes can't be taken, the "available only" switch).</summary>
    public Control Header(bool canHide, string hint = "Search classes: Chinese name, pinyin initials, English, PRC8 / ZH", bool filters = false, bool kindChips = true,
        bool races = false)
    {
        _cards.Clear();
        var row = Ui.HBox(10);
        var edit = new LineEdit { Text = _query, PlaceholderText = hint, ClearButtonEnabled = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Name = "ClassSearch" };
        edit.TextChanged += q => { _query = q; Apply(); };
        row.AddChild(edit);
        if (canHide)
        {
            var only = new CheckButton { Text = "Available only", ButtonPressed = _availableOnly, FocusMode = Control.FocusModeEnum.None, Name = "ClassAvailableOnly" };
            only.Toggled += on => { _availableOnly = on; Apply(); };
            row.AddChild(only);
        }
        else _availableOnly = false;
        if (!filters) { _origins.Clear(); _kinds.Clear(); _casterOnly = false; return row; }
        var box = Ui.VBox(6);
        box.AddChild(row);
        var chips = new HFlowContainer();
        chips.AddThemeConstantOverride("h_separation", 6);
        chips.AddThemeConstantOverride("v_separation", 6);
        void Chip(string text, bool on, Action<bool> set)
        {
            var b = new Button { Text = text, ToggleMode = true, ButtonPressed = on, FocusMode = Control.FocusModeEnum.None };
            b.Toggled += v => { set(v); Apply(); };
            chips.AddChild(b);
        }
        // Races only come from the game, PRC8 or this fork.
        string[] sources = races
            ? new[] { ClassFilter.Original, ProgressionRules.PrcClassTag, ProgressionRules.ForkClassTag }
            : new[] { ClassFilter.Original, ProgressionRules.PrcClassTag, ProgressionRules.ClassicClassTag, ProgressionRules.ForkClassTag, ClassFilter.Monster };
        foreach (var o in sources)
            Chip(o, _origins.Contains(o), v => { if (v) _origins.Add(o); else _origins.Remove(o); });
        _kinds.Clear();
        if (kindChips) foreach (var k in new[] { ClassFilter.Base, ClassFilter.Prestige })
            Chip(k, _kinds.Contains(k), v => { if (v) _kinds.Add(k); else _kinds.Remove(k); });
        if (!races) Chip("Spellcasting", _casterOnly, v => _casterOnly = v);
        box.AddChild(chips);
        return box;
    }

    /// <summary>Tags a card with its class's source and puts it under the search. Call <see cref="Apply"/> after the last one.</summary>
    public void Add(SelectCard card, ChargenEntry? entry, string name, bool available = true, string? label = null)
    {
        string source = entry?.Str("source") ?? "";
        var colour = source == ProgressionRules.ForkClassTag ? Palette.Magic : source == ProgressionRules.ClassicClassTag ? Palette.Info
            : source == ProgressionRules.MonsterClassTag ? Palette.Warning : Palette.Accent;
        if (source.Length > 0) card.CornerTag(source, colour);
        string origin = ClassFilter.Origin(entry?.Bool("stock") == true, source, ProgressionRules.MonsterClassTag);
        _cards.Add((card, new[] { name, label ?? entry?.Str("label") ?? "", source }, available, origin, entry?.Bool("prestige") == true, entry?.Bool("casting") == true));
    }

    public void Apply()
    {
        foreach (var (card, keys, available, origin, prestige, caster) in _cards)
            card.Visible = (!_availableOnly || available) && ListSearch.Matches(_query, keys)
                && ClassFilter.Matches(_origins, _kinds, _casterOnly, origin, prestige, caster);
    }
}
