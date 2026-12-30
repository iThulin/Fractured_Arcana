using Godot;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.Layers.cs  (partial of CombatManager)
//
// Purpose:        Cael's own rule, the layers. Three wards each punish
//                 one kind of action from the start of the fight. A
//                 ward broken in stage two ends its rule. In stage
//                 three Cael carries the rules that are left, and
//                 always punishes an attack from an adjacent tile.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (the wards as tasks),
//                 CombatManager.cs (a move, a cast, an attack, and
//                   the enemy's turn each call one method here),
//                 CombatManager.EnemyIntents.cs (the second action)
// See:            docs/archmage_set_pieces_v1.md section 3.4
// ============================================================

public partial class CombatManager
{
    /// <summary>The wards, in the order of Data/SetPieces/namer.json.</summary>
    private const int LayerMotion = 0;
    private const int LayerSpeech = 1;
    private const int LayerTouch = 2;

    private const int MotionDamage = 1;
    private const int TouchDamage = 2;
    private const int SpeechLimit = 3;

    /// <summary>One action pays the Ward of Touch once, however many enemies it hits.</summary>
    [NotSaved] private Unit _touchPaid;
    [NotSaved] private ulong _touchPaidFrame;

    private bool LayerHolds(int layer) => Layers && layer < _setPiece.Tasks.Count
        && (!_setPiece.Tasks[layer].Done || layer == LayerTouch && SetPieceLastStage)
        && currentPhase != CombatPhase.Victory && currentPhase != CombatPhase.Defeat;

    private string LayerName(int layer) => _setPiece.Tasks[layer].Done || SetPieceLastStage ? "Cael" : _setPiece.Tasks[layer].Name;

    /// <summary>From TryMoveSelectedUnit, after a unit of yours has moved.</summary>
    private void NoteLayerMove(Unit mover)
    {
        if (!LayerHolds(LayerMotion) || !IsValidActor(mover) || !playerUnits.Contains(mover))
        {
            return;
        }
        SetPieceNews($"{ShownName(mover)} moved: {LayerName(LayerMotion)} deals it {MotionDamage} damage.");
        mover.ApplyDamage(MotionDamage);
    }

    /// <summary>From the cast tail, once the turn's count includes this card.</summary>
    private void NoteLayerCast()
    {
        if (!LayerHolds(LayerSpeech) || currentPhase != CombatPhase.PlayerTurn)
        {
            return;
        }
        if (State.SpellsCastThisTurn == SpeechLimit)
        {
            SetPieceNews($"That is {SpeechLimit} cards this turn: {LayerName(LayerSpeech)} lets the strongest enemy act twice in the enemy's turn.");
        }
        RefreshObjectiveBanner();
    }

    /// <summary>Just before the enemy's turn. The strongest is the one that deals the most damage, then the one with
    /// the most health left.</summary>
    private void WakeStrongestEnemy()
    {
        if (!LayerHolds(LayerSpeech) || State.SpellsCastThisTurn < SpeechLimit)
        {
            return;
        }
        Unit strongest = enemyUnits.Where(u => IsValidActor(u) && u.AttackDamage > 0)
            .OrderByDescending(u => u.AttackDamage).ThenByDescending(u => u.Stats.Health).FirstOrDefault();
        if (strongest == null)
        {
            return;
        }
        strongest.ExtraActivationPending = true;
        SetPieceNews($"You cast {State.SpellsCastThisTurn} cards, so {ShownName(strongest)} acts twice this turn.");
    }

    /// <summary>From HandleUnitAttacked: a unit of yours has hit an enemy.</summary>
    private void NoteLayerAttack(Unit target, Unit source)
    {
        if (!LayerHolds(LayerTouch) || !IsValidActor(source) || !playerUnits.Contains(source) || source.IsStructure
            || !enemyUnits.Contains(target) || target.CurrentTile == null
            || grid.Distance(source.CurrentTile, target.CurrentTile) > 1)
        {
            return;
        }
        ulong frame = Engine.GetProcessFrames();
        if (_touchPaid == source && _touchPaidFrame == frame)
        {
            return;
        }
        _touchPaid = source;
        _touchPaidFrame = frame;
        SetPieceNews($"{ShownName(source)} attacked from an adjacent tile: {LayerName(LayerTouch)} deals it {TouchDamage} damage.");
        source.ApplyDamage(TouchDamage);
    }
}
