using CodeArenaGodot.Autoload;
using CodeArenaGodot.Data;
using Godot;

namespace CodeArenaGodot.UI;

public partial class HudUI : Control
{
    private Label _bossNameLabel = null!;
    private ProgressBar _bossHpBar = null!;
    private Label _defeatedLabel = null!;
    private Label _goldLabel = null!;
    private Label _promptLabel = null!;
    private Label _shieldLabel = null!;
    private Label _debuggerLabel = null!;
    private Label _scrollLabel = null!;
    private Label _swordUpgradeLabel = null!;

    public override void _Ready()
    {
        _bossNameLabel = GetNode<Label>("TopBar/HBoxContainer/BossInfoVBox/BossNameLabel");
        _bossHpBar = GetNode<ProgressBar>("TopBar/HBoxContainer/BossInfoVBox/BossHpBar");
        _defeatedLabel = GetNode<Label>("TopBar/HBoxContainer/StatsVBox/DefeatedLabel");
        _goldLabel = GetNode<Label>("TopBar/HBoxContainer/StatsVBox/GoldLabel");
        _promptLabel = GetNode<Label>("PromptLabel");

        _shieldLabel = GetNode<Label>("BottomConsumables/ShieldBadge/Label");
        _debuggerLabel = GetNode<Label>("BottomConsumables/DebuggerBadge/Label");
        _scrollLabel = GetNode<Label>("BottomConsumables/ScrollBadge/Label");
        _swordUpgradeLabel = GetNode<Label>("BottomConsumables/SwordUpgradeBadge/Label");

        GameManager.Instance.StateChanged += RefreshState;
        RefreshState();
    }

    public override void _ExitTree()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= RefreshState;
        }
    }

    public void SetBossInfo(BossDefinition boss, int currentHp, int maxHp)
    {
        _bossNameLabel.Text = $"{boss.Name} — {boss.TopicTitle}";
        _bossHpBar.MaxValue = maxHp;
        _bossHpBar.Value = currentHp;
    }

    public void UpdateBossHp(int currentHp)
    {
        _bossHpBar.Value = currentHp;
    }

    public void SetAttackPromptVisible(bool visible)
    {
        _promptLabel.Visible = visible;
    }

    public void RefreshState()
    {
        var gm = GameManager.Instance;
        _defeatedLabel.Text = $"Побеждено боссов: {gm.DefeatedBossIndices.Count}/4";
        _goldLabel.Text = $"Золото: {gm.Gold}";

        _shieldLabel.Text = gm.HasCompilerShield ? "[Щит компилятора: АКТИВЕН]" : "[Щит: Нет]";
        _debuggerLabel.Text = $"[1] Дебаггер 50/50: x{gm.Debugger5050Count}";
        _scrollLabel.Text = $"[2] Свиток док.: x{gm.DocScrollCount}";
        _swordUpgradeLabel.Text = gm.HasSharpenedGreatsword ? "[Заточка: КРИТ <5с]" : "[Заточка: Нет]";
    }
}
