using System.Collections.Generic;
using Godot;

namespace CodeArenaGodot.Autoload;

public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; } = null!;

    private const string MusicBusName = "Music";
    private const float NormalMusicDb = -4.0f;
    private const float MuffledMusicDb = -14.0f;

    public AudioStreamPlayer MusicPlayer { get; private set; } = null!;
    public AudioStreamPlayer SfxPlayer { get; private set; } = null!;

    [Export] public AudioStream? MenuMusicStream { get; set; }
    [Export] public AudioStream? BattleMusicStream { get; set; }
    [Export] public AudioStream? SwordSwingSfx { get; set; }
    [Export] public AudioStream? HitBossSfx { get; set; }
    [Export] public AudioStream? ShieldBreakSfx { get; set; }
    [Export] public AudioStream? AoeWarningSfx { get; set; }
    [Export] public AudioStream? DeathSfx { get; set; }
    [Export] public AudioStream? UiClickSfx { get; set; }

    private readonly Dictionary<string, AudioStream?> _sfxMap = new();
    private readonly RandomNumberGenerator _rng = new();
    private Tween? _musicTween;
    private int _musicBusIndex = -1;
    private AudioEffectLowPassFilter? _lowPassFilter;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
        _rng.Randomize();

        SetupMusicBus();

        MusicPlayer = new AudioStreamPlayer
        {
            Name = "MusicPlayer",
            Bus = _musicBusIndex >= 0 ? MusicBusName : "Master",
            VolumeDb = NormalMusicDb
        };
        AddChild(MusicPlayer);

        SfxPlayer = new AudioStreamPlayer
        {
            Name = "SfxPlayer",
            MaxPolyphony = 8,
            Bus = "Master"
        };
        AddChild(SfxPlayer);

        TryLoadOptionalStreams();
    }

    private void SetupMusicBus()
    {
        _musicBusIndex = AudioServer.GetBusIndex(MusicBusName);
        if (_musicBusIndex == -1)
        {
            AudioServer.AddBus();
            _musicBusIndex = AudioServer.BusCount - 1;
            AudioServer.SetBusName(_musicBusIndex, MusicBusName);
            AudioServer.SetBusSend(_musicBusIndex, "Master");
        }

        _lowPassFilter = new AudioEffectLowPassFilter
        {
            CutoffHz = 20500.0f
        };
        AudioServer.AddBusEffect(_musicBusIndex, _lowPassFilter);
        AudioServer.SetBusEffectEnabled(_musicBusIndex, 0, false);
    }

    private void TryLoadOptionalStreams()
    {
        MenuMusicStream ??= TryLoadStream("res://audio/menu_music.ogg");
        BattleMusicStream ??= TryLoadStream("res://audio/battle_music.ogg");
        SwordSwingSfx ??= TryLoadStream("res://audio/sword_swing.wav");
        HitBossSfx ??= TryLoadStream("res://audio/hit_boss.wav");
        ShieldBreakSfx ??= TryLoadStream("res://audio/shield_break.wav");
        AoeWarningSfx ??= TryLoadStream("res://audio/aoe_warning.wav");
        DeathSfx ??= TryLoadStream("res://audio/death.wav");
        UiClickSfx ??= TryLoadStream("res://audio/ui_click.wav");

        _sfxMap["swing"] = SwordSwingSfx;
        _sfxMap["hit"] = HitBossSfx;
        _sfxMap["shield_break"] = ShieldBreakSfx;
        _sfxMap["aoe"] = AoeWarningSfx;
        _sfxMap["death"] = DeathSfx;
        _sfxMap["click"] = UiClickSfx;
    }

    private static AudioStream? TryLoadStream(string path)
    {
        return ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;
    }

    public void PlayMenuMusic() => FadeToMusic(MenuMusicStream);
    public void PlayBattleMusic() => FadeToMusic(BattleMusicStream);

    private void FadeToMusic(AudioStream? nextStream)
    {
        _musicTween?.Kill();
        MusicPlayer.PitchScale = 1.0f;
        SetQuestionMuffle(false);

        if (nextStream == null)
        {
            if (MusicPlayer.Playing)
            {
                _musicTween = CreateTween();
                _musicTween.TweenProperty(MusicPlayer, "volume_db", -60.0f, 0.5f);
                _musicTween.TweenCallback(Callable.From(() => MusicPlayer.Stop()));
            }
            return;
        }

        if (MusicPlayer.Stream == nextStream && MusicPlayer.Playing)
        {
            _musicTween = CreateTween();
            _musicTween.TweenProperty(MusicPlayer, "volume_db", NormalMusicDb, 0.4f);
            return;
        }

        _musicTween = CreateTween();
        if (MusicPlayer.Playing)
        {
            _musicTween.TweenProperty(MusicPlayer, "volume_db", -60.0f, 0.45f);
        }

        _musicTween.TweenCallback(Callable.From(() =>
        {
            MusicPlayer.Stream = nextStream;
            MusicPlayer.VolumeDb = -60.0f;
            MusicPlayer.Play();
        }));
        _musicTween.TweenProperty(MusicPlayer, "volume_db", NormalMusicDb, 0.6f);
    }

    public void PlaySfx(string key)
    {
        if (!_sfxMap.TryGetValue(key, out AudioStream? stream) || stream == null)
            return;

        SfxPlayer.Stream = stream;
        SfxPlayer.PitchScale = _rng.RandfRange(0.92f, 1.08f);
        SfxPlayer.Play();
    }

    public void SetQuestionMuffle(bool active)
    {
        if (_musicBusIndex >= 0 && AudioServer.GetBusEffectCount(_musicBusIndex) > 0)
        {
            AudioServer.SetBusEffectEnabled(_musicBusIndex, 0, active);
            if (_lowPassFilter != null)
            {
                _lowPassFilter.CutoffHz = active ? 850.0f : 20500.0f;
            }
        }

        if (MusicPlayer.Playing)
        {
            var tween = CreateTween();
            if (Engine.TimeScale > 0.01)
                tween.SetSpeedScale((float)(1.0 / Engine.TimeScale));
            tween.TweenProperty(MusicPlayer, "volume_db", active ? MuffledMusicDb : NormalMusicDb, 0.25f);
        }
    }

    public void FadeOutOnDeath()
    {
        PlaySfx("death");
        _musicTween?.Kill();

        if (!MusicPlayer.Playing) return;

        _musicTween = CreateTween().SetParallel(true);
        _musicTween.TweenProperty(MusicPlayer, "pitch_scale", 0.45f, 2.0f)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _musicTween.TweenProperty(MusicPlayer, "volume_db", -60.0f, 2.0f)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.In);
        _musicTween.Chain().TweenCallback(Callable.From(() =>
        {
            MusicPlayer.Stop();
            MusicPlayer.PitchScale = 1.0f;
            MusicPlayer.VolumeDb = NormalMusicDb;
        }));
    }
}
