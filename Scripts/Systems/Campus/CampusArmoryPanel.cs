using Godot;
using static CampusUi;

// ============================================================
// CampusArmoryPanel.cs
//
// Purpose:        The Armory tab: pick a unit, see its equipped
//                 loadout, and equip/swap from the unequipped pool.
// Layer:          UI
// Collaborators:  CampusPanel.cs (base), CampusContext.cs,
//                 EquipmentLoadout.cs (save.Armory does all mutation),
//                 ItemDatabase.cs, UITheme.RarityColor
// See:            docs/archive/campus_tab_extraction_v1.md (Phase 2)
// ============================================================

/// <summary>Armory. Every mutation goes through <c>save.Armory</c>
/// (<see cref="EquipmentLoadout"/>); this panel renders and dispatches.
///
/// <para><b>Selection state is intentionally sticky across refreshes.</b> <c>_selectedUnitId</c>
/// and <c>_slotFilter</c> survive a <see cref="Refresh"/> because the whole tab rebuilds on
/// every equip, and losing the selected unit mid-outfitting would be maddening. Switching
/// units DOES reset the filter to "All", which is deliberate: the previous unit's filter is
/// rarely the right one for the next.</para>
///
/// <para>This is the panel that most argued for a stateful CampusPanel over a static
/// <c>BuildInto</c> renderer. It holds three pieces of live selection state that a static
/// builder would have had to thread through parameters.</para>
///
/// <para><b>EnsureStarterItems did not move.</b> It seeds save data rather than drawing
/// anything, and is already invoked from the shell's slot-selection path. It stays with the
/// other Ensure* seeding on CampusScreen.</para>
///
/// <para>Extracted from <c>CampusScreen</c> on 2026-08-03, unchanged.</para></summary>
public sealed class CampusArmoryPanel : CampusPanel
{
    private VBoxContainer _container;
    private string _selectedUnitId = null;   // which unit we're equipping
    private string _gearLock = null;          // why that unit's gear is locked, or null
    private string _slotFilter = "All";      // "All", "Weapon", "Armor", "Trinket"

    protected override void OnBuild(ScrollContainer scroll)
    {
        var outer = MakeMargins(20, 16);
        scroll.AddChild(outer);

        _container = MakeVBox(12);
        _container.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        outer.AddChild(_container);

        Refresh();
    }

    public override void Refresh()
    {
        if (_container == null)
            return;

        foreach (Node child in _container.GetChildren())
            child.QueueFree();

        var save = Ctx?.Save;
        if (save == null)
        {
            _container.AddChild(MakeStubLabel("No save loaded."));
            return;
        }

        Ctx.RefreshGold?.Invoke();
        ItemDatabase.LoadAll();

        // ── Unit selector ────────────────────────────────────────────────
        AddSectionHeader(_container, "Equip To");
        BuildUnitSelector(save);

        // ── Currently equipped ───────────────────────────────────────────
        // 2026-12-24: gear is locked while its wearer is away (EquipRules.LockReason).
        _gearLock = _selectedUnitId != null ? EquipRules.LockReason(save.Cycle, _selectedUnitId) : null;
        if (_selectedUnitId != null)
        {
            AddSectionHeader(_container, "Equipped");
            if (_gearLock != null)
            {
                var lockNote = new Label
                {
                    Text = _gearLock,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                };
                lockNote.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
                lockNote.AddThemeColorOverride("font_color", UITheme.Warning);
                _container.AddChild(lockNote);
            }
            BuildEquippedPanel(save);
        }

        // ── Unequipped items ─────────────────────────────────────────────
        AddSectionHeader(_container, "Armory");
        BuildUnequippedPanel(save);

        // ── Scrolls and spellglass moved to the Scribe's Tower (2026-09-29,
        // spec D7): this tab keeps a pointer so the old habit still lands. ──
        _container.AddChild(new HSeparator());
        var scribeNote = new Label
        {
            Text = "Scrolls and spellglass are made at the Scribe's Tower; what it makes waits here.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        scribeNote.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        scribeNote.Modulate = UITheme.CampusSubtleText;
        _container.AddChild(scribeNote);
    }

    // ── Unit selector row ────────────────────────────────────────────────

    private void BuildUnitSelector(GuildSaveData save)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        _container.AddChild(row);

        // Wizard button (always present)
        AddUnitSelectorButton(row, "wizard", "Wizard", UITheme.Violet);

        // Active party companions
        foreach (var companionId in save.ActivePartyCompanionIds)
        {
            var companion = save.Companions.Find(c => c.Id == companionId);
            if (companion == null || companion.IsPermadead)
                continue;

            AddUnitSelectorButton(row, companion.Id, companion.Name, UITheme.Success);
        }
    }

    private void AddUnitSelectorButton(HBoxContainer row, string unitId, string label, Color accentColor)
    {
        bool isSelected = _selectedUnitId == unitId;

        var btn = new Button
        {
            Text = label,
            ToggleMode = true,
            ButtonPressed = isSelected,
            CustomMinimumSize = new Vector2(120, 36),
        };
        btn.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);

        if (isSelected)
            btn.AddThemeColorOverride("font_color", accentColor);

        string captured = unitId;
        btn.Pressed += () =>
        {
            _selectedUnitId = captured;
            _slotFilter = "All"; // reset filter on unit switch
            Refresh();
        };

        row.AddChild(btn);
    }

    // ── Equipped panel ───────────────────────────────────────────────────

    private void BuildEquippedPanel(GuildSaveData save)
    {
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", UITheme.PaddingNormal);
        grid.AddThemeConstantOverride("v_separation", UITheme.PaddingNormal);
        grid.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _container.AddChild(grid);

        foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
        {
            var loadout = save.Armory.GetLoadout(_selectedUnitId);
            var instanceId = loadout.GetSlot(slot);
            var item = instanceId != null ? save.Armory.GetInstance(instanceId) : null;

            var card = BuildItemSlotCard(slot, item, save);
            grid.AddChild(card);
        }

        // Edge M6 (R9): the belt, two slots, under the three equipment slots.
        var beltGrid = new GridContainer { Columns = 3 };
        beltGrid.AddThemeConstantOverride("h_separation", UITheme.PaddingNormal);
        beltGrid.AddThemeConstantOverride("v_separation", UITheme.PaddingNormal);
        beltGrid.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _container.AddChild(beltGrid);
        var belt = save.Armory.GetBelt(_selectedUnitId);
        for (int i = 0; i < UnitLoadout.BeltSlots; i++)
            beltGrid.AddChild(BuildBeltSlotCard(i, i < belt.Count ? belt[i] : null, save));
    }

    /// <summary>Edge M6: a belt slot card. Same frame as the equipment cards.</summary>
    private Control BuildBeltSlotCard(int index, ItemInstance item, GuildSaveData save)
    {
        var panel = new PanelContainer();
        panel.CustomMinimumSize = new Vector2(180, 90);
        var style = new StyleBoxFlat
        {
            BgColor = UITheme.SurfaceLight,
            BorderColor = item != null ? UITheme.RarityColor(item.Rarity) : UITheme.Neutral,
            CornerRadiusTopLeft = UITheme.CornerRadius - 1,
            CornerRadiusTopRight = UITheme.CornerRadius - 1,
            CornerRadiusBottomLeft = UITheme.CornerRadius - 1,
            CornerRadiusBottomRight = UITheme.CornerRadius - 1,
            BorderWidthTop = UITheme.BorderWidth - 1,
            BorderWidthBottom = UITheme.BorderWidth - 1,
            BorderWidthLeft = UITheme.BorderWidth - 1,
            BorderWidthRight = UITheme.BorderWidth - 1,
            ContentMarginLeft = UITheme.PaddingNormal + 2,
            ContentMarginRight = UITheme.PaddingNormal + 2,
            ContentMarginTop = UITheme.PaddingNormal,
            ContentMarginBottom = UITheme.PaddingNormal,
        };
        panel.AddThemeStyleboxOverride("panel", style);
        var vbox = MakeVBox(4);
        panel.AddChild(vbox);

        var slotLbl = new Label { Text = $"BELT {index + 1}" };
        slotLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        slotLbl.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        vbox.AddChild(slotLbl);

        if (item == null)
        {
            var emptyLbl = new Label { Text = "- Empty -" };
            emptyLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
            emptyLbl.AddThemeColorOverride("font_color", UITheme.TextDim);
            vbox.AddChild(emptyLbl);
            return panel;
        }

        var nameLbl = new Label { Text = item.Name, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        nameLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
        nameLbl.AddThemeColorOverride("font_color", UITheme.RarityColor(item.Rarity));
        vbox.AddChild(nameLbl);

        var unequipBtn = new Button { Text = "Unequip", CustomMinimumSize = new Vector2(0, 24), Disabled = _gearLock != null };
        unequipBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        string iid = item.InstanceId;
        unequipBtn.Pressed += () =>
        {
            save.Armory.UnequipBelt(_selectedUnitId, iid);
            SaveManager.Save();
            Refresh();
        };
        vbox.AddChild(unequipBtn);
        return panel;
    }

    private Control BuildItemSlotCard(EquipmentSlot slot, ItemInstance item, GuildSaveData save)
    {
        var panel = new PanelContainer();
        panel.CustomMinimumSize = new Vector2(180, 90);

        var style = new StyleBoxFlat
        {
            BgColor = UITheme.SurfaceLight,
            BorderColor = item != null ? UITheme.RarityColor(item.Rarity) : UITheme.Neutral,
            CornerRadiusTopLeft = UITheme.CornerRadius - 1,
            CornerRadiusTopRight = UITheme.CornerRadius - 1,
            CornerRadiusBottomLeft = UITheme.CornerRadius - 1,
            CornerRadiusBottomRight = UITheme.CornerRadius - 1,
            BorderWidthTop = UITheme.BorderWidth - 1,
            BorderWidthBottom = UITheme.BorderWidth - 1,
            BorderWidthLeft = UITheme.BorderWidth - 1,
            BorderWidthRight = UITheme.BorderWidth - 1,
            ContentMarginLeft = UITheme.PaddingNormal + 2,
            ContentMarginRight = UITheme.PaddingNormal + 2,
            ContentMarginTop = UITheme.PaddingNormal,
            ContentMarginBottom = UITheme.PaddingNormal,
        };
        panel.AddThemeStyleboxOverride("panel", style);

        var vbox = MakeVBox(4);
        panel.AddChild(vbox);

        // Slot label
        var slotLbl = new Label { Text = slot.ToString().ToUpper() };
        slotLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        slotLbl.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        vbox.AddChild(slotLbl);

        if (item != null)
        {
            // Item name
            var nameLbl = new Label { Text = item.Name };
            nameLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusSmallFontSize);
            nameLbl.AddThemeColorOverride("font_color", UITheme.RarityColor(item.Rarity));
            nameLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            vbox.AddChild(nameLbl);

            // Stats summary
            var def = ItemDatabase.Get(item.DefinitionId);
            if (def != null)
            {
                var statsLbl = new Label { Text = BuildStatSummary(def) };
                statsLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
                statsLbl.AddThemeColorOverride("font_color", UITheme.TextOnLight);
                statsLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                vbox.AddChild(statsLbl);
            }

            // Unequip button
            var unequipBtn = new Button
            {
                Text = "Unequip",
                CustomMinimumSize = new Vector2(0, 24),
                Disabled = _gearLock != null,
            };
            unequipBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
            EquipmentSlot capturedSlot = slot;
            unequipBtn.Pressed += () =>
            {
                save.Armory.Unequip(_selectedUnitId, capturedSlot);
                SaveManager.Save();
                Refresh();
            };
            vbox.AddChild(unequipBtn);
        }
        else
        {
            var emptyLbl = new Label { Text = "- Empty -" };
            emptyLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
            emptyLbl.AddThemeColorOverride("font_color", UITheme.TextDim);
            vbox.AddChild(emptyLbl);
        }

        return panel;
    }

    // ── Unequipped items list ─────────────────────────────────────────────

    private void BuildUnequippedPanel(GuildSaveData save)
    {
        var allUnequipped = save.Armory.GetUnequipped();

        if (allUnequipped.Count == 0)
        {
            _container.AddChild(MakeStubLabel("All items are equipped."));
            return;
        }

        // ── Filter bar ────────────────────────────────────────────────
        var filterRow = new HBoxContainer();
        filterRow.AddThemeConstantOverride("separation", 4);
        _container.AddChild(filterRow);

        foreach (var filterName in new[] { "All", "Weapon", "Armor", "Trinket", "Consumable" })
        {
            bool isActive = _slotFilter == filterName;
            var filterBtn = new Button
            {
                Text = filterName,
                ToggleMode = true,
                ButtonPressed = isActive,
                CustomMinimumSize = new Vector2(80, 28),
            };
            filterBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
            ApplyTabStyle(filterBtn, isActive);

            string captured = filterName;
            filterBtn.Pressed += () =>
            {
                _slotFilter = captured;
                Refresh();
            };
            filterRow.AddChild(filterBtn);
        }

        // ── Filtered list ─────────────────────────────────────────────
        var filtered = _slotFilter == "All"
            ? allUnequipped
            : allUnequipped.FindAll(i => i.Slot == _slotFilter);

        if (filtered.Count == 0)
        {
            _container.AddChild(MakeStubLabel($"No {_slotFilter} items in armory."));
            return;
        }

        var countLbl = new Label
        {
            Text = _slotFilter == "All"
                ? $"{filtered.Count} items"
                : $"{filtered.Count} {_slotFilter}s",
        };
        countLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        countLbl.AddThemeColorOverride("font_color", UITheme.TextSecondary);
        _container.AddChild(countLbl);

        foreach (var item in filtered)
            _container.AddChild(BuildUnequippedItemRow(item, save));
    }

    private Control BuildUnequippedItemRow(ItemInstance item, GuildSaveData save)
    {

        var panel = new PanelContainer();
        var style = new StyleBoxFlat
        {
            BgColor = UITheme.SurfaceLight,
            BorderColor = UITheme.RarityColor(item.Rarity),
            CornerRadiusTopLeft = UITheme.CornerRadius - 1,
            CornerRadiusTopRight = UITheme.CornerRadius - 1,
            CornerRadiusBottomLeft = UITheme.CornerRadius - 1,
            CornerRadiusBottomRight = UITheme.CornerRadius - 1,
            BorderWidthTop = UITheme.BorderWidth - 1,
            BorderWidthBottom = UITheme.BorderWidth - 1,
            BorderWidthLeft = UITheme.BorderWidth - 1,
            BorderWidthRight = UITheme.BorderWidth - 1,
            ContentMarginLeft = UITheme.PaddingNormal + 2,
            ContentMarginRight = UITheme.PaddingNormal + 2,
            ContentMarginTop = UITheme.PaddingNormal,
            ContentMarginBottom = UITheme.PaddingNormal,
        };
        panel.AddThemeStyleboxOverride("panel", style);
        panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        panel.AddChild(row);

        // Left: name + details
        var info = MakeVBox(2);
        info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(info);

        var nameRow = new HBoxContainer();
        nameRow.AddThemeConstantOverride("separation", 8);
        info.AddChild(nameRow);

        var nameLbl = new Label { Text = item.Name };
        nameLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusBodyFontSize);
        nameLbl.AddThemeColorOverride("font_color", UITheme.RarityColor(item.Rarity));
        nameRow.AddChild(nameLbl);

        var slotBadge = new Label { Text = $"[{item.Slot}]" };
        slotBadge.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        slotBadge.AddThemeColorOverride("font_color", UITheme.TextOnLight);
        nameRow.AddChild(slotBadge);

        var classBadge = new Label { Text = $"[{item.UnitClass}]" };
        classBadge.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
        classBadge.AddThemeColorOverride("font_color", UITheme.SuccessDim);
        nameRow.AddChild(classBadge);

        var def = ItemDatabase.Get(item.DefinitionId);
        if (def != null)
        {
            var statsLbl = new Label { Text = BuildStatSummary(def) };
            statsLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
            statsLbl.AddThemeColorOverride("font_color", UITheme.TextOnLight);
            info.AddChild(statsLbl);

            if (!string.IsNullOrEmpty(def.Description))
            {
                var descLbl = new Label
                {
                    Text = def.Description,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                };
                descLbl.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
                descLbl.AddThemeColorOverride("font_color", UITheme.TextDim);
                info.AddChild(descLbl);
            }
        }

        // Right: equip button
        if (_selectedUnitId != null && def != null)
        {
            // 2026-12-21: the Armory tab refuses what the selected unit's class
            // cannot field (EquipRules, the same rule the Forces screen reads).
            string selectedClass = _selectedUnitId == "wizard"
                ? EquipRules.WizardClass
                : save.Companions.Find(comp => comp.Id == _selectedUnitId)?.UnitClass ?? "None";
            bool fitsUnit = EquipRules.Fits(selectedClass, def);

            // Edge M6 (R9): belt items get a Belt button instead of a slot equip.
            if (def.IsBeltItem)
            {
                bool room = save.Armory.GetBelt(_selectedUnitId).Count < UnitLoadout.BeltSlots;
                var beltBtn = new Button
                {
                    Text = _gearLock != null ? "Away" : !fitsUnit ? "Can't use" : room ? "Belt →" : "Belt full",
                    Disabled = !room || !fitsUnit || _gearLock != null,
                    CustomMinimumSize = new Vector2(90, 32),
                };
                beltBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
                UITheme.ApplyButtonStyle(beltBtn, isPrimary: true);
                string beltInstId = item.InstanceId;
                beltBtn.Pressed += () =>
                {
                    save.Armory.EquipBelt(_selectedUnitId, beltInstId);
                    SaveManager.Save();
                    Refresh();
                };
                var beltCol = MakeVBox(4);
                beltCol.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                row.AddChild(beltCol);
                beltCol.AddChild(beltBtn);
            }
            else if (System.Enum.TryParse<EquipmentSlot>(item.Slot, true, out var itemSlot))
            {
                var loadout = save.Armory.GetLoadout(_selectedUnitId);
                string currentInstanceId = loadout.GetSlot(itemSlot);

                string btnText = _gearLock != null ? "Away"
                    : !fitsUnit ? "Can't use"
                    : currentInstanceId != null ? "Swap →" : "Equip →";

                var equipBtn = new Button
                {
                    Text = btnText,
                    Disabled = !fitsUnit || _gearLock != null,
                    CustomMinimumSize = new Vector2(90, 32),
                };
                equipBtn.AddThemeFontSizeOverride("font_size", UITheme.CampusTinyFontSize);
                UITheme.ApplyButtonStyle(equipBtn, isPrimary: true);

                string capturedInstId = item.InstanceId;
                equipBtn.Pressed += () =>
                {
                    // Swap: unequip current first, then equip new
                    if (currentInstanceId != null)
                        save.Armory.Unequip(_selectedUnitId, itemSlot);
                    save.Armory.Equip(_selectedUnitId, capturedInstId);
                    FirstLunation.Tick(FirstLunation.Equip);   // S5: the first lunation's Armory step
                    SaveManager.Save();
                    Refresh();
                };

                var btnCol = MakeVBox(4);
                btnCol.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
                row.AddChild(btnCol);
                btnCol.AddChild(equipBtn);
            }
        }

        return panel;
    }

    private string BuildStatSummary(ItemDefinition def)
    {
        var parts = new System.Collections.Generic.List<string>();

        if (def.Stats.MaxHP != 0)
            parts.Add($"{def.Stats.MaxHP:+0;-0} HP");
        if (def.Stats.MaxMana != 0)
            parts.Add($"{def.Stats.MaxMana:+0;-0} Mana");
        if (def.Stats.Armor != 0)
            parts.Add($"{def.Stats.Armor:+0;-0} Armor");
        if (def.Stats.BaseSpeed != 0)
            parts.Add($"{def.Stats.BaseSpeed:+0;-0} {(System.Math.Abs(def.Stats.BaseSpeed) == 1 ? "tile" : "tiles")} per move");
        if (def.Stats.AttackDamage != 0)
            parts.Add($"{def.Stats.AttackDamage:+0;-0} Atk");
        if (def.Stats.AttackRange != 0)
            parts.Add($"{def.Stats.AttackRange:+0;-0} Range");
        if (def.Stats.SpellDamage != 0)
            parts.Add($"{def.Stats.SpellDamage:+0;-0} SpellDmg");

        if (def.Passive != "None" && !string.IsNullOrEmpty(def.Passive))
            parts.Add(PassiveLabel(def.Passive, def.PassiveValue));

        return parts.Count > 0 ? string.Join("  ·  ", parts) : "No bonuses";
    }

    private string PassiveLabel(string passive, int value) => passive switch
    {
        "StormSpellCostReduction" => $"Storm spells cost -{value} mana",
        "FireSpellBonusDamage" => $"Fire spells +{value} dmg",
        "StartCombatWithShield" => $"Start with {value} shield",
        "RestoreManaOnTurnStart" => $"Restore {value} mana/turn",
        "FirstCardCostReduction" => $"First card costs -{value} mana",
        "AttackAppliesBleed" => "Attacks apply bleed",
        "BonusDamageAboveHalfHP" => $"+{value} atk above 50% HP",
        "DamageReductionPerHit" => $"Take -{value} dmg per hit",
        _ => passive,
    };
}
