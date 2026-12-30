using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static CampusUi;

// ============================================================
// AcademyWakesSection.cs
//
// Purpose:        The restored academy's honors in the Grand Hall's card:
//                 names for the three empty chairs, and three saved
//                 doctrine layouts. Using a layout asks first, with every
//                 change and the whole cost on the dialog.
// Layer:          UI (campus)
// Collaborators:  AcademyWakes.cs (the rules), HomeBuildingPanelHost.cs,
//                 DialogFit, ButtonReason
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

/// <summary>Draws the chairs and the layouts (see the file header). Stateless.</summary>
public static class AcademyWakesSection
{
    /// <summary>Nothing until all six landmarks are restored. <paramref name="onDoctrines"/> runs after a
    /// layout is used, <paramref name="onChairs"/> after a chair is named.</summary>
    public static void Fill(VBoxContainer box, GuildSaveData save, Action<string> say, Action onDoctrines, Action onChairs)
    {
        foreach (var child in box.GetChildren())
        {
            child.QueueFree();
        }
        if (!AcademyWakes.Awake(save) || save.Cycle == null)
        {
            return;
        }
        AddLine(box, "The three empty chairs", UITheme.Gold);
        AddLine(box, "Name a chair for somebody you remember, or leave it open. The names show on the courtyard table and change nothing else."
                     + Fallen(save), UITheme.TextSecondary);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        box.AddChild(row);
        for (int i = 0; i < AcademyWakes.ChairCount; i++)
        {
            int index = i;
            var name = new LineEdit
            {
                Text = AcademyWakes.Chair(save, i),
                PlaceholderText = "Left open",
                MaxLength = AcademyWakes.ChairNameLength,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            name.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            bool Keep()
            {
                if (SaveManager.ActiveSave != save || name.Text.Trim() == AcademyWakes.Chair(save, index))
                {
                    return false;
                }
                AcademyWakes.NameChair(save, index, name.Text);
                return true;
            }
            void KeepAndShow()
            {
                if (Keep())
                {
                    SaveManager.SaveIfDirty();
                    onChairs?.Invoke();
                }
            }
            name.TextSubmitted += _ => KeepAndShow();
            name.FocusExited += KeepAndShow;
            name.TreeExiting += () => Keep();   // closing the card keeps what was typed
            row.AddChild(name);
        }

        AddLine(box, "Doctrine layouts", UITheme.Gold);
        AddLine(box, "Save the doctrines you have chosen now, and go back to them later in one step. They are kept from timeline to timeline.", UITheme.TextSecondary);
        bool canSave = save.Cycle.Charters?.Count > 0;
        if (!canSave)
        {
            AddLine(box, "You have no doctrine chosen, so there is nothing to save yet.", UITheme.Warning);
        }
        for (int i = 0; i < AcademyWakes.LayoutCount; i++)
        {
            int slot = i;
            var layout = AcademyWakes.Layout(save, i);
            AddLine(box, $"Layout {i + 1}: " + (layout.Count == 0 ? "empty."
                : string.Join("; ", layout.Select(p => $"{Building(p.Key)}: {Doctrine(p.Key, p.Value)}")) + "."), UITheme.TextPrimary);
            var buttons = new HBoxContainer();
            buttons.AddThemeConstantOverride("separation", 8);
            box.AddChild(buttons);
            var keep = MakeButton($"Save to layout {i + 1}", 0, 32, UITheme.CampusSmallFontSize, isPrimary: false);
            keep.Pressed += () =>
            {
                if (AcademyWakes.SaveLayout(SaveManager.ActiveSave, slot))
                {
                    SaveManager.SaveIfDirty();
                    say?.Invoke($"Your doctrines are saved to layout {slot + 1}.");
                    onDoctrines?.Invoke();
                }
            };
            keep.Disabled = !canSave;   // the reason is said once, above the layouts
            buttons.AddChild(keep);
            if (layout.Count == 0)
            {
                continue;
            }
            var use = MakeButton($"Use layout {i + 1}", 0, 32, UITheme.CampusSmallFontSize, isPrimary: false);
            use.Pressed += () => Ask(box, slot, say, onDoctrines);
            buttons.AddChild(ButtonReason.Wrap(use, AcademyWakes.Preview(save, i).Refusal));
        }
    }

    private static void Ask(Control over, int slot, Action<string> say, Action onDoctrines)
    {
        var plan = AcademyWakes.Preview(SaveManager.ActiveSave, slot);
        if (plan.Refusal != null)
        {
            onDoctrines?.Invoke();   // something changed since the card was drawn
            return;
        }
        var dialog = new ConfirmationDialog
        {
            Title = $"Use layout {slot + 1}?",
            DialogText = Describe(SaveManager.ActiveSave, plan),
            OkButtonText = plan.Cost > 0 ? $"Use it ({plan.Cost} materials)" : "Use it (free)",
            CancelButtonText = "Not now",
        };
        dialog.Confirmed += () =>
        {
            if (AcademyWakes.Apply(SaveManager.ActiveSave, slot) != null)
            {
                say?.Invoke($"Layout {slot + 1} is chosen.");
            }
            onDoctrines?.Invoke();
        };
        DialogFit.PopupOnce(over, dialog);
    }

    /// <summary>The whole plan in words.</summary>
    public static string Describe(GuildSaveData save, AcademyWakes.Plan plan)
    {
        var lines = new List<string>();
        foreach (var (building, doctrine) in plan.TurnOn)
        {
            lines.Add($"{Building(building)}: change to {Doctrine(building, doctrine)}.");
        }
        foreach (string building in plan.TurnOff)
        {
            lines.Add($"{Building(building)}: its doctrine is turned off.");
        }
        foreach (string building in plan.Missing)
        {
            lines.Add($"{Building(building)}: left out. It is not at its doctrine tier, or does not work now.");
        }
        lines.Add("");
        lines.Add($"Active doctrines after this: {plan.Used} of {plan.Slots}.");
        lines.Add(plan.Cost > 0
            ? $"Total cost: {plan.Cost} materials. You have {save.BuildMaterials}. Paid changes are active from the next moon."
            : "Total cost: nothing. The changes are active at once.");
        return string.Join("\n", lines);
    }

    private static string Fallen(GuildSaveData save)
    {
        var names = (save.Companions ?? new List<Companion>()).Where(c => c != null && c.IsPermadead).Select(c => c.Name).ToList();
        return names.Count == 0 ? "" : $" Companions lost this timeline: {string.Join(", ", names)}.";
    }

    private static string Building(string id) => BuildingDatabase.GetTemplate(id)?.Name ?? id;

    private static string Doctrine(string buildingId, string id) => Charters.Doctrine(buildingId, id)?.Name ?? id;
}
