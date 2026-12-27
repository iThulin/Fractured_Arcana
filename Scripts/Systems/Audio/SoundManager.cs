using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// SoundManager.cs
//
// Purpose:        Autoload that plays short sound effects. A caller
//                 names what happened (a SoundCue) and this picks a
//                 take, varies its pitch a little and plays it on the
//                 Effects bus. It sits outside every scene, so the
//                 last sound of a fight is not cut off when the fight's
//                 scene closes.
//
//                 A sound is the file Assets/Audio/Battle/<cue>_<n>.wav
//                 or .ogg, n from 1. Replacing the file replaces the
//                 sound. A cue with no file is silent.
//
//                 It never touches the game's random numbers and never
//                 plays while the rules are only being previewed
//                 (CombatSim), so sound cannot change a fight.
// Layer:          System
// Collaborators:  SettingsManager.cs (bus volumes), CombatPresenter.cs,
//                 CombatManager.cs, Unit.cs, DeckUiManager.cs (callers),
//                 tools/generate_battle_sounds.py (makes the files)
// See:            docs/battle_sound_v1.md
// ============================================================

/// <summary>Everything in a battle that makes a sound. The file name is the cue's name in
/// snake case: HitArmor is hit_armor_1.wav.</summary>
public enum SoundCue
{
    CardDraw, CardPick, CardPlay, Refused,
    Step, Shove, Blink,
    Swing, Shoot,
    Hit, HitHeavy, HitArmor, HitShield, Death,
    SpellFire, SpellIce, SpellStorm, SpellEarth, SpellArcane,
    SpellSpirit, SpellNature, SpellTime, SpellLight, SpellPlain,
    Heal, Guard,
    TurnPlayer, TurnEnemy, Victory, Defeat
}

/// <summary>Autoload that plays sound effects by <see cref="SoundCue"/>.</summary>
public partial class SoundManager : Node
{
    /// <summary>The audio bus every effect plays on (default_bus_layout.tres).</summary>
    public const string EffectsBus = "Effects";

    private const string BattleDir = "res://Assets/Audio/Battle/";
    private const int MaxTakes = 8;

    /// <summary>Sounds that can overlap. One more takes over the player that started longest ago.</summary>
    private const int Voices = 16;

    /// <summary>A cue asked for again within this many milliseconds is dropped: five units hit by one
    /// blast make one full sound, not five copies stacked into a much louder one.</summary>
    private const ulong RepeatGapMs = 45;

    /// <summary>Armor and shield run out and come back in one instant as a turn begins. For this many
    /// milliseconds only the turn's own sound is heard, or every turn would open with a guard.</summary>
    private const ulong TurnUpkeepMs = 400;

    private static SoundManager _instance;

    private readonly Dictionary<SoundCue, List<AudioStream>> _takes = new();
    private readonly Dictionary<SoundCue, ulong> _lastPlayedMs = new();
    private readonly Dictionary<SoundCue, int> _lastTake = new();
    private readonly List<AudioStreamPlayer> _players = new();
    private readonly Random _random = new();
    private int _nextPlayer;
    private ulong _turnBeganMs;

    public override void _Ready()
    {
        // Automated fights run without a display and have nobody to hear them.
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }
        ProcessMode = ProcessModeEnum.Always;   // the settings menu plays a sample while the game is paused
        foreach (SoundCue cue in Enum.GetValues<SoundCue>())
        {
            _takes[cue] = LoadTakes(cue);
        }
        for (int i = 0; i < Voices; i++)
        {
            var player = new AudioStreamPlayer { Bus = EffectsBus };
            AddChild(player);
            _players.Add(player);
        }
        _instance = this;
    }

    public override void _ExitTree()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    /// <summary>Plays <paramref name="cue"/>. Safe from anywhere: silent without a display, while a card
    /// is only being previewed, and for a cue that has no file.</summary>
    public static void Play(SoundCue cue)
    {
        if (_instance != null && !CombatSim.Active)
        {
            _instance.PlayTake(cue);
        }
    }

    private void PlayTake(SoundCue cue)
    {
        List<AudioStream> takes = _takes[cue];
        ulong now = Time.GetTicksMsec();
        if (takes.Count == 0 || _lastPlayedMs.TryGetValue(cue, out ulong last) && now - last < RepeatGapMs)
        {
            return;
        }
        if (cue is SoundCue.TurnPlayer or SoundCue.TurnEnemy)
        {
            _turnBeganMs = now;
        }
        else if (cue is SoundCue.Heal or SoundCue.Guard && _turnBeganMs > 0 && now - _turnBeganMs < TurnUpkeepMs)
        {
            return;
        }
        _lastPlayedMs[cue] = now;

        // Never the same take twice running.
        int take = _random.Next(takes.Count);
        if (takes.Count > 1 && _lastTake.TryGetValue(cue, out int previous) && take == previous)
        {
            take = (take + 1) % takes.Count;
        }
        _lastTake[cue] = take;

        AudioStreamPlayer player = _players[_nextPlayer];
        _nextPlayer = (_nextPlayer + 1) % _players.Count;
        player.Stream = takes[take];
        player.PitchScale = KeepsItsPitch(cue) ? 1f : 0.95f + _random.NextSingle() * 0.1f;
        player.Play();
    }

    /// <summary>Tunes sound wrong when their pitch wanders.</summary>
    private static bool KeepsItsPitch(SoundCue cue) =>
        cue is SoundCue.Heal or SoundCue.TurnPlayer or SoundCue.TurnEnemy or SoundCue.Victory or SoundCue.Defeat;

    private static List<AudioStream> LoadTakes(SoundCue cue)
    {
        var takes = new List<AudioStream>();
        for (int i = 1; i <= MaxTakes; i++)
        {
            string path = $"{BattleDir}{cue.ToString().ToSnakeCase()}_{i}";
            foreach (string ending in new[] { ".wav", ".ogg" })
            {
                if (ResourceLoader.Exists(path + ending) && ResourceLoader.Load<AudioStream>(path + ending) is { } stream)
                {
                    takes.Add(stream);
                    break;
                }
            }
        }
        if (takes.Count == 0)
        {
            GD.PrintErr($"[Sound] No file for {cue} in {BattleDir}, so it is silent.");
        }
        return takes;
    }
}
