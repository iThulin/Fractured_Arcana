using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// StrategicView.ConvergencePosting.cs  (partial of StrategicView)
//
// Purpose:        The Posting: the finale's one screen that is not a
//                 chronicle panel. The player posts each companion to
//                 one of the three fronts or to the hall, and sets the
//                 order the fronts are fought in.
// Layer:          UI (strategic)
// Collaborators:  StrategicView.Convergence.cs (the "posting" step, the
//                 front roster, the columns), ConvergenceState.cs
//                 (Postings, FrontOrder), CompanionRoster.cs
//                 (RunRosterIds fields the posting in each finale
//                 fight), UITheme.cs
// See:            docs/convergence_finale_v3_siege.md (section 3)
//
// Rules: a place holds at most MaxPartySize. The walls cannot begin
// until everyone who can fight is posted, or every place is full.
// Injured companions cannot be posted. Every change is saved at once,
// so a reload returns to the screen as it was left.
// Also the Muster, shown before the hall fights when a lost front sent
// survivors back: the player chooses who stands in the hall, up to the
// same cap, from the hall's own posting and the survivors, each shown
// with the health they carry.
// Allied and coerced archmages are posted here too, at most two to a
// place. They take no party slot: their power works in that place's
// fights (ConvergencePowers.cs, siege spec section 6).
// ============================================================

public partial class StrategicView
{
    private const string ConvergencePostingName = "ConvergencePostingUI";
    /// <summary>Above the strategic HUD (90) and its time bar (91), below the pause menu (100).</summary>
    private const int ConvergencePostingLayer = 95;
    private const int ConvergencePostingMargin = 48;
    private const int ConvergencePostingGap = 12;

    private CanvasLayer _convergencePosting;
    private Action _convergencePostingDone;

    /// <summary>The four places, the fronts in the order they are fought and the hall last.</summary>
    private static List<string> ConvergencePostingPlaces(ConvergenceState conv)
    {
        var places = new List<string>();
        for (int slot = 0; slot < ConvergenceFronts.Length; slot++)
        {
            places.Add(ConvergenceFrontAt(conv, slot));
        }
        places.Add(ConvergenceState.HallPosting);
        return places;
    }

    private static string ConvergencePlaceName(string place) =>
        place == ConvergenceState.HallPosting ? "The Hall" : ConvergenceFrontName(place);

    /// <summary>Everyone who can stand at a posting: recruited, alive and not injured.</summary>
    private static List<Companion> ConvergencePostable(GuildSaveData save)
    {
        var able = new List<Companion>();
        foreach (Companion c in save.Companions)
        {
            if (c != null && c.IsRecruited && !c.IsPermadead && !c.IsInjured)
            {
                able.Add(c);
            }
        }
        return able;
    }

    /// <summary>Open the Posting. <paramref name="done"/> runs when the player sends the
    /// defenders out. Each place gets an entry, and anyone who can no longer be posted (or
    /// was somehow posted twice) is dropped from the saved postings first.</summary>
    private void ConvergenceShowPosting(Action done)
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            done?.Invoke();
            return;
        }
        _convergencePostingDone = done;

        conv.Postings ??= new Dictionary<string, List<string>>();
        var able = new HashSet<string>();
        foreach (Companion c in ConvergencePostable(save))
        {
            able.Add(c.Id);
        }
        var seen = new HashSet<string>();
        foreach (string place in ConvergencePostingPlaces(conv))
        {
            if (!conv.Postings.TryGetValue(place, out List<string> ids) || ids == null)
            {
                ids = new List<string>();
                conv.Postings[place] = ids;
            }
            ids.RemoveAll(id => !able.Contains(id) || !seen.Add(id));
        }
        conv.ArchmagePostings ??= new Dictionary<string, List<string>>();
        List<string> archmages = ConvergencePowers.Postable(save);
        foreach (string place in ConvergencePostingPlaces(conv))
        {
            if (!conv.ArchmagePostings.TryGetValue(place, out List<string> ids) || ids == null)
            {
                conv.ArchmagePostings[place] = ids = new List<string>();
            }
            ids.RemoveAll(id => !archmages.Contains(id) || !seen.Add(id));
        }
        SaveManager.MarkDirty();
        ConvergencePostingRebuild();
    }

    private void ConvergencePostingClose()
    {
        if (_convergencePosting != null && IsInstanceValid(_convergencePosting))
        {
            _convergencePosting.QueueFree();
        }
        _convergencePosting = null;
    }

    private static Label ConvergencePostingLabel(string text, int size, Color color, bool wrap = true)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        if (wrap)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        return label;
    }

    private static Button ConvergencePostingButton(string text, bool primary, bool enabled, Action pressed)
    {
        var button = new Button { Text = text, Disabled = !enabled };
        UITheme.ApplyButtonStyle(button, primary);
        button.AddThemeFontSizeOverride("font_size", UITheme.FontSizeSmall);
        if (enabled && pressed != null)
        {
            button.Pressed += pressed;
        }
        return button;
    }

    /// <summary>Build the screen afresh from the save. Called after every change: the screen
    /// is small, and one path from state to picture cannot drift.</summary>
    private void ConvergencePostingRebuild()
    {
        ConvergencePostingClose();
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            return;
        }
        int cap = Math.Max(1, save.MaxPartySize);
        List<string> places = ConvergencePostingPlaces(conv);
        List<Companion> able = ConvergencePostable(save);

        var postedAt = new Dictionary<string, string>();   // companion id, then place
        foreach (string place in places)
        {
            foreach (string id in conv.Postings[place])
            {
                postedAt[id] = place;
            }
        }
        var waiting = new List<Companion>();
        foreach (Companion c in able)
        {
            if (!postedAt.ContainsKey(c.Id))
            {
                waiting.Add(c);
            }
        }
        bool everyPlaceFull = true;
        foreach (string place in places)
        {
            everyPlaceFull &= conv.Postings[place].Count >= cap;
        }

        _convergencePosting = new CanvasLayer { Name = ConvergencePostingName, Layer = ConvergencePostingLayer };
        AddChild(_convergencePosting);
        var sheet = new ColorRect { Color = UITheme.BgDeep, MouseFilter = Control.MouseFilterEnum.Stop };
        sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _convergencePosting.AddChild(sheet);

        var margin = new MarginContainer();
        margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        foreach (string side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, ConvergencePostingMargin);
        }
        _convergencePosting.AddChild(margin);

        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", ConvergencePostingGap);
        margin.AddChild(page);

        Label title = ConvergencePostingLabel("The Posting", UITheme.CampusTitleFontSize, UITheme.GlassTitle, wrap: false);
        title.AddThemeFontOverride("font", UITheme.GlassDisplayFont);
        page.AddChild(title);
        page.AddChild(ConvergencePostingLabel(
            "Post each companion to one of the three fronts or to the hall. You fight at every front yourself, "
            + "in the order shown, and then in the hall. Whoever is posted at a place fights beside you there and nowhere else. "
            + $"A place holds {cap} at most. A front fought later is harder: each card says how.",
            UITheme.NarrativeBodyFontSize, UITheme.TextSecondary));

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        page.AddChild(scroll);
        var body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", ConvergencePostingGap);
        scroll.AddChild(body);

        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", ConvergencePostingGap);
        body.AddChild(columns);
        for (int i = 0; i < places.Count; i++)
        {
            columns.AddChild(ConvergencePostingColumn(save, conv, places[i], i, cap));
        }

        // Everyone still to post, with a button for each place.
        body.AddChild(ConvergencePostingLabel(
            waiting.Count > 0 ? "Not yet posted" : "Everyone is posted.",
            UITheme.NarrativeTitleFontSize, UITheme.TextPrimary, wrap: false));
        foreach (Companion c in waiting)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", ConvergencePostingGap);
            Label who = ConvergencePostingLabel($"{c.Name}, {c.School}", UITheme.NarrativeBodyFontSize, UITheme.TextPrimary, wrap: false);
            who.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(who);
            foreach (string place in places)
            {
                string to = place;
                string id = c.Id;
                bool room = conv.Postings[place].Count < cap;
                Button post = ConvergencePostingButton(ConvergencePlaceName(place), false, room,
                    () => ConvergencePostingAssign(id, to));
                post.TooltipText = room
                    ? $"Post {c.Name} to {ConvergencePlaceName(place)}."
                    : $"{ConvergencePlaceName(place)} is full ({cap}).";
                row.AddChild(post);
            }
            body.AddChild(row);
        }
        int injured = 0;
        foreach (Companion c in save.Companions)
        {
            if (c != null && c.IsRecruited && !c.IsPermadead && c.IsInjured)
            {
                injured++;
            }
        }
        if (injured > 0)
        {
            body.AddChild(ConvergencePostingLabel(
                injured == 1 ? "1 companion is injured and cannot be posted." : $"{injured} companions are injured and cannot be posted.",
                UITheme.FontSizeSmall, UITheme.TextDim));
        }

        List<string> idle = ConvergencePostingArchmages(save, conv, places, body);

        // The way out: only once nobody who could stand somewhere is left unposted.
        bool ready = (waiting.Count == 0 || everyPlaceFull) && idle.Count == 0;
        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", ConvergencePostingGap);
        string status = ready
            ? (waiting.Count > 0 ? $"Every place is full. {waiting.Count} will not fight." : "Everyone has a place.")
            : waiting.Count == 0 || everyPlaceFull
                ? (idle.Count == 1 ? "1 archmage is still to be posted." : $"{idle.Count} archmages are still to be posted.")
            : (waiting.Count == 1 ? "1 companion is still to be posted." : $"{waiting.Count} companions are still to be posted.");
        Label statusLabel = ConvergencePostingLabel(status, UITheme.NarrativeBodyFontSize,
            ready ? UITheme.TextSecondary : UITheme.Warning, wrap: false);
        statusLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        footer.AddChild(statusLabel);
        var go = new Button { Text = "Hold the walls", Disabled = !ready };
        UITheme.ApplyGlassButtonStyle(go, isPrimary: true);
        if (ready)
        {
            go.Pressed += ConvergencePostingBegin;
        }
        footer.AddChild(go);
        page.AddChild(footer);
    }

    /// <summary>One place's card: when it is fought, who attacks it, and who stands there.</summary>
    private Control ConvergencePostingColumn(GuildSaveData save, ConvergenceState conv, string place, int index, int cap)
    {
        bool hall = place == ConvergenceState.HallPosting;
        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UITheme.MakeGlassPanelStyle(quiet: true));
        var inset = new MarginContainer();
        foreach (string side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
        {
            inset.AddThemeConstantOverride(side, ConvergencePostingGap);
        }
        card.AddChild(inset);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", ConvergencePostingGap / 2);
        inset.AddChild(box);

        string[] when = { "Fought first", "Fought second", "Fought third" };
        box.AddChild(ConvergencePostingLabel(hall ? "Fought last" : when[index],
            UITheme.FontSizeSmall, UITheme.GoldDim, wrap: false));
        box.AddChild(ConvergencePostingLabel(ConvergencePlaceName(place),
            UITheme.NarrativeTitleFontSize, UITheme.GlassTitle));

        if (hall)
        {
            box.AddChild(ConvergencePostingLabel(
                "Every fight after the walls is fought here. Whatever comes through a lost front arrives here too.",
                UITheme.FontSizeSmall, UITheme.TextSecondary));
        }
        else
        {
            int slot = index;
            var order = new HBoxContainer();
            order.AddThemeConstantOverride("separation", ConvergencePostingGap / 2);
            order.AddChild(ConvergencePostingButton("Fight earlier", false, slot > 0,
                () => ConvergencePostingSwap(slot, slot - 1)));
            order.AddChild(ConvergencePostingButton("Fight later", false, slot < ConvergenceFronts.Length - 1,
                () => ConvergencePostingSwap(slot, slot + 1)));
            box.AddChild(order);

            List<string> marching = ConvergenceColumnsAt(save, place);
            ConvergenceFrontRoster(marching, slot, out List<string> opening, out List<string> middle, out List<string> last);
            box.AddChild(ConvergencePostingLabel(
                $"Attackers: {opening.Count} to open, {middle.Count} more at round 3, {last.Count} more at round 5.",
                UITheme.FontSizeSmall, UITheme.TextSecondary));
            if (slot > 0)
            {
                bool gateFront = place == "stair";
                box.AddChild(ConvergencePostingLabel(slot == 1
                    ? "Because it is second: 1 more attacker in the opening force, "
                      + (gateFront ? "the gate's doors at half strength" : "half the cover in the breach gone")
                      + ", and one attacker already inside."
                    : "Because it is third: 2 more attackers in the opening force, "
                      + (gateFront ? "the gate already down" : "no cover left in the breach")
                      + $", and your companions here start at {ConvergenceState.WoundedDefenderPercent}% health.",
                    UITheme.FontSizeSmall, UITheme.Warning));
            }
            foreach (string seat in marching)
            {
                string lord = ArchmageRegistry.Get(seat)?.DisplayName ?? seat;
                box.AddChild(ConvergencePostingLabel(
                    $"The column of {lord} marches on this front: 2 in the opening force and 1 at round 5.",
                    UITheme.FontSizeSmall, UITheme.Warning));
            }
        }

        List<string> ids = conv.Postings[place];
        box.AddChild(ConvergencePostingLabel($"Posted here: {ids.Count} of {cap}",
            UITheme.FontSizeSmall, UITheme.TextDim, wrap: false));
        if (ids.Count == 0)
        {
            box.AddChild(ConvergencePostingLabel("You stand here alone.", UITheme.NarrativeBodyFontSize, UITheme.TextDim));
        }
        foreach (string id in ids)
        {
            Companion who = save.Companions.Find(c => c != null && c.Id == id);
            if (who == null)
            {
                continue;
            }
            string from = place;
            string member = id;
            Button recall = ConvergencePostingButton($"{who.Name}, {who.School}", false, true,
                () => ConvergencePostingRecall(member, from));
            recall.TooltipText = $"Recall {who.Name} from {ConvergencePlaceName(place)}.";
            box.AddChild(recall);
        }
        if (ids.Count > 0)
        {
            box.AddChild(ConvergencePostingLabel("Select a name to recall them.", UITheme.FontSizeSmall, UITheme.TextDim));
        }
        foreach (string id in conv.ArchmagePostings[place])
        {
            string member = id;
            box.AddChild(ConvergencePostingButton($"{ArchmageRegistry.Get(id).FullName}, archmage", false, true,
                () => ConvergencePostingArchmage(member, null)));
        }
        return card;
    }

    /// <summary>The allied and coerced archmages: what each does, when, and a button for each
    /// place. Returns those still to be posted.</summary>
    private List<string> ConvergencePostingArchmages(GuildSaveData save, ConvergenceState conv, List<string> places, VBoxContainer body)
    {
        var idle = new List<string>();
        List<string> archmages = ConvergencePowers.Postable(save);
        if (archmages.Count == 0)
        {
            return idle;
        }
        body.AddChild(ConvergencePostingLabel("Archmages", UITheme.NarrativeTitleFontSize, UITheme.TextPrimary, wrap: false));
        body.AddChild(ConvergencePostingLabel(
            "An archmage takes no party slot and cannot be hurt. Their power works in every fight at the place you post them to, "
            + $"and nowhere else. A place holds {ConvergencePowers.ArchmagesPerPlace} archmages at most.",
            UITheme.FontSizeSmall, UITheme.TextSecondary));
        foreach (string id in archmages)
        {
            ArchmageDefinition who = ArchmageRegistry.Get(id);
            bool allied = save.Cycle.Campaign.GetDisposition(id) == ArchmageDisposition.Allied;
            string at = places.Find(place => conv.ArchmagePostings[place].Contains(id));
            if (at == null)
            {
                idle.Add(id);
            }
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", ConvergencePostingGap);
            var words = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            words.AddChild(ConvergencePostingLabel(
                $"{who.FullName}, {(allied ? "allied" : "coerced")}: {(at == null ? "not yet posted" : ConvergencePlaceName(at))}",
                UITheme.NarrativeBodyFontSize, UITheme.TextPrimary));
            words.AddChild(ConvergencePostingLabel(
                $"At the start of {(allied ? "each of your turns" : "every second turn, from round 2")}: {who.AllyAbilityDescription}",
                UITheme.FontSizeSmall, UITheme.TextSecondary));
            if (!allied)
            {
                words.AddChild(ConvergencePostingLabel(
                    "You forced them to come. Their loyalty is not certain: they may turn against you before the first fight in the hall.",
                    UITheme.FontSizeSmall, UITheme.Warning));
            }
            row.AddChild(words);
            foreach (string place in places)
            {
                string to = place;
                string member = id;
                bool room = conv.ArchmagePostings[place].Count < ConvergencePowers.ArchmagesPerPlace;
                Button post = ConvergencePostingButton(
                    room || at == place ? ConvergencePlaceName(place) : $"{ConvergencePlaceName(place)} (full)",
                    at == place, room && at != place, () => ConvergencePostingArchmage(member, to));
                post.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                row.AddChild(post);
            }
            body.AddChild(row);
        }
        return idle;
    }

    /// <summary>Post an archmage to a place, or recall them when <paramref name="place"/> is null.</summary>
    private void ConvergencePostingArchmage(string id, string place)
    {
        var conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        if (conv?.ArchmagePostings == null
            || (place != null && conv.ArchmagePostings[place].Count >= ConvergencePowers.ArchmagesPerPlace))
        {
            return;
        }
        foreach (List<string> ids in conv.ArchmagePostings.Values)
        {
            ids.Remove(id);
        }
        if (place != null)
        {
            conv.ArchmagePostings[place].Add(id);
        }
        SaveManager.MarkDirty();
        ConvergencePostingRebuild();
    }

    private void ConvergencePostingAssign(string companionId, string place)
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv?.Postings == null || !conv.Postings.TryGetValue(place, out List<string> ids))
        {
            return;
        }
        if (ids.Count >= Math.Max(1, save.MaxPartySize))
        {
            return;
        }
        foreach (List<string> other in conv.Postings.Values)
        {
            other?.Remove(companionId);   // posted to exactly one place
        }
        ids.Add(companionId);
        SaveManager.MarkDirty();
        ConvergencePostingRebuild();
    }

    private void ConvergencePostingRecall(string companionId, string place)
    {
        var conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        if (conv?.Postings == null || !conv.Postings.TryGetValue(place, out List<string> ids))
        {
            return;
        }
        ids.Remove(companionId);
        SaveManager.MarkDirty();
        ConvergencePostingRebuild();
    }

    /// <summary>Two fronts trade places in the order. Each keeps whoever is posted to it.</summary>
    private void ConvergencePostingSwap(int a, int b)
    {
        var conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        if (conv?.FrontOrder == null || a < 0 || b < 0 || a >= conv.FrontOrder.Count || b >= conv.FrontOrder.Count)
        {
            return;
        }
        (conv.FrontOrder[a], conv.FrontOrder[b]) = (conv.FrontOrder[b], conv.FrontOrder[a]);
        SaveManager.MarkDirty();
        ConvergencePostingRebuild();
    }

    private void ConvergencePostingBegin()
    {
        var conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        if (conv != null)
        {
            var said = new List<string>();
            foreach (string place in ConvergencePostingPlaces(conv))
            {
                int count = conv.Postings != null && conv.Postings.TryGetValue(place, out List<string> ids) && ids != null ? ids.Count : 0;
                said.Add($"{place} {count}");
            }
            GD.Print($"[Convergence] Posted, in fighting order: {string.Join(", ", said)}.");
        }
        SaveManager.SaveIfDirty();
        ConvergencePostingClose();
        Action done = _convergencePostingDone;
        _convergencePostingDone = null;
        done?.Invoke();
    }

    // ══════════════════════════════════════════════════════════════════════
    //  The Muster (a lost front's survivors, before the hall fights)
    // ══════════════════════════════════════════════════════════════════════

    /// <summary>Open the Muster. <paramref name="done"/> runs when the player goes in.</summary>
    private void ConvergenceShowMuster(Action done)
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            done?.Invoke();
            return;
        }
        _convergencePostingDone = done;
        conv.Postings ??= new Dictionary<string, List<string>>();
        if (!conv.Postings.TryGetValue(ConvergenceState.HallPosting, out List<string> hall) || hall == null)
        {
            conv.Postings[ConvergenceState.HallPosting] = new List<string>();
        }
        conv.FallenBack ??= new List<string>();
        conv.FallenBack.RemoveAll(id => conv.Postings[ConvergenceState.HallPosting].Contains(id));
        SaveManager.MarkDirty();
        ConvergenceMusterRebuild();
    }

    private static string ConvergenceCarriedText(ConvergenceState conv, string id) =>
        conv.CompanionHealth != null && conv.CompanionHealth.TryGetValue(id, out int health)
            ? $"carrying {health} health"
            : "unhurt";

    private void ConvergenceMusterRebuild()
    {
        ConvergencePostingClose();
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv == null)
        {
            return;
        }
        int cap = Math.Max(1, save.MaxPartySize);
        List<string> hall = conv.Postings[ConvergenceState.HallPosting];

        _convergencePosting = new CanvasLayer { Name = ConvergencePostingName, Layer = ConvergencePostingLayer };
        AddChild(_convergencePosting);
        var sheet = new ColorRect { Color = UITheme.BgDeep, MouseFilter = Control.MouseFilterEnum.Stop };
        sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _convergencePosting.AddChild(sheet);

        var margin = new MarginContainer();
        margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        foreach (string side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, ConvergencePostingMargin);
        }
        _convergencePosting.AddChild(margin);
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", ConvergencePostingGap);
        margin.AddChild(page);

        Label title = ConvergencePostingLabel("The Muster", UITheme.CampusTitleFontSize, UITheme.GlassTitle, wrap: false);
        title.AddThemeFontOverride("font", UITheme.GlassDisplayFont);
        page.AddChild(title);
        page.AddChild(ConvergencePostingLabel(
            "The survivors of the fronts you lost have fallen back to the hall. Choose who stands with you there. "
            + $"The hall holds {cap} at most. Whoever stands fights every fight in the hall, and keeps the damage they take. "
            + "The rest wait and do not fight.",
            UITheme.NarrativeBodyFontSize, UITheme.TextSecondary));

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        page.AddChild(scroll);
        var body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", ConvergencePostingGap);
        scroll.AddChild(body);

        body.AddChild(ConvergencePostingLabel($"Standing in the hall: {hall.Count} of {cap}",
            UITheme.NarrativeTitleFontSize, UITheme.TextPrimary, wrap: false));
        if (hall.Count == 0)
        {
            body.AddChild(ConvergencePostingLabel("You stand here alone.", UITheme.NarrativeBodyFontSize, UITheme.TextDim));
        }
        foreach (string id in hall)
        {
            string member = id;
            body.AddChild(ConvergenceMusterRow(save, conv, id, "Stand down", true, () => ConvergenceMusterMove(member, false)));
        }

        body.AddChild(ConvergencePostingLabel(
            conv.FallenBack.Count > 0 ? "Waiting" : "Nobody is waiting.",
            UITheme.NarrativeTitleFontSize, UITheme.TextPrimary, wrap: false));
        foreach (string id in conv.FallenBack)
        {
            string member = id;
            body.AddChild(ConvergenceMusterRow(save, conv, id, "Stand in the hall", hall.Count < cap,
                () => ConvergenceMusterMove(member, true)));
        }

        var footer = new HBoxContainer();
        footer.AddThemeConstantOverride("separation", ConvergencePostingGap);
        string status = hall.Count >= cap ? "The hall is full."
            : conv.FallenBack.Count > 0 ? $"There is room for {cap - hall.Count} more."
            : "Everyone who can stand is standing.";
        Label statusLabel = ConvergencePostingLabel(status, UITheme.NarrativeBodyFontSize, UITheme.TextSecondary, wrap: false);
        statusLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        footer.AddChild(statusLabel);
        var go = new Button { Text = "Go in" };
        UITheme.ApplyGlassButtonStyle(go, isPrimary: true);
        go.Pressed += ConvergenceMusterBegin;
        footer.AddChild(go);
        page.AddChild(footer);
    }

    private Control ConvergenceMusterRow(GuildSaveData save, ConvergenceState conv, string id,
        string verb, bool enabled, Action pressed)
    {
        Companion who = save.Companions.Find(c => c != null && c.Id == id);
        string name = who != null ? $"{who.Name}, {who.School}" : id;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", ConvergencePostingGap);
        Label label = ConvergencePostingLabel($"{name}: {ConvergenceCarriedText(conv, id)}",
            UITheme.NarrativeBodyFontSize, UITheme.TextPrimary, wrap: false);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(label);
        Button button = ConvergencePostingButton(verb, false, enabled, pressed);
        if (!enabled)
        {
            button.TooltipText = "The hall is full. Stand someone down first.";
        }
        row.AddChild(button);
        return row;
    }

    /// <summary>Move one companion between the hall's posting and the waiting list.</summary>
    private void ConvergenceMusterMove(string id, bool intoHall)
    {
        var save = SaveManager.ActiveSave;
        var conv = save?.Cycle?.Convergence;
        if (conv?.Postings == null || !conv.Postings.TryGetValue(ConvergenceState.HallPosting, out List<string> hall))
        {
            return;
        }
        if (intoHall)
        {
            if (hall.Count >= Math.Max(1, save.MaxPartySize) || hall.Contains(id))
            {
                return;
            }
            conv.FallenBack.Remove(id);
            hall.Add(id);
        }
        else
        {
            hall.Remove(id);
            if (!conv.FallenBack.Contains(id))
            {
                conv.FallenBack.Add(id);
            }
        }
        SaveManager.MarkDirty();
        ConvergenceMusterRebuild();
    }

    private void ConvergenceMusterBegin()
    {
        var conv = SaveManager.ActiveSave?.Cycle?.Convergence;
        if (conv?.Postings != null && conv.Postings.TryGetValue(ConvergenceState.HallPosting, out List<string> hall))
        {
            GD.Print($"[Convergence] Mustered in the hall: {hall.Count}; waiting: {conv.FallenBack?.Count ?? 0}.");
        }
        SaveManager.SaveIfDirty();
        ConvergencePostingClose();
        Action done = _convergencePostingDone;
        _convergencePostingDone = null;
        done?.Invoke();
    }
}
