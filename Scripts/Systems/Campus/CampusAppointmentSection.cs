using Godot;
using System;
using System.Collections.Generic;
using static CampusUi;

// ============================================================
// CampusAppointmentSection.cs
//
// Purpose:        Asking a companion to help a campus project, on the
//                 project's own card: who is free, who fits, what they
//                 would bring, and letting them go. Also the lines that
//                 remember who helped raise a building.
// Layer:          UI (code-built)
// Collaborators:  CampusAppointments.cs (every rule),
//                 CampusProjectCard.cs, HomeBuildingPanelHost.cs
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Draws the appointment part of a project card (see the file header). Stateless.</summary>
public static class CampusAppointmentSection
{
    public static void Add(VBoxContainer box, GuildSaveData save, CampusProjectDefinition def, Action<string> say, Action onChanged)
    {
        if (CampusAppointments.ClosedReason(save, def) != null)
        {
            return;
        }
        if (CampusAppointments.Current(save) is { } current)
        {
            var who = save.Cycle.Companions.Find(c => c.Id == current.CompanionId);
            bool here = current.ProjectId == def.Id;
            AddLine(box, $"{who.Name} is {CampusAppointments.Describe(save)}."
                         + (here ? $" That will cover {CampusAppointments.Worth(save, who, def, current.Kind)} {current.Kind}."
                                 : " One companion can help at a time."), UITheme.TextPrimary);
            if (here)
            {
                AddButton(box, $"Let {who.Name} go (nothing is paid)", null, () =>
                {
                    say?.Invoke(CampusAppointments.Release(SaveManager.ActiveSave) ?? "Nobody was helping.");
                    SaveManager.SaveIfDirty();
                    onChanged?.Invoke();
                });
            }
            return;
        }

        var free = new List<Companion>();
        var away = new List<string>();
        foreach (var c in save.Cycle.Companions)
        {
            if (c == null || !c.IsRecruited || c.IsPermadead)
            {
                continue;
            }
            if (CampusAppointments.NotFreeReason(save, c) is { } why)
            {
                away.Add($"{c.Name} ({why})");
            }
            else
            {
                free.Add(c);
            }
        }
        AddLine(box, "A companion at the campus can help until the next new moon and cover part of the cost. This can be done once for this tier. "
                     + "While they help, they cannot join a party or the castle crew, or go to a court.", UITheme.TextSecondary);
        if (away.Count > 0)
        {
            AddLine(box, $"Not free: {string.Join(", ", away)}.", UITheme.TextSecondary);
        }
        if (free.Count == 0)
        {
            AddLine(box, "Nobody is free at the campus.", UITheme.Warning);
            return;
        }
        // Whoever fits comes first, so the best choice is the one already shown.
        free.Sort((a, b) => CampusAppointments.Fits(b, def).CompareTo(CampusAppointments.Fits(a, def)));

        var picker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        picker.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        foreach (var c in free)
        {
            picker.AddItem(c.Name + (CampusAppointments.Fits(c, def) ? " (their background fits)" : ""));
        }
        box.AddChild(picker);
        var choices = new VBoxContainer();
        box.AddChild(choices);
        void Show()
        {
            foreach (var child in choices.GetChildren())
            {
                child.QueueFree();
            }
            var c = free[picker.Selected];
            foreach (string kind in new[] { CampusAppointments.Gold, CampusAppointments.Materials })
            {
                int worth = CampusAppointments.Worth(save, c, def, kind);
                if (worth <= 0)
                {
                    continue;
                }
                AddButton(choices, $"Ask {c.Name} to help (covers {worth} {kind})", CampusAppointments.CannotAppointReason(save, def.Id, c.Id, kind), () =>
                {
                    say?.Invoke(CampusAppointments.Appoint(SaveManager.ActiveSave, def.Id, c.Id, kind) ?? "They could not be asked.");
                    SaveManager.SaveIfDirty();
                    onChanged?.Invoke();
                });
            }
        }
        picker.ItemSelected += _ => Show();
        Show();
    }

    /// <summary>Who helped raise this building, for the end of its card. Nothing when nobody has.</summary>
    public static void AddRemembered(VBoxContainer box, GuildSaveData save, string buildingId)
    {
        foreach (string line in CampusAppointments.Remembered(save, buildingId))
        {
            AddLine(box, line, UITheme.TextSecondary);
        }
    }

    private static void AddButton(VBoxContainer box, string text, string why, Action onPressed)
    {
        var button = MakeButton(text, 0, 32, UITheme.CampusSmallFontSize, isPrimary: false);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.Pressed += onPressed;
        box.AddChild(ButtonReason.Wrap(button, why));
    }
}
