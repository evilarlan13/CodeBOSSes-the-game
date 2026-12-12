using Godot;

namespace CodeArenaGodot.Boss;

public partial class AoEZone : Area3D
{
    private const float TelegraphDuration = 1.5f;

    private MeshInstance3D _fillMesh = null!;
    private double _elapsed;
    private bool _triggered;
    private bool _playerInside;

    [Signal]
    public delegate void PlayerHitEventHandler();

    public override void _Ready()
    {
        _fillMesh = GetNode<MeshInstance3D>("FillMesh");
        _fillMesh.Scale = new Vector3(0.05f, 1.0f, 0.05f);

        BodyEntered += OnBodyEntered;
        BodyExited += OnBodyExited;
    }

    public override void _Process(double delta)
    {
        if (_triggered) return;

        _elapsed += delta;
        float progress = Mathf.Clamp((float)(_elapsed / TelegraphDuration), 0.0f, 1.0f);
        _fillMesh.Scale = new Vector3(progress, 1.0f, progress);

        if (_elapsed >= TelegraphDuration)
        {
            _triggered = true;
            TriggerExplosion();
        }
    }

    private void TriggerExplosion()
    {
        if (_playerInside)
        {
            EmitSignal(SignalName.PlayerHit);
        }

        var tween = CreateTween();
        tween.TweenProperty(_fillMesh, "scale", new Vector3(1.15f, 1.0f, 1.15f), 0.12);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    private void OnBodyEntered(Node3D body)
    {
        if (body.IsInGroup("player"))
        {
            _playerInside = true;
        }
    }

    private void OnBodyExited(Node3D body)
    {
        if (body.IsInGroup("player"))
        {
            _playerInside = false;
        }
    }
}
