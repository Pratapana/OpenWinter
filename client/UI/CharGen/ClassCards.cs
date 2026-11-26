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
    readonly List<(Control Card, string[] Keys, bool Available)> _cards = new();

    /// <summary>The search box (and, where some classes can't be taken, the "available only" switch).</summary>
    public Control Header(bool canHide, string hint = "Search classes: Chinese name, pinyin initials, English, PRC8 / ZH")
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
        return row;
    }

    /// <summary>Tags a card with its class's source and puts it under the search. Call <see cref="Apply"/> after the last one.</summary>
    public void Add(SelectCard card, ChargenEntry? entry, string name, bool available = true, string? label = null)
    {
        string source = entry?.Str("source") ?? "";
        var colour = source == ProgressionRules.ForkClassTag ? Palette.Magic : source == ProgressionRules.MonsterClassTag ? Palette.Warning : Palette.Accent;
        if (source.Length > 0) card.CornerTag(source, colour);
        _cards.Add((card, new[] { name, label ?? entry?.Str("label") ?? "", source }, available));
    }

    public void Apply()
    {
        foreach (var (card, keys, available) in _cards)
            card.Visible = (!_availableOnly || available) && ListSearch.Matches(_query, keys);
    }
}
