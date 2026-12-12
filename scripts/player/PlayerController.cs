using Godot;

namespace CodeArenaGodot.Player;

public partial class PlayerController : CharacterBody3D
{
    [Export] public float MoveSpeed { get; set; } = 8.5f;
    [Export] public float RotationSpeed { get; set; } = 14.0f;

    public bool InputEnabled { get; set; } = true;
    public bool IsBossInRange { get; private set; }

    private Node3D _swordPivot = null!;
    private Area3D _attackArea = null!;
    private float _baseSwordYaw;

    [Signal]
    public delegate void AttackRequestedEventHandler();

    public override void _Ready()
    {
        _swordPivot = GetNode<Node3D>("SwordPivot");
        _attackArea = GetNode<Area3D>("AttackArea");
        _baseSwordYaw = _swordPivot.RotationDegrees.Y;

        _attackArea.BodyEntered += OnAttackAreaBodyEntered;
        _attackArea.BodyExited += OnAttackAreaBodyExited;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!InputEnabled)
        {
            Velocity = Vector3.Zero;
            return;
        }

        Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        Vector3 direction = new Vector3(input.X, 0.0f, input.Y);

        if (direction.LengthSquared() > 0.001f)
        {
            direction = direction.Normalized();
            Velocity = direction * MoveSpeed;

            float targetAngle = Mathf.Atan2(-direction.X, -direction.Z);
            float currentAngle = Rotation.Y;
            Rotation = new Vector3(0.0f, Mathf.LerpAngle(currentAngle, targetAngle, (float)delta * RotationSpeed), 0.0f);
        }
        else
        {
            Velocity = Velocity.MoveToward(Vector3.Zero, MoveSpeed * 10.0f * (float)delta);
        }

        MoveAndSlide();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!InputEnabled) return;

        if (@event.IsActionPressed("attack") && IsBossInRange)
        {
            EmitSignal(SignalName.AttackRequested);
            GetViewport().SetInputAsHandled();
        }
    }

    public void PlaySwordSwingAnimation()
    {
        var tween = CreateTween();
        tween.TweenProperty(_swordPivot, "rotation_degrees:y", _baseSwordYaw + 85.0f, 0.08)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_swordPivot, "rotation_degrees:y", _baseSwordYaw - 115.0f, 0.14)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(_swordPivot, "rotation_degrees:y", _baseSwordYaw, 0.20)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    private void OnAttackAreaBodyEntered(Node3D body)
    {
        if (body.IsInGroup("boss"))
        {
            IsBossInRange = true;
        }
    }

    private void OnAttackAreaBodyExited(Node3D body)
    {
        if (body.IsInGroup("boss"))
        {
            IsBossInRange = false;
        }
    }
}
