using CodeArenaGodot.Autoload;
using CodeArenaGodot.Data;
using Godot;

namespace CodeArenaGodot.Boss;

public partial class BossController : StaticBody3D
{
    [Export] public PackedScene? AoEZoneScene { get; set; }

    public int MaxHp { get; } = GameManager.BossMaxHp;
    public int CurrentHp { get; private set; } = GameManager.BossMaxHp;

    private MeshInstance3D _bossMesh = null!;
    private Godot.Timer _aoeTimer = null!;
    private Node3D? _aoeContainer;
    private Node3D? _playerTarget;
    private bool _isActive = true;
    private float _bobTime;
    private Vector3 _baseMeshPos;
    private Color _bossColor = Colors.Blue;

    [Signal]
    public delegate void AoEPlayerHitEventHandler();

    [Signal]
    public delegate void BossDefeatedEventHandler();

    public override void _Ready()
    {
        AddToGroup("boss");
        _bossMesh = GetNode<MeshInstance3D>("BossMesh");
        _aoeTimer = GetNode<Godot.Timer>("AoETimer");
        _baseMeshPos = _bossMesh.Position;

        _aoeTimer.WaitTime = 4.0;
        _aoeTimer.Timeout += OnAoETimerTimeout;
    }

    public void Initialize(BossDefinition def, Node3D aoeContainer, Node3D playerTarget)
    {
        CurrentHp = MaxHp;
        _aoeContainer = aoeContainer;
        _playerTarget = playerTarget;
        _bossColor = def.Color;

        Mesh mesh = def.Shape switch
        {
            BossShape.Cube => new BoxMesh { Size = new Vector3(2.4f, 2.4f, 2.4f) },
            BossShape.Pyramid => new PrismMesh { LeftToRight = 0.5f, Size = new Vector3(2.6f, 2.8f, 2.6f) },
            BossShape.Cylinder => new CylinderMesh { TopRadius = 1.25f, BottomRadius = 1.25f, Height = 2.8f, RadialSegments = 16 },
            BossShape.Octahedron => new SphereMesh { Radius = 1.45f, Height = 2.9f, RadialSegments = 4, Rings = 2 },
            _ => new BoxMesh { Size = new Vector3(2.4f, 2.4f, 2.4f) }
        };

        var mat = new StandardMaterial3D
        {
            AlbedoColor = _bossColor,
            Roughness = 0.55f,
            Metallic = 0.15f
        };

        _bossMesh.Mesh = mesh;
        _bossMesh.SetSurfaceOverrideMaterial(0, mat);
        _aoeTimer.Start();
    }

    public override void _Process(double delta)
    {
        if (!_isActive) return;

        _bobTime += (float)delta;
        _bossMesh.Position = _baseMeshPos + new Vector3(0.0f, Mathf.Sin(_bobTime * 2.2f) * 0.15f, 0.0f);
        _bossMesh.RotateY((float)delta * 0.6f);
    }

    public void SetCombatActive(bool active)
    {
        _isActive = active;
        _aoeTimer.Paused = !active;
    }

    public void TakeDamage(int amount)
    {
        CurrentHp = Mathf.Max(0, CurrentHp - amount);
        PlayHitFlash();

        if (CurrentHp <= 0)
        {
            _isActive = false;
            _aoeTimer.Stop();
            EmitSignal(SignalName.BossDefeated);
        }
    }

    private void PlayHitFlash()
    {
        if (_bossMesh.GetSurfaceOverrideMaterial(0) is not StandardMaterial3D mat) return;

        mat.AlbedoColor = Colors.White;
        var tween = CreateTween();
        tween.TweenProperty(mat, "albedo_color", _bossColor, 0.25);
        tween.Parallel().TweenProperty(_bossMesh, "scale", new Vector3(1.18f, 0.85f, 1.18f), 0.08);
        tween.TweenProperty(_bossMesh, "scale", Vector3.One, 0.15);
    }

    private void OnAoETimerTimeout()
    {
        if (!_isActive || AoEZoneScene == null || _aoeContainer == null) return;

        var zone = AoEZoneScene.Instantiate<AoEZone>();
        Vector3 spawnPos = _playerTarget != null
            ? new Vector3(_playerTarget.GlobalPosition.X, 0.05f, _playerTarget.GlobalPosition.Z)
            : new Vector3(0.0f, 0.05f, 3.0f);

        spawnPos.X = Mathf.Clamp(spawnPos.X, -7.5f, 7.5f);
        spawnPos.Z = Mathf.Clamp(spawnPos.Z, -7.5f, 7.5f);

        _aoeContainer.AddChild(zone);
        zone.GlobalPosition = spawnPos;
        zone.PlayerHit += () => EmitSignal(SignalName.AoEPlayerHit);
        AudioManager.Instance.PlaySfx("aoe");
    }
}
