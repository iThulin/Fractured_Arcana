using Godot;
using System;
using static CampusUi;

// ============================================================
// CampusRecoverySection.cs
//
// Purpose:        The buttons for ruins and fouled halls. The Grand Hall's
//                 card lists every one, because it always works; a hall's
//                 own card shows its own cleansing fight.
// Layer:          UI (campus)
// Collaborators:  CampusRecovery.cs, CampusConstruction.cs,
//                 CampusBlight.cs, HomeBuildingPanelHost.cs, ButtonReason
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

/// <summary>Draws rebuilding, cleansing and their fights (see the file header). Stateless.</summary>
public static class CampusRecoverySection
{
    /// <summary>Every ruin and every hall on fouled ground. Nothing when the campus is whole.</summary>
    public static void FillAll(VBoxContainer box, GuildSaveData save, Action<string> say, Action onChanged)
    {
        Clear(box);
        if (save?.Cycle == null)
        {
            return;
        }
        bool headed = false;
        foreach (var b in save.Buildings)
        {
            bool ruin = b.RuinedAtTier > 0;
            if (!ruin && !(b.Tier > 0 && b.IsPlaced && b.BlightLevel > 0))
            {
                continue;
            }
            if (!headed)
            {
                headed = true;
                AddLine(box, "Damage to the campus", UITheme.Gold);
            }
            string id = b.Id;
            if (ruin)
            {
                AddLine(box, $"{b.Name} is a ruin. Rebuilding returns it to tier {b.RuinedAtTier} where it stood.", UITheme.TextPrimary);
                AddButton(box, $"Rebuild {b.Name} ({CampusConstruction.RebuildCost(b)} materials)", CampusConstruction.CannotRebuildReason(save, b), () =>
                {
                    if (CampusConstruction.TryRebuild(save, id))
                    {
                        say?.Invoke($"{b.Name} is rebuilt.");
                        onChanged?.Invoke();
                    }
                });
                AddFight(box, save, CampusRecovery.Recover, id);
                continue;
            }
            var (materials, splinters) = CampusBlight.CleanseCost(b);
            AddLine(box, $"{b.Name} stands on {CampusBlight.LevelName(b.BlightLevel).ToLowerInvariant()} ground."
                         + (b.IsFunctional ? "" : " It does not work until the ground is cleansed by one step."), UITheme.CampusBlightText);
            AddButton(box, $"Cleanse one step ({materials} materials and {splinters} splinters)", CampusBlight.CannotCleanseReason(save, b), () =>
            {
                if (CampusBlight.TryCleanse(save, id) is { } line)
                {
                    say?.Invoke(line);
                    onChanged?.Invoke();
                }
            });
            AddFight(box, save, CampusRecovery.Cleanse, id);
        }
    }

    /// <summary>One building's cleansing fight, for its own card. Nothing when it is not offered.</summary>
    public static void FillFor(VBoxContainer box, GuildSaveData save, string buildingId)
    {
        Clear(box);
        AddFight(box, save, CampusRecovery.Cleanse, buildingId);
    }

    /// <summary>What the fight is for, and its button, when it is offered.</summary>
    public static void AddFight(VBoxContainer box, GuildSaveData save, string kind, string buildingId)
    {
        if (!CampusRecovery.Offered(save, kind, buildingId))
        {
            return;
        }
        var (button, text) = CampusRecovery.Words(save, kind, buildingId);
        AddLine(box, text, UITheme.TextSecondary);
        AddButton(box, button, CampusRecovery.CannotFightReason(save, kind, buildingId),
                  () => CampusRecovery.Launch(box.GetTree(), SaveManager.ActiveSave, kind, buildingId));
    }

    private static void AddButton(VBoxContainer box, string text, string why, Action onPressed)
    {
        var button = MakeButton(text, 0, 32, UITheme.CampusSmallFontSize, isPrimary: why == null);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.Pressed += onPressed;
        box.AddChild(ButtonReason.Wrap(button, why));
    }

    private static void Clear(VBoxContainer box)
    {
        foreach (var child in box.GetChildren())
        {
            child.QueueFree();
        }
    }
}
