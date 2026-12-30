using Godot;
using System.Collections.Generic;
using static CampusUi;

// ============================================================
// CampusSeatPanel.cs
//
// Purpose:        The School Seats room (campus_building_upgrades_
//                 design_v1 §8): one card per school seat the campus
//                 knows, with its tier, the facets held and where the
//                 missing ones come from, the next tier's gate, the
//                 doctrine in force, and the seat's own controls. The
//                 Crucible of Storms' control is the front picker.
// Layer:          UI (campus)
// Collaborators:  Facets.cs (counts, sources, hints), SchoolSeats.cs
//                 (front), Charters.cs (doctrine state),
//                 CampusConstruction (next-tier gate text),
//                 CampusScreen / HomeBuildingPanelHost (hosting),
//                 CampusLocationRegistry ("seats" door).
// ============================================================

/// <summary>The School Seats tab. Standard panel contract.</summary>
public sealed class CampusSeatPanel : CampusPanel
{
    private VBoxContainer _container;

    protected override void OnBuild(ScrollContainer scroll)
    {
        var layout = AddPanelLayout(scroll, "School Seats",
            "One seat per school. You can build a seat once you have unlocked its discipline. Its higher " +
            "tiers need facets, pieces of that school's fragment that you find on expeditions. " +
            "The doctrine of the school you play this timeline is free.");
        layout.AddChild(new HSeparator());

        _container = MakeVBox(10);
        layout.AddChild(_container);
    }

    public override void Refresh()
    {
        if (_container == null)
        {
            return;
        }
        foreach (var child in _container.GetChildren())
        {
            child.QueueFree();
        }

        var save = Ctx?.Save;
        if (save == null)
        {
            _container.AddChild(MakeStubLabel("Select a save slot to see the school seats."));
            return;
        }

        var seats = new List<Building>();
        foreach (var t in BuildingDatabase.LoadAll())
        {
            if (t.IsSchoolSeat)
            {
                seats.Add(t);
            }
        }
        if (seats.Count == 0)
        {
            _container.AddChild(MakeStubLabel("No school seats are known yet."));
            return;
        }
        // The seats that stand come first: they are the ones with something to set.
        seats.Sort((a, b) => (SchoolSeats.Tier(save, a.Id) > 0) != (SchoolSeats.Tier(save, b.Id) > 0)
            ? (SchoolSeats.Tier(save, a.Id) > 0 ? -1 : 1) : string.CompareOrdinal(a.Name, b.Name));
        foreach (var t in seats)
        {
            _container.AddChild(BuildSeatCard(t, save));
        }
    }

    private Control BuildSeatCard(Building template, GuildSaveData save)
    {
        string school = template.SchoolAffinity;
        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", UITheme.MakePanelStyle(UITheme.BgCard, UITheme.Gold));
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left", 12);
        pad.AddThemeConstantOverride("margin_right", 12);
        pad.AddThemeConstantOverride("margin_top", 8);
        pad.AddThemeConstantOverride("margin_bottom", 8);
        card.AddChild(pad);
        var col = MakeVBox(4);
        pad.AddChild(col);

        int tier = SchoolSeats.Tier(save, template.Id);
        int top = SchoolSeatGates.FacetsNeeded(school, template.MaxTier);
        int held = Facets.Count(save, school);
        var title = new Label
        {
            Text = $"{template.Name}  ·  {school}  ·  "
                 + (tier > 0 ? $"tier {tier} / {template.MaxTier}" : "not raised")
                 + (top > 0 ? $"  ·  facets {held} / {top}" : ""),
        };
        title.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        title.AddThemeColorOverride("font_color", UITheme.TextPrimary);
        col.AddChild(title);

        // Facets: what is held and where the rest are.
        foreach (var source in Facets.SourcesFor(school))
        {
            bool has = Facets.Has(save, school, source);
            AddLine(col, (has ? "Held: " : "Missing: ") + Facets.SourceHint(school, source),
                has ? UITheme.Gold : UITheme.TextDim);
        }
        if (Facets.SourcesFor(school).Length == 0)
        {
            AddLine(col, "This school holds no fragment of its own, so it counts your facets of every school.", UITheme.TextDim);
        }

        // The next tier's gate, in the construction path's own words.
        if (tier < template.MaxTier)
        {
            string why = CampusConstruction.CannotBuildReason(save, template.Id);
            AddLine(col, why == null
                    ? "The next tier can be raised now, from the campus build list."
                    : $"Next tier: {why}",
                UITheme.TextPrimary);
        }

        // Doctrine state.
        var doctrineTier = Charters.DoctrineTier(template);
        if (doctrineTier != null && tier >= doctrineTier.Tier)
        {
            var entry = Charters.EntryFor(save, template.Id);
            var active = entry != null ? Charters.Doctrine(template.Id, entry.DoctrineId) : null;
            AddLine(col, active == null
                    ? "No doctrine is active. Choose one on this seat's card in the city."
                    : CampusBlight.IsBlighted(save, template.Id)
                        ? $"{active.Name} is dark: the ground under the seat is blighted."
                    : Charters.IsRefitting(save, template.Id)
                        ? $"{active.Name} holds from the next moon."
                        : $"In force: {active.Name}.",
                UITheme.TextPrimary);
        }

        // The seat's own controls.
        if (tier >= 1 && template.Id == SchoolSeats.CollegiumId)
        {
            AddLine(col, "Choose what to leave and what to take before a party sets out. The swap lasts for one expedition. "
                + "The cards on offer change after each expedition and at each new moon.", UITheme.TextSecondary);
        }
        foreach (var (key, label) in tier >= 1 ? SchoolSeats.PickersAt(save, template.Id) : new())
        {
            col.AddChild(BuildChoicePicker(save, key, label));
        }
        if (template.Id == SchoolSeats.CrucibleId && tier >= 1)
        {
            if (SchoolSeats.IsWildStorm(save))
            {
                // Blighted ground (§11c): the storm will not be steered.
                AddLine(col,
                    $"The Crucible stands on blighted ground and the storm has slipped its leash. This moon's " +
                    $"front is {SchoolSeats.WildFront(save)}, and every Elementalist opens a fight with " +
                    $"{SchoolSeats.BlightedFrontCharges} of it. Its doctrine is dark. Cleanse the land to steer it again.",
                    UITheme.CampusBlightText);
            }
            else
            {
                col.AddChild(BuildFrontPicker(save));
            }
        }
        return card;
    }

    /// <summary>The Crucible's front: the element every Elementalist opens a fight in.</summary>
    private Control BuildFrontPicker(GuildSaveData save)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var lbl = new Label { Text = "Front (this timeline):" };
        lbl.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        row.AddChild(lbl);

        var options = new ElementTag?[] { null, ElementTag.Fire, ElementTag.Ice, ElementTag.Storm, ElementTag.Earth };
        var picker = new OptionButton { CustomMinimumSize = new Vector2(160, 30) };
        picker.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        var current = SchoolSeats.Front(save);
        int selected = 0;
        for (int i = 0; i < options.Length; i++)
        {
            picker.AddItem(options[i].HasValue ? options[i].Value.ToString() : "None", i);
            if (options[i] == current)
            {
                selected = i;
            }
        }
        picker.Select(selected);
        picker.ItemSelected += idx =>
        {
            if (idx >= 0 && idx < options.Length)
            {
                SchoolSeats.SetFront(Ctx?.Save, options[(int)idx]);
            }
        };
        row.AddChild(picker);
        return row;
    }

    /// <summary>A choice made at home (SchoolSeats.PickersAt).</summary>
    private Control BuildChoicePicker(GuildSaveData save, string key, string label)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var lbl = new Label { Text = label };
        lbl.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        row.AddChild(lbl);

        var options = SchoolSeats.ChoicesAt(save, key);
        var picker = new OptionButton { CustomMinimumSize = new Vector2(160, 30) };
        picker.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        string current = SchoolSeats.Choice(save, key);
        for (int i = 0; i < options.Count; i++)
        {
            picker.AddItem(options[i].label, i);
            if (options[i].id == current)
            {
                picker.Select(i);
            }
        }
        picker.ItemSelected += idx =>
        {
            SchoolSeats.SetChoice(Ctx?.Save, key, options[(int)idx].id);
            Callable.From(Refresh).CallDeferred();   // what can be lent depends on what is set aside
        };
        row.AddChild(picker);
        return row;
    }
}
