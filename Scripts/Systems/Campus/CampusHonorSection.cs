using Godot;
using System;
using System.Linq;
using static CampusUi;

// ============================================================
// CampusHonorSection.cs
//
// Purpose:        The Grand Hall's monuments and honors: what each shard
//                 raised and when, and the pickers that stand an honor at
//                 a building. Also the Hall of Records' list of tablets,
//                 and the line on a building's own card.
// Layer:          UI (code-built)
// Collaborators:  CampusHonors.cs (every rule), Pinnacles.cs,
//                 HomeBuildingPanelHost.cs, CampusRecordsPanel.cs
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Draws monuments and honors (see the file header). Stateless.</summary>
public static class CampusHonorSection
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
        AddLine(box, "Monuments", UITheme.Gold);
        AddLine(box, "Six plinths stand around the campus, one for each shard. A shard you win stays with the guild in every timeline.", UITheme.TextSecondary);
        foreach (string shard in CampusHonors.Shards)
        {
            if (Pinnacles.Has(save, shard))
            {
                AddLine(box, $"{Pinnacles.NameOf(shard)}, won {CampusHonors.When(CampusHonors.ShardTimeline(save, shard))}. {Pinnacles.BoonOf(shard)}", UITheme.TextPrimary);
            }
        }
        int left = CampusHonors.Shards.Count(s => !Pinnacles.Has(save, s));
        if (left > 0)
        {
            AddLine(box, left == 1 ? "1 plinth is empty." : $"{left} plinths are empty.", UITheme.TextSecondary);
        }

        AddLine(box, "Honors", UITheme.Gold);
        var honors = CampusHonors.All(save);
        AddLine(box, honors.Count == 0
            ? "You have none yet. The first is for bringing an expedition home."
            : "Choose where each one stands. A building holds one. They change nothing else, and you keep them in every timeline.", UITheme.TextSecondary);
        var places = CampusHonors.Places(save);
        foreach (var h in honors)
        {
            AddLine(box, $"{CampusHonors.Title(h)}. {CampusHonors.Reason(h)}", UITheme.TextPrimary);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            box.AddChild(row);
            string key = h.Key;
            if (h.Kind != "")
            {
                var kind = AddPicker(row, CampusHonors.Kinds.Select(k => $"A {k}").ToArray(), Array.IndexOf(CampusHonors.Kinds, h.Kind));
                kind.ItemSelected += i =>
                {
                    CampusHonors.SetKind(SaveManager.ActiveSave, key, CampusHonors.Kinds[i]);
                    SaveManager.SaveIfDirty();
                    onChanged?.Invoke();
                };
            }
            var where = AddPicker(row, places.Select(b => b.Name).Prepend("In the collection").ToArray(), places.FindIndex(b => b.Id == h.Building) + 1);
            where.ItemSelected += i =>
            {
                say?.Invoke(CampusHonors.Place(SaveManager.ActiveSave, key, i == 0 ? "" : places[(int)i - 1].Id) ?? "It cannot stand there.");
                SaveManager.SaveIfDirty();
                onChanged?.Invoke();
            };
        }
    }

    /// <summary>What stands at this building, for the end of its card.</summary>
    public static void AddShown(VBoxContainer box, GuildSaveData save, string buildingId)
    {
        if (CampusHonors.At(save, buildingId) is { } h)
        {
            AddLine(box, $"On show here: {CampusHonors.Title(h)}. {CampusHonors.Reason(h)}", UITheme.TextSecondary);
        }
    }

    /// <summary>Every ended timeline, newest first, for the Hall of Records.</summary>
    public static void FillTablets(VBoxContainer box, GuildSaveData save)
    {
        foreach (var child in box.GetChildren())
        {
            child.QueueFree();
        }
        var history = save?.Ledger?.LoopHistory;
        if (history == null || history.Count == 0)
        {
            AddLine(box, "No timeline has ended yet. Each one leaves a tablet here, however it ends.", UITheme.TextSecondary);
            return;
        }
        foreach (var record in Enumerable.Reverse(history).Where(r => r != null))
        {
            AddLine(box, CampusHonors.Tablet(record), UITheme.TextPrimary);
        }
    }

    private static OptionButton AddPicker(HBoxContainer row, string[] items, int selected)
    {
        var picker = new OptionButton();
        picker.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        foreach (string item in items)
        {
            picker.AddItem(item);
        }
        picker.Selected = Math.Max(0, selected);
        row.AddChild(picker);
        return picker;
    }
}
