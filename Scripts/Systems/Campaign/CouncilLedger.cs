using Godot;
using System.Collections.Generic;

// ============================================================
// CouncilLedger.cs
//
// Purpose:        All C3 favor-ledger logic in one place: minting
//                 (Petition resolution), consumption (expedition
//                 call-ins), the office -> favor-type mapping,
//                 petition target validity, and obligation decay
//                 (§13 step 2). Centralized here so CouncilTick
//                 and CouncilPanel each need only one-line hooks.
//
//                 V1 scope notes:
//                   - Callable types are Military / Economic /
//                     Intelligence / Passage. Arcane favors have
//                     no field effect yet (identify / uncurse /
//                     reroll hooks don't exist), so Court Wizard
//                     and Favorite are NOT petitionable in v1.
//                   - A Chancellor mints a PASSAGE favor for an
//                     ordinary petition, and a POLITICAL one when
//                     asked for a charter (PetitionCharter).
//                   - Obligation decay is live logic but dormant:
//                     nothing mints guild-owed favors until the
//                     negotiation hidden-term wiring / C4 demand
//                     events. DebugMintTestFavors exists so the
//                     decay path can be verified now.
// Layer:          System
// Collaborators:  CouncilState.cs (Favor / CourtState / Courtier),
//                 CouncilTick.cs (Petition resolution + decay call),
//                 CouncilPanel.cs (petition target filter),
//                 LedgerPanel.cs + ExpeditionManager.cs (call-ins),
//                 CalendarState (CurrentLunation for mint/decay age)
// See:            court_council_system_v1_1.docx §4, §4a, §13 step 2
// ============================================================

/// <summary>Static favor-ledger operations for the Court &amp; Council layer
/// (phase C3). Stateless; all state lives in CycleState.Council.Ledger.</summary>
public static class CouncilLedger
{
    // ── Tuning (§13; playtest starting points) ───────────────────────────

    /// <summary>Lunations a guild-owed favor may sit unpaid before festering.</summary>
    public const int ObligationGraceLunations = 3;

    /// <summary>Once festering, -1 Regard with the creditor every this many
    /// lunations. First hit lands at age Grace + Period (5), then 7, 9...</summary>
    public const int ObligationDecayPeriod = 2;

    /// <summary>Favor types with a working expedition call-in effect in C3.</summary>
    public static readonly HashSet<string> CallableTypes = new()
    {
        "Military", "Economic", "Intelligence", "Passage", "Political",
    };

    // ── Office -> favor type ─────────────────────────────────────────────

    /// <summary>The favor type a courtier's office can mint (§4a table).
    /// Normalizes spacing/case so "Court Wizard" vs "CourtWizard" vs
    /// "court_wizard" all resolve. Returns "" for offices with no favor
    /// column (Favorite) or unknown strings.</summary>
    public static string OfficeToFavorType(string office)
    {
        string key = (office ?? "").Replace(" ", "").Replace("_", "").ToLowerInvariant();
        switch (key)
        {
            case "marshal":
                return "Military";
            case "steward":
                return "Economic";
            case "spymaster":
                return "Intelligence";
            case "chancellor":
                return "Passage"; // or Political, when asked for a charter (PetitionTargets)
            case "courtwizard":
                return "Arcane";  // mintable type exists; NOT petitionable in v1
            default:
                return "";
        }
    }

    /// <summary>True if petitioning this office yields a favor that can
    /// actually be called in (v1: excludes Court Wizard and Favorite).</summary>
    public static bool IsPetitionableOffice(string office)
        => CallableTypes.Contains(OfficeToFavorType(office));

    /// <summary>Receptive = willing to deal (Regard >= 0). Must match the
    /// receptivity definition used by CouncilTick's Attend Court resolution;
    /// if that helper differs, align this one line.</summary>
    public static bool IsReceptive(CourtierState c) => c != null && c.Regard >= 0;

    /// <summary>Valid petition targets at a court: receptive courtiers whose
    /// office mints a callable favor type, or Chancellors alone for a charter. Used by the
    /// dispatch UI filter and re-validated at resolution time.</summary>
    public static List<CourtierState> PetitionTargets(CourtState court, bool charter = false)
    {
        var result = new List<CourtierState>();
        if (court == null)
        {
            return result;
        }
        foreach (var c in court.Courtiers)
        {
            if (IsReceptive(c) && IsPetitionableOffice(c.Office)
                && (!charter || OfficeToFavorType(c.Office) == "Passage"))
            {
                result.Add(c);
            }
        }
        return result;
    }

    // ── Mint / consume ───────────────────────────────────────────────────

    /// <summary>Mint one minor favor owed to the guild from a petitioned
    /// courtier. Adds it to the ledger and marks the save dirty.</summary>
    public static Favor MintPetitionFavor(CycleState cycle, CourtState court,
        CourtierState creditor, string sourceDescription, bool charter = false)
    {
        var favor = new Favor
        {
            Id = System.Guid.NewGuid().ToString("N"),
            OwedToGuild = true,
            KingdomId = court.KingdomId,
            CourtierId = creditor.Id,
            Type = charter ? "Political" : OfficeToFavorType(creditor.Office),
            // Q4.3: a court's Patron owes MAJOR debts. This is the first Major
            // minting path (Majors previously never existed in play; the
            // redemption surfaces are ExecuteCallIn's gift + the Arcane
            // retainer). Everyone else still mints minor.
            IsMajor = court.IsPatron(creditor.Id),
            SourceDescription = sourceDescription,
            LunationMinted = cycle.Calendar.CurrentLunation,
        };
        cycle.Council.Ledger.Add(favor);
        SaveManager.MarkDirty();
        return favor;
    }

    /// <summary>Remove a called-in (or repaid) favor from the ledger.</summary>
    public static void Consume(CouncilState council, Favor favor)
    {
        if (council == null || favor == null)
        {
            return;
        }
        council.Ledger.Remove(favor);
        SaveManager.MarkDirty();
    }

    // ── Obligation decay (§13 step 2) ────────────────────────────────────

    /// <summary>Fester overdue favors the GUILD owes: after the grace window,
    /// -1 Regard with the creditor courtier every ObligationDecayPeriod
    /// lunations. Called from CouncilTick.Tick before mission resolution.
    /// Appends attributed lines for the Herald's Report.</summary>
    public static void TickObligationDecay(CycleState cycle, List<HeraldReport> reports)
    {
        var council = cycle?.Council;
        if (council == null || council.Ledger.Count == 0)
        {
            return;
        }

        int now = cycle.Calendar.CurrentLunation;
        int firstHit = ObligationGraceLunations + ObligationDecayPeriod; // age 5

        foreach (var favor in council.Ledger)
        {
            if (favor.OwedToGuild)
            {
                continue; // only debts the guild carries fester
            }
            if (IsPromise(favor))
            {
                continue; // a promise does not fester: it is kept or broken (TickPromises)
            }

            int age = now - favor.LunationMinted;
            if (age < firstHit || (age - firstHit) % ObligationDecayPeriod != 0)
            {
                continue;
            }

            if (!council.Courts.TryGetValue(favor.KingdomId, out var court))
            {
                continue;
            }
            var creditor = court.GetCourtier(favor.CourtierId);
            if (creditor == null)
            {
                continue;
            }

            creditor.Regard = Mathf.Clamp(creditor.Regard - 1, -3, 3);
            reports.Add(new HeraldReport
            {
                Lunation = now,
                KingdomId = favor.KingdomId,
                Text = $"An unpaid debt festers at {CouncilTick.CourtDisplayName(cycle, favor.KingdomId)}: " +
                       $"{creditor.DisplayName} the {creditor.Office} grows colder " +
                       $"(Regard {creditor.Regard}). [{favor.SourceDescription}]",
            });
        }
    }

    // ── Promises (docs/negotiation_promises_v1.md) ───────────────────────
    // A promise is a ledger entry the guild owes that LASTS: signed at a
    // negotiation table, held for a number of moons, then kept or broken.
    // It rides the Favor class (PromiseKind set), so the ledger, the save
    // and the Ledger screen need no second system.

    /// <summary>Favor.Type of every promise. Not a callable type.</summary>
    public const string PromiseType = "Promise";

    /// <summary>The guild signs no deal with a named faction until the promise ends.</summary>
    public const string PromiseExclusivity = "exclusivity";

    /// <summary>Supplies leave the guild's stores on the moon the promise falls due.</summary>
    public const string PromiseDelivery = "delivery";

    /// <summary>Regard lost with the courtier a broken promise was made to.</summary>
    public const int PromiseBrokenRegard = 2;

    /// <summary>Regard gained with that courtier when a promise is kept to its end.</summary>
    public const int PromiseKeptRegard = 1;

    /// <summary>Moons a promise runs when its clause does not say.</summary>
    public const int PromiseDefaultMoons = 3;

    public static bool IsPromise(Favor f) => f != null && !string.IsNullOrEmpty(f.PromiseKind);

    public static bool IsKnownPromiseKind(string kind)
        => kind == PromiseExclusivity || kind == PromiseDelivery;

    public static string MoonsWord(int n) => n == 1 ? "1 moon" : $"{n} moons";

    public static int MoonsLeft(CycleState cycle, Favor promise)
        => Mathf.Max(0, promise.PromiseEndsLunation - (cycle?.Calendar?.CurrentLunation ?? 0));

    /// <summary>What a promise binds the guild to, in plain words, with no duration.</summary>
    public static string PromiseWords(string kind, string targetName, int amount)
    {
        switch (kind)
        {
            case PromiseExclusivity:
                return $"no deals with {targetName}";
            case PromiseDelivery:
                return $"{amount} supplies sent from your stores";
            default:
                return "a promise";
        }
    }

    public static string PromiseWords(Favor promise)
        => PromiseWords(promise.PromiseKind,
            string.IsNullOrEmpty(promise.PromiseTargetName) ? promise.PromiseTarget : promise.PromiseTargetName,
            promise.PromiseAmount);

    /// <summary>How long a promise has left, for the Ledger screen.</summary>
    public static string PromiseStatus(CycleState cycle, Favor promise)
    {
        int left = MoonsLeft(cycle, promise);
        if (promise.PromiseKind == PromiseDelivery)
        {
            return left <= 0 ? "due at the next new moon" : $"due in {MoonsWord(left)}";
        }
        return left <= 0 ? "ends at the next new moon" : $"{MoonsWord(left)} left";
    }

    /// <summary>Who the promise was made to: the courtier, or the court when
    /// no courtier stood behind the table.</summary>
    public static string PromisedTo(CycleState cycle, Favor promise)
    {
        var creditor = PromiseCreditor(cycle, promise);
        if (creditor != null)
        {
            return $"{creditor.DisplayName} the {CouncilTick.OfficeDisplay(creditor.Office)}";
        }
        return $"the court of {CouncilTick.CourtDisplayName(cycle, promise.KingdomId)}";
    }

    private static CourtierState PromiseCreditor(CycleState cycle, Favor promise)
    {
        var council = cycle?.Council;
        if (council == null || promise == null ||
            !council.Courts.TryGetValue(promise.KingdomId, out var court))
        {
            return null;
        }
        return court.GetCourtier(promise.CourtierId);
    }

    /// <summary>Record a promise the guild just signed. An exclusivity already
    /// promised to the same court against the same faction is extended, not
    /// doubled. Returns null when the promise cannot bind (no council, no
    /// kingdom, unknown kind).</summary>
    public static Favor MintPromise(CycleState cycle, string kingdomId, string courtierId,
        string kind, string target, string targetName, int amount, int moons, string madeTo)
    {
        if (cycle?.Council == null || string.IsNullOrEmpty(kingdomId) || !IsKnownPromiseKind(kind))
        {
            return null;
        }

        int now = cycle.Calendar.CurrentLunation;
        int ends = now + Mathf.Max(1, moons);
        string name = string.IsNullOrEmpty(targetName) ? target : targetName;

        if (kind == PromiseExclusivity)
        {
            foreach (var f in cycle.Council.Ledger)
            {
                if (f.PromiseKind == kind && f.KingdomId == kingdomId && f.PromiseTarget == target)
                {
                    f.PromiseEndsLunation = Mathf.Max(f.PromiseEndsLunation, ends);
                    SaveManager.MarkDirty();
                    return f;
                }
            }
        }

        var promise = new Favor
        {
            Id = System.Guid.NewGuid().ToString("N"),
            OwedToGuild = false,
            KingdomId = kingdomId,
            CourtierId = courtierId ?? "",
            Type = PromiseType,
            IsMajor = false,
            SourceDescription = $"Promised to {madeTo}: {PromiseWords(kind, name, amount)}.",
            LunationMinted = now,
            PromiseKind = kind,
            PromiseTarget = target ?? "",
            PromiseTargetName = name ?? "",
            PromiseAmount = amount,
            PromiseEndsLunation = ends,
        };
        cycle.Council.Ledger.Add(promise);
        SaveManager.MarkDirty();
        return promise;
    }

    /// <summary>Every live exclusivity promise that a signed deal with this
    /// faction would break.</summary>
    public static List<Favor> ExclusivityAgainst(CycleState cycle, string factionId)
    {
        var list = new List<Favor>();
        var ledger = cycle?.Council?.Ledger;
        if (ledger == null || string.IsNullOrEmpty(factionId))
        {
            return list;
        }
        foreach (var f in ledger)
        {
            if (f.PromiseKind == PromiseExclusivity && f.PromiseTarget == factionId)
            {
                list.Add(f);
            }
        }
        return list;
    }

    /// <summary>The line shown when a table opens that a live promise forbids.</summary>
    public static string BreachWarning(CycleState cycle, Favor promise)
        => $"Signing a deal here breaks your promise to {PromisedTo(cycle, promise)} " +
           $"({PromiseWords(promise)}, {PromiseStatus(cycle, promise)}). Breaking it costs " +
           $"{PromiseBrokenRegard} Regard with them, and their court will hear of it.";

    /// <summary>Break a promise: it leaves the ledger, the courtier it was made
    /// to loses Regard at once, and word of it travels to the court as a deed.
    /// Pass the moon's report list from inside the tick, or null from anywhere
    /// else. Returns the line that says what happened.</summary>
    public static string BreakPromise(CycleState cycle, Favor promise, List<HeraldReport> reports)
    {
        var council = cycle?.Council;
        if (council == null || !IsPromise(promise) || !council.Ledger.Contains(promise))
        {
            return null;
        }

        string who = PromisedTo(cycle, promise);
        var creditor = PromiseCreditor(cycle, promise);
        council.Ledger.Remove(promise);

        string text = $"The guild broke its promise to {who} ({PromiseWords(promise)}).";
        if (creditor != null)
        {
            creditor.Regard = Mathf.Clamp(creditor.Regard - PromiseBrokenRegard, -3, 3);
            text += $" Regard with them falls by {PromiseBrokenRegard} (now {SignedRegard(creditor.Regard)}).";
        }
        if (CouncilEcho.EmitDeed(cycle, promise.KingdomId, CouncilEcho.PromiseBroken,
                positive: false, isMajor: false) != null)
        {
            text += " Word of it is on its way to their court.";
        }

        PromiseReport(cycle, promise, text, reports);
        SaveManager.MarkDirty();
        return text;
    }

    /// <summary>A promise held to its end: it leaves the ledger and the
    /// courtier it was made to thinks better of the guild.</summary>
    private static void KeepPromise(CycleState cycle, Favor promise, List<HeraldReport> reports)
    {
        string who = PromisedTo(cycle, promise);
        var creditor = PromiseCreditor(cycle, promise);
        cycle.Council.Ledger.Remove(promise);

        string text = $"The guild kept its promise to {who} ({PromiseWords(promise)}).";
        if (creditor != null)
        {
            creditor.Regard = Mathf.Clamp(creditor.Regard + PromiseKeptRegard, -3, 3);
            text += $" Regard with them rises by {PromiseKeptRegard} (now {SignedRegard(creditor.Regard)}).";
        }
        PromiseReport(cycle, promise, text, reports);
        SaveManager.MarkDirty();
    }

    /// <summary>Settle every promise whose moon has come. An exclusivity that
    /// reaches its end unbroken is kept. A delivery takes its supplies from
    /// the stores and is kept, or is broken when the stores are short.
    /// Called from CouncilTick with obligation decay (§13 step 2).</summary>
    public static void TickPromises(CycleState cycle, List<HeraldReport> reports)
    {
        var council = cycle?.Council;
        if (council == null || council.Ledger.Count == 0)
        {
            return;
        }

        int now = cycle.Calendar.CurrentLunation;
        foreach (var promise in new List<Favor>(council.Ledger))
        {
            if (!IsPromise(promise) || now < promise.PromiseEndsLunation)
            {
                continue;
            }

            if (promise.PromiseKind == PromiseDelivery)
            {
                var save = SaveManager.ActiveSave;
                if (save == null || save.Supplies < promise.PromiseAmount)
                {
                    BreakPromise(cycle, promise, reports);
                    continue;
                }
                save.Supplies -= promise.PromiseAmount;
            }
            KeepPromise(cycle, promise, reports);
        }
    }

    private static string SignedRegard(int regard) => regard > 0 ? $"+{regard}" : regard.ToString();

    private static void PromiseReport(CycleState cycle, Favor promise, string text,
        List<HeraldReport> reports)
    {
        var line = new HeraldReport
        {
            Lunation = cycle.Calendar.CurrentLunation,
            KingdomId = promise.KingdomId,
            Text = text,
        };
        if (reports != null)
        {
            reports.Add(line);
            return;
        }
        // Outside the moon's tick (a table broke it): straight onto the report.
        cycle.Council.Reports.Add(line);
        GD.Print($"[Herald] L{line.Lunation} {line.Text}");
    }

    // ── Debug ────────────────────────────────────────────────────────────

    /// <summary>DEBUG: mint one of each callable minor favor owed to the
    /// guild at the given kingdom, plus one guild-owed favor pre-aged past
    /// the grace window so obligation decay fires on the next tick. Caller
    /// must gate on PlayerSession.DebugMode. Wire from any convenient debug
    /// hook (e.g. a key handler on the strategic view).</summary>
    public static void DebugMintTestFavors(CycleState cycle, string kingdomId)
    {
        if (cycle?.Council == null ||
            !cycle.Council.Courts.TryGetValue(kingdomId, out var court) ||
            court.Courtiers.Count == 0)
        {
            GD.Print($"[CouncilLedger] DEBUG: no court for '{kingdomId}'.");
            return;
        }

        int now = cycle.Calendar.CurrentLunation;
        foreach (string type in CallableTypes)
        {
            cycle.Council.Ledger.Add(new Favor
            {
                Id = System.Guid.NewGuid().ToString("N"),
                OwedToGuild = true,
                KingdomId = kingdomId,
                CourtierId = court.Courtiers[0].Id,
                Type = type,
                IsMajor = false,
                SourceDescription = "[DEBUG] Test favor",
                LunationMinted = now,
            });
        }

        // One the guild owes, aged so decay fires on the very next tick.
        cycle.Council.Ledger.Add(new Favor
        {
            Id = System.Guid.NewGuid().ToString("N"),
            OwedToGuild = false,
            KingdomId = kingdomId,
            CourtierId = court.Courtiers[0].Id,
            Type = "Economic",
            IsMajor = false,
            SourceDescription = "[DEBUG] Overdue test debt",
            LunationMinted = now - (ObligationGraceLunations + ObligationDecayPeriod),
        });

        SaveManager.MarkDirty();
        GD.Print($"[CouncilLedger] DEBUG: minted {CallableTypes.Count} callable " +
                 $"favors + 1 overdue debt at '{kingdomId}'.");
    }
}
