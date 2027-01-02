using Godot;

// ExpeditionWindow3D.FieldSound.cs
// Three quiet voices on Master. The view owns the loops across window refreshes.
public partial class ExpeditionWindow3D
{
    private enum FieldSound { Wind, Water, Village, Wheels, Rain, Step, Arrival }
    private AudioStreamPlayer _windVoice, _placeVoice, _stepVoice;
    private readonly AudioStreamWav[] _sounds = new AudioStreamWav[7];
    private float _listenIn;

    public override void _ExitTree()
    {
        foreach (AudioStreamPlayer voice in new[] { _windVoice, _placeVoice, _stepVoice })
        {
            if (voice == null || !GodotObject.IsInstanceValid(voice)) continue;
            voice.Stop();
            voice.Stream = null;
        }
        for (int i = 0; i < _sounds.Length; i++)
        {
            _sounds[i]?.Dispose();
            _sounds[i] = null;
        }
    }

    private AudioStreamWav Sound(FieldSound sound)
    {
        int id = (int)sound;
        if (_sounds[id] != null) return _sounds[id];
        const int rate = 16000;
        bool loop = sound <= FieldSound.Rain;
        int count = loop ? rate * 6 : sound == FieldSound.Step ? 1800 : 5600;
        var data = new byte[count * 2];
        var random = new System.Random(701 + id);
        float slow = 0, fast = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float noise = random.NextSingle() * 2f - 1f;
            slow += (noise - slow) * .045f;
            fast += (noise - fast) * .29f;
            float gust = .65f + .26f * Mathf.Sin(t * 2.1f) + .09f * Mathf.Sin(t * 5.25f);
            float tap = Mathf.Exp(-35f * (t % .42f));
            float sample = sound switch
            {
                FieldSound.Wind => slow * gust,
                FieldSound.Rain => (.18f * noise + .16f * fast) * gust
                    + (noise > .992f ? fast * .44f : 0),
                FieldSound.Water => (fast - slow) * (.28f + .16f * gust + .08f * Mathf.Sin(t * 19)),
                FieldSound.Village => slow * .48f + fast * tap * (t % 3f < 1.2f ? .76f : .03f),
                FieldSound.Wheels => slow * .60f + tap * (fast + .19f * Mathf.Sin(t * 580)),
                FieldSound.Step => (slow + fast * .42f + .27f * Mathf.Sin(520*t - 1700*t*t)) * Mathf.Exp(-34*t),
                _ => slow * Mathf.Exp(-8*t) + .32f * Mathf.Sin(2450*t) * Mathf.Exp(-15*t)
                    + .21f * Mathf.Sin(3971*t) * Mathf.Exp(-23*t),
            };
            float edge = Mathf.Min(1, Mathf.Min(i, count-1-i) / (loop ? 640f : 40f));
            short pcm = (short)(Mathf.Clamp(sample, -1f, 1f) * edge * 30000);
            data[i*2] = (byte)pcm;
            data[i*2+1] = (byte)(pcm >> 8);
        }
        return _sounds[id] = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = data,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
            LoopEnd = count,
        };
    }

    private AudioStreamPlayer Voice(string name, float volume)
    {
        var player = new AudioStreamPlayer { Name = name, VolumeDb = volume, Bus = "Master" };
        AddChild(player);
        return player;
    }

    private void UpdateAmbience(float delta)
    {
        if (!FieldParty || _world == null || (_listenIn -= delta) > 0) return;
        _listenIn = .4f;
        _windVoice ??= Voice("FieldWind", -32);
        _placeVoice ??= Voice("NearbyActivity", -29);
        if (!_windVoice.Playing)
        {
            _windVoice.Stream = Sound(FieldSound.Wind);
            _windVoice.Play();
        }
        WeatherType weather = WeatherAtTile?.Invoke(_party) ?? WeatherType.Clear;
        _windVoice.VolumeDb = _lookUp > 0 ? -44 : weather is WeatherType.Storm or WeatherType.Gale ? -24 : -33;
        FieldSound? nearby = null;
        if (_lookUp == 0)
        {
            foreach (Vector2I c in _windowTiles)
            {
                if (HexCoord.OffsetDistance(c.X, c.Y, _party.X, _party.Y) > 2 ||
                    _fog.FogAt(c) != OverworldHex.FogState.Revealed) continue;
                var tile = _world.GetTile(c.X, c.Y);
                if (tile.RiverEdges != 0) nearby = FieldSound.Water;
                else if (nearby == null && tile.SettlementIndex >= 0 && SiteHidden?.Invoke(c) != true)
                    nearby = FieldSound.Village;
            }
            if (_audibleWagon) nearby = FieldSound.Wheels;
            if (weather is WeatherType.Rain or WeatherType.Storm) nearby = FieldSound.Rain;
        }
        if (nearby == null) _placeVoice.Stop();
        else if (!_placeVoice.Playing || _placeVoice.Stream != Sound(nearby.Value))
        {
            _placeVoice.Stream = Sound(nearby.Value);
            _placeVoice.Play();
        }
    }

    private bool _audibleWagon;

    private void PlayFieldStep()
    {
        _stepVoice ??= Voice("PartyFootfall", -20);
        _stepVoice.Stream = Sound(FieldSound.Step);
        _stepVoice.PitchScale = _onFord ? .79f : _onBridge ? 1.22f : 1f;
        _stepVoice.Play();
    }

    private void PlayArrival()
    {
        _stepVoice.Stream = Sound(FieldSound.Arrival);
        _stepVoice.PitchScale = 1f;
        _stepVoice.Play();
    }
}
