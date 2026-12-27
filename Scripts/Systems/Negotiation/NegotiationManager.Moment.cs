using Godot;
using System;

// ============================================================
// NegotiationManager.Moment.cs
//
// Purpose:        Save this negotiation where it stands, and put it
//                 back. Every play resolves inside the click that made
//                 it, so the table is whole between any two frames: a
//                 click or a key marks it as possibly changed, and a
//                 few frames later it is recorded when it differs from
//                 the last record.
//
//                 A saved table opens as it did the first time, from
//                 the same dice, and the record is then laid over it.
//                 The receipt is part of that: a finished table that
//                 was not left yet shows its result again and does not
//                 settle it twice.
// Layer:          UI
// Collaborators:  SceneMoment.cs (the file, the statics, the dice),
//                 StateGraph.cs (what a record holds)
// Notes:          A new field that only says what is drawn is
//                 [NotSaved], and is drawn again in RedrawTable.
// See:            docs/scene_moment_v1.md
// ============================================================

/// <summary>Names for what a table's record points at and does not copy.</summary>
internal sealed class TableNames : SaveNames
{
    private readonly NegotiationManager _table;

    public TableNames(NegotiationManager table)
    {
        _table = table;
    }

    public override string NameOf(object value) =>
        ReferenceEquals(value, _table) ? "table" : base.NameOf(value);

    public override object Named(string name) => name == "table" ? _table : base.Named(name);

    /// <summary>The manager connects itself to the state as the table opens.</summary>
    public override bool IsWired(Type type) => type == typeof(NegotiationState) || base.IsWired(type);
}

public partial class NegotiationManager
{
    /// <summary>Frames between an input and its record, so what a click queued for the end of its frame is done.</summary>
    private const int StillFrames = 3;

    [NotSaved] private bool _momentDue = true;
    [NotSaved] private int _momentStill;
    [NotSaved] private bool _momentFailed;

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton or InputEventKey { Echo: false } or InputEventJoypadButton)
        {
            _momentDue = true;
            _momentStill = 0;
        }
    }

    public override void _Process(double delta)
    {
        if (_momentDue && SceneMoments.Keeping && ++_momentStill >= StillFrames)
        {
            RecordMoment();
        }
    }

    /// <summary>Record the table now (after every input, and when the game is closed).</summary>
    internal void RecordMoment()
    {
        if (_momentFailed || _state == null || _data == null)
        {
            return;
        }
        _momentDue = false;
        _momentStill = 0;
        try
        {
            SceneMoments.Record(SceneMoment.Table, GetTree().CurrentScene.SceneFilePath,
                new TableNames(this), new object[] { this }, Array.Empty<StaticRoot>());
        }
        catch (StateGraphException e)
        {
            // The record before this one stands. Trying again after every click would fail the same way.
            _momentFailed = true;
            GD.PushError($"NegotiationManager: This table cannot be saved where it stands: {e.Message}.");
        }
    }

    /// <summary>Last in _Ready when a load came back to this table.</summary>
    private void RestoreMoment()
    {
        try
        {
            if (_state == null)
            {
                throw new StateGraphException($"the table '{NegotiationContext.EncounterId}' did not open");
            }
            SceneMoments.Restore(new TableNames(this), new object[] { this });
            _momentDue = false;
            RedrawTable();
        }
        catch (Exception e)
        {
            GD.PushError($"NegotiationManager: The saved table could not be put back: {e}");
            SceneMoments.StartAgain(GetTree());
        }
    }

    /// <summary>Everything drawn on the table, from its state.</summary>
    private void RedrawTable()
    {
        _shownPositions.Clear();   // the markers stand where they are now, with nothing to slide from
        _detailsToggle.SetPressedNoSignal(_showDetails);
        RenderLog();
        _portrait.Say(_spokenLine, s => _barkLabel.Text = s);
        _portrait.FinishLine();
        RefreshAll();
        if (_pendingSqueeze != null)
        {
            ShowSqueezeModal();
        }
        if (_state.IsResolved)
        {
            ShowResult(_state.GetSpellOutcome());
        }
    }
}
