using Godot;
using System;
using static CampusUi;

// ============================================================
// CampusLinkSection.cs
//
// Purpose:        The Grand Hall's list of connections: what each pair
//                 does, what it costs, and the buttons that connect it,
//                 make it active and use it. Every button that is off
//                 says why beside it.
// Layer:          UI (code-built)
// Collaborators:  CampusLinks.cs (every rule), HomeBuildingPanelHost.cs
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Draws the campus connections (see the file header). Stateless.</summary>
public static class CampusLinkSection
{
    public static void Fill(VBoxContainer box, GuildSaveData save, Action<string> say, Action onChanged)
    {
        foreach (var child in box.GetChildren())
        {
            child.QueueFree();
        }
        if (save?.Cycle == null)
        {
            return;
        }
        AddLine(box, "Connections", UITheme.Gold);
        AddLine(box, $"Connect two places once and keep it in every timeline. {CampusLinks.MostActive} connections can be active at a time, and each can be used once a moon. "
                     + $"Two places are in range when they touch or stand in the same district. Out of range, connecting them costs {CampusLinks.ApartGold} more gold.", UITheme.TextSecondary);
        foreach (var d in CampusLinks.All)
        {
            AddPair(box, save, d, say, onChanged);
        }
    }

    private static void AddPair(VBoxContainer box, GuildSaveData save, CampusLinks.Def d, Action<string> say, Action onChanged)
    {
        string id = d.Id;
        bool built = CampusLinks.IsBuilt(save, id);
        bool active = CampusLinks.IsActive(save, id);
        string asleep = built ? CampusLinks.AsleepReason(save, d) : null;
        string state = !built ? "not connected" : asleep != null ? "does not work now" : active ? "active" : "not active";
        AddLine(box, $"{CampusLinks.PairName(d)}: {state}.", UITheme.TextPrimary);
        AddLine(box, d.Effect, UITheme.TextSecondary);

        void Done(string line, string refused)
        {
            say?.Invoke(line ?? refused);
            SaveManager.SaveIfDirty();
            onChanged?.Invoke();
        }

        var (gold, materials) = CampusLinks.Cost(save, d);
        if (gold + materials > 0)
        {
            string price = materials > 0 ? $"{gold} gold and {materials} materials" : $"{gold} gold";
            AddButton(box, (built ? "Connect across the distance" : "Connect them") + $" ({price})", CampusLinks.CannotBuildReason(save, d),
                      () => Done(CampusLinks.Build(SaveManager.ActiveSave, id), "They could not be connected."));
        }
        if (!built)
        {
            return;
        }
        if (asleep != null && gold + materials == 0)
        {
            AddLine(box, asleep, UITheme.Warning);
        }
        AddButton(box, active ? "Stop using this connection" : "Make this connection active", CampusLinks.CannotSwitchReason(save, id), () =>
            Done(CampusLinks.Switch(SaveManager.ActiveSave, id) ? $"{CampusLinks.PairName(d)}: {(active ? "no longer active" : "active")}." : null, "Nothing changed."));
        if (!active || asleep != null)
        {
            return;
        }

        string why = CampusLinks.CannotUseReason(save, id);
        var choices = CampusLinks.Choices(save, id);
        OptionButton picker = null;
        if (why == null && choices[0].id != "")
        {
            picker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
            picker.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            foreach (var (_, label) in choices)
            {
                picker.AddItem(label);
            }
            box.AddChild(picker);
        }
        AddButton(box, UseText(id), why,
                  () => Done(CampusLinks.Use(SaveManager.ActiveSave, id, picker == null ? "" : choices[picker.Selected].id), "It could not be used."));
    }

    private static string UseText(string id) => id switch
    {
        CampusLinks.Folios => "Choose this commission",
        CampusLinks.Glass => "Lower the price of the next spellglass",
        CampusLinks.Trade => $"Trade {CampusLinks.TradeGold} gold for {CampusLinks.TradeMaterials} materials",
        CampusLinks.Ward => "Help this companion recover",
        CampusLinks.Lenses => "Look for this faction",
        _ => "Make this court forget",
    };

    private static void AddButton(VBoxContainer box, string text, string why, Action onPressed)
    {
        var button = MakeButton(text, 0, 32, UITheme.CampusSmallFontSize, isPrimary: false);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.Pressed += onPressed;
        box.AddChild(ButtonReason.Wrap(button, why));
    }
}
