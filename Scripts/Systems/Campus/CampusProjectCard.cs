using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// CampusProjectCard.cs
//
// Purpose:        A campus project on screen: what it costs and what is
//                 paid, what proves it, and the buttons that pay, pin,
//                 drill and finish. The building's own card, the end of
//                 a timeline and the Grand Hall's list all draw it from
//                 here, and every button goes through CampusProjects or
//                 CampusConstruction.
// Layer:          UI (code-built)
// Collaborators:  CampusProjects.cs, CampusConstruction.cs,
//                 CampusFunds.cs, ReliefDrill.cs,
//                 HomeBuildingPanelHost.cs, UI/TimelineEndScreen.cs
// See:            docs/eternal_academy_v1.md section 8
// ============================================================

/// <summary>Draws campus projects into a container (see the file header).</summary>
public static class CampusProjectCard
{
    /// <summary>One project in full. <paramref name="say"/> shows a line to the player,
    /// <paramref name="onChanged"/> redraws the caller, and <paramref name="onDrill"/> starts the relief
    /// drill, or is null where it cannot be run.</summary>
    public static void Fill(VBoxContainer box, GuildSaveData save, CampusProjectDefinition def,
                            Action<string> say, Action onChanged, Action onDrill)
    {
        Clear(box);
        if (save?.Cycle == null || def == null)
        {
            return;
        }
        AddLine(box, $"Next: {def.Name} (tier {def.TargetTier}). {def.RewardSummary}", UITheme.Gold, UITheme.CampusBodyFontSize);
        if (!CampusProjects.IsOpen(save, def))
        {
            AddLine(box, CampusProjects.CannotFinishReason(save, def) ?? "", UITheme.TextSecondary);
            return;
        }

        var p = CampusProjects.Progress(save, def.Id);
        var (gold, materials) = CampusProjects.Price(save, def);
        var (owedGold, owedMaterials) = CampusProjects.Remaining(save, def);
        string credit = p.CreditGold + p.CreditMaterials > 0
            ? $" Your proof covered {CampusProjects.CreditText((p.CreditGold, p.CreditMaterials))}." : "";
        AddLine(box, $"Cost: {gold} gold and {materials} materials. Paid: {p.GoldPaid} gold and {p.MaterialsPaid} materials.{credit}{Help(p)}", UITheme.TextPrimary);
        AddLine(box, owedGold + owedMaterials == 0 ? "Nothing is left to pay." : $"Left to pay: {owedGold} gold and {owedMaterials} materials.", UITheme.TextPrimary);

        if (owedGold + owedMaterials > 0)
        {
            AddFunding(box, save, def, owedGold, owedMaterials, say, onChanged);
            CampusAppointmentSection.Add(box, save, def, say, onChanged);
        }
        AddProof(box, save, def, onChanged, onDrill);

        string blocker = CampusConstruction.CannotBuildReason(save, def.BuildingId);
        var finish = AddButton(box, $"Finish {def.Name} (no further cost)", blocker == null, () =>
        {
            bool done = CampusConstruction.TryBuildOrUpgrade(SaveManager.ActiveSave, def.BuildingId);
            say?.Invoke(done ? $"{def.Name} is finished. {def.RewardSummary}{HelpedBy(def)}" : $"{def.Name} could not be finished.");
            onChanged?.Invoke();
        });
        finish.Disabled = blocker != null;
        if (blocker != null)
        {
            AddLine(box, blocker, UITheme.TextSecondary);
        }
    }

    /// <summary>The Grand Hall's list: every other open project with where it stands and its pin. The
    /// hall's own is drawn in full above it.</summary>
    public static void FillList(VBoxContainer box, GuildSaveData save, Action onChanged)
    {
        Clear(box);
        var open = CampusProjects.Open(save);
        open.RemoveAll(d => d.BuildingId == Charters.GrandHallId);
        string pinned = CampusProjects.Pinned(save)?.Id ?? "";
        open.Sort((a, b) => a.Id == b.Id ? 0 : a.Id == pinned ? -1 : b.Id == pinned ? 1 : string.CompareOrdinal(a.Id, b.Id));
        if (open.Count == 0)
        {
            return;
        }
        AddLine(box, "Other campus projects", UITheme.Gold, UITheme.CampusBodyFontSize);
        AddLine(box, "Pin one project. If something it needs can be found in the field, each expedition marks where.", UITheme.TextSecondary);
        foreach (var def in open)
        {
            string where = def.IsLandmark ? CampusProjects.LandmarkName(def)
                                          : BuildingDatabase.GetTemplate(def.BuildingId)?.Name ?? def.BuildingId;
            AddLine(box, $"{def.Name}, {where}. {def.RewardSummary}", UITheme.TextPrimary);
            AddLine(box, CampusProjects.CannotFinishReason(save, def) ?? "Ready to finish on the building's own card.", UITheme.TextSecondary);
            AddPin(box, save, def, onChanged);
        }
    }

    // ── Parts ────────────────────────────────────────────────────────────

    private static string HelpedBy(CampusProjectDefinition def)
        => CampusAppointments.Helpers(SaveManager.ActiveSave, def.Id) is { Count: > 0 } helpers ? $" {helpers[0].Name} helped raise it." : "";

    private static string Help(ProjectProgress p)
        => p.HelpGold + p.HelpMaterials > 0 ? $" A companion covered {CampusProjects.CreditText((p.HelpGold, p.HelpMaterials))}." : "";

    /// <summary>Two amounts and a button. They start at what can be paid now less what a proof may still
    /// cover, so nobody pays for what the field would have given them.</summary>
    private static void AddFunding(VBoxContainer box, GuildSaveData save, CampusProjectDefinition def,
                                   int owedGold, int owedMaterials, Action<string> say, Action onChanged)
    {
        AddLine(box, CampusFunds.Line(save), UITheme.TextSecondary);
        var (keepGold, keepMaterials) = Reserve(save, def);
        int canGold = Math.Min(owedGold, CampusFunds.CapitalGold(save));
        int canMaterials = Math.Min(owedMaterials, CampusFunds.CapitalMaterials(save));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        box.AddChild(row);
        var goldBox = MakeAmount(row, "gold", canGold, Math.Min(canGold, Math.Max(0, owedGold - keepGold)));
        var materialBox = MakeAmount(row, "materials", canMaterials, Math.Min(canMaterials, Math.Max(0, owedMaterials - keepMaterials)));

        var pay = new Button { Text = "Pay in" };
        pay.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        UITheme.ApplyButtonStyle(pay, isPrimary: false);
        pay.Disabled = canGold + canMaterials == 0;
        pay.Pressed += () =>
        {
            int g = (int)goldBox.Value;
            int m = (int)materialBox.Value;
            string line = CampusProjects.TryContribute(SaveManager.ActiveSave, def.Id, g, m)
                          ?? CampusProjects.CannotContributeReason(SaveManager.ActiveSave, def, g, m);
            say?.Invoke(line ?? "Nothing was paid.");
            onChanged?.Invoke();
        };
        row.AddChild(pay);

        if (pay.Disabled)
        {
            AddLine(box, "You have nothing that can pay for construction. Gold and materials you earn on expeditions can.", UITheme.TextSecondary);
        }
        string held = keepGold > 0 && keepMaterials > 0 ? $"{keepGold} gold or {keepMaterials} materials"
                    : keepGold > 0 ? $"{keepGold} gold" : $"{keepMaterials} materials";
        AddLine(box, "What you pay in stays with the project, in later timelines too. You cannot take it back."
                     + (keepGold + keepMaterials > 0 ? $" The amounts leave out up to {held} that your proof may cover. You can raise them to pay in full." : ""),
                UITheme.TextSecondary);
    }

    /// <summary>The most any one route could still cover, in each currency. Nothing once proved.</summary>
    private static (int gold, int materials) Reserve(GuildSaveData save, CampusProjectDefinition def)
    {
        int gold = 0;
        int materials = 0;
        if (!CampusProjects.RouteDone(save, def))
        {
            foreach (var route in def.Routes)
            {
                var c = CampusProjects.CreditFor(save, def, route);
                gold = Math.Max(gold, c.gold);
                materials = Math.Max(materials, c.materials);
            }
        }
        return (gold, materials);
    }

    private static void AddProof(VBoxContainer box, GuildSaveData save, CampusProjectDefinition def,
                                 Action onChanged, Action onDrill)
    {
        if (CampusProjects.IsQualified(save, def))
        {
            AddLine(box, "Proof: done.", UITheme.Gold);
        }
        else if (CampusProjects.RouteDone(save, def))
        {
            AddLine(box, $"Proof: you still need {CampusProjects.SeatMissing(save, def)}. The School Seats room says where to find it.", UITheme.TextPrimary);
        }
        else
        {
            AddLine(box, $"Proof: you need {def.Need}. " + (CampusProjects.SeatMissing(save, def) != null ? "For the expedition:" : "Any one of these is enough:"), UITheme.TextPrimary);
            foreach (var route in def.Routes)
            {
                string cost = route.Days > 0 ? $" Your party is away {route.Days} days longer." : "";
                string fee = route.Fee > 0 ? $" Or pay {route.Fee} gold for the same access, which covers nothing." : "";
                AddLine(box, $"• {route.Summary}: covers {CampusProjects.CreditText(CampusProjects.CreditFor(save, def, route))}.{cost}{fee}", UITheme.TextSecondary);
            }
            AddPin(box, save, def, onChanged);
        }
        if (def.Routes.Exists(r => r.Drill) && onDrill != null)
        {
            AddButton(box, CampusProjects.IsQualified(save, def) ? "Run the relief drill again (practice)" : "Run the relief drill", true, onDrill);
            AddLine(box, "Two martials against two soldiers, for two rounds. It takes no time, nobody is hurt, and it pays nothing. If you have fewer than two martials, you are lent some.", UITheme.TextSecondary);
        }
        else if (def.Routes.Exists(r => r.Drill))
        {
            AddLine(box, "Run the relief drill from the Training Grounds on the campus.", UITheme.TextSecondary);
        }
    }

    private static void AddPin(VBoxContainer box, GuildSaveData save, CampusProjectDefinition def, Action onChanged)
    {
        if (CampusProjects.RouteDone(save, def))
        {
            return;   // nothing left to look for in the field
        }
        bool pinned = CampusProjects.Pinned(save)?.Id == def.Id;
        AddButton(box, pinned ? "Unpin (stop looking on expeditions)" : "Pin (look for this on expeditions)", true, () =>
        {
            CampusProjects.Pin(SaveManager.ActiveSave, pinned ? "" : def.Id);
            onChanged?.Invoke();
        });
    }

    private static SpinBox MakeAmount(HBoxContainer row, string what, int max, int value)
    {
        var amount = new SpinBox
        {
            MinValue = 0, MaxValue = max, Step = 1, Value = value, Rounded = true,
            Editable = max > 0, CustomMinimumSize = new Vector2(96, 0),
        };
        row.AddChild(amount);
        var label = new Label { Text = what };
        label.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        row.AddChild(label);
        return amount;
    }

    private static Button AddButton(VBoxContainer box, string text, bool enabled, Action onPressed)
    {
        var btn = new Button { Text = text, Disabled = !enabled, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
        btn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        UITheme.ApplyButtonStyle(btn, isPrimary: false);
        btn.Pressed += onPressed;
        box.AddChild(btn);
        return btn;
    }

    private static void AddLine(VBoxContainer box, string text, Color color, int size = 0)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        label.AddThemeFontSizeOverride("font_size", size > 0 ? size : UITheme.CampusSmallFontSize);
        label.AddThemeColorOverride("font_color", color);
        box.AddChild(label);
    }

    private static void Clear(VBoxContainer box)
    {
        foreach (var child in box.GetChildren())
        {
            child.QueueFree();
        }
    }
}
