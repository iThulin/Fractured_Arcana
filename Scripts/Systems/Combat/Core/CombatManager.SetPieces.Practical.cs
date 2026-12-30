using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.Practical.cs  (partial of CombatManager)
//
// Purpose:        Wenna's own rule, the examination. Stage two sets
//                 three papers, each passed by playing a certain way.
//                 In stage three each own-school card you cast makes
//                 her hit harder, up to a limit that every failed
//                 paper raises.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (the papers as tasks),
//                 CombatManager.Outcome.cs (an enemy's death),
//                 CombatManager.cs (a cast, and the end of your turn),
//                 CombatManager.Field.cs (her three attacks)
// See:            docs/archmage_set_pieces_v1.md section 3.7
// ============================================================

public partial class CombatManager
{
    /// <summary>The papers, in the order of Data/SetPieces/wenna.json.</summary>
    private const int CardKillPaper = 0;
    private const int GroundPaper = 1;
    private const int TwoCardsPaper = 2;

    private const int PaperUnits = 2;
    private const int PaperCards = 2;

    /// <summary>The most her damage rises with every paper passed. Each failed paper adds 1.</summary>
    private const int VivaRaises = 2;

    private bool PaperOpen(int paper) => Examiner && SetPieceStage == 2 && !_setPiece.Tasks[paper].Done;

    private int VivaLimit => VivaRaises + _setPiece.Tasks.Count(t => !t.Done);

    private void PassPaper(int paper)
    {
        _setPiece.Tasks[paper].Done = true;
        SetPieceNews(SetPieceDefinition.Tasks[paper].Broken);
        DrawSetPieceMarks();
        RefreshObjectiveBanner();
    }

    /// <summary>From NoteOutcomeDeath. A card of yours is resolving, and an enemy has just died of it.</summary>
    private void NotePaperDeath(Unit fallen)
    {
        if (PaperOpen(CardKillPaper) && fallen.TeamId == 1 && !fallen.IsMapObject && State.ResolvingCard != null)
        {
            PassPaper(CardKillPaper);
        }
    }

    /// <summary>From the cast tail.</summary>
    private void NotePaperCast(string card)
    {
        if (!PaperOpen(TwoCardsPaper) || currentPhase != CombatPhase.PlayerTurn || _setPiece.CardsCast.Contains(card))
        {
            return;
        }
        _setPiece.CardsCast.Add(card);
        if (_setPiece.CardsCast.Count >= PaperCards)
        {
            PassPaper(TwoCardsPaper);
        }
    }

    /// <summary>Your turn has ended and the enemy's has not begun.</summary>
    private void NotePaperGround()
    {
        if (!PaperOpen(GroundPaper))
        {
            return;
        }
        IReadOnlyList<Vector2I> marked = grid.PlaceStageSites(1);
        if (playerUnits.Count(u => IsValidActor(u) && !u.IsStructure && marked.Contains(u.CurrentTile.Axial)) >= PaperUnits)
        {
            PassPaper(GroundPaper);
        }
    }

    /// <summary>Paper 1 needs an enemy. With none left it can no longer be passed.</summary>
    private bool PapersAreOver() => Examiner && !_setPiece.Tasks[CardKillPaper].Done
        && _setPiece.Tasks[GroundPaper].Done && _setPiece.Tasks[TwoCardsPaper].Done && !enemyUnits.Exists(IsValidActor);

    private IEnumerable<(Vector2I At, string Label, string Note)> PaperMarks() =>
        PaperOpen(GroundPaper)
            ? grid.PlaceStageSites(1).Select(at => (at, "Paper 2", "Paper 2: end your turn with 2 of your units on marked tiles, one on each."))
            : Enumerable.Empty<(Vector2I, string, string)>();

    // ── Stage three: the viva ────────────────────────────────────────────

    /// <summary>From OnGameEvent, as the card leaves the hand.</summary>
    private void NoteVivaCast(StackItem item)
    {
        if (!Examiner || !SetPieceLastStage || !IsValidActor(_slayTarget) || item.Ability is not CardHalf half
            || item.CasterUnit == null || !IsInstanceValid(item.CasterUnit) || !item.CasterUnit.IsPlayerControlled
            || half.School != item.CasterUnit.School || _setPiece.Raised >= VivaLimit)
        {
            return;
        }
        _setPiece.Raised++;
        _slayTarget.AttackDamage++;
        SetPieceNews($"{half.Name} is from {ShownName(item.CasterUnit)}'s own school. Wenna's next planned attack deals 1 more damage ({_setPiece.Raised} of {VivaLimit}).");
        RefreshObjectiveBanner();
    }

    private string VivaRule() =>
        $"Each time you cast a card from the caster's own school, her damage rises by 1, up to {VivaLimit} more. Cards from other schools do not raise it."
        + (VivaLimit > VivaRaises ? $" Failed papers: {VivaLimit - VivaRaises}. Each one raised that limit by 1." : "");
}
