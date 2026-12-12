using CodeArenaGodot.Autoload;
using Godot;

namespace CodeArenaGodot.UI;

public partial class MainMenuUI : Control
{
    private Label _statsLabel = null!;
    private Button[] _bossButtons = null!;

    public override void _Ready()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlayMenuMusic();

        _statsLabel = GetNode<Label>("CenterContainer/VBoxContainer/StatsLabel");
        var startRushBtn = GetNode<Button>("CenterContainer/VBoxContainer/StartRushButton");
        var shopBtn = GetNode<Button>("CenterContainer/VBoxContainer/BottomButtons/ShopButton");
        var resetBtn = GetNode<Button>("CenterContainer/VBoxContainer/BottomButtons/ResetButton");

        _bossButtons = new[]
        {
            GetNode<Button>("CenterContainer/VBoxContainer/BossGrid/Boss0Button"),
            GetNode<Button>("CenterContainer/VBoxContainer/BossGrid/Boss1Button"),
            GetNode<Button>("CenterContainer/VBoxContainer/BossGrid/Boss2Button"),
            GetNode<Button>("CenterContainer/VBoxContainer/BossGrid/Boss3Button")
        };

        startRushBtn.Pressed += OnStartRushPressed;
        shopBtn.Pressed += OnShopPressed;
        resetBtn.Pressed += OnResetPressed;

        for (int i = 0; i < _bossButtons.Length; i++)
        {
            int bossIndex = i;
            _bossButtons[i].Pressed += () => OnSelectBossPressed(bossIndex);
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        var gm = GameManager.Instance;
        _statsLabel.Text = $"Золото: {gm.Gold}  |  Побеждено боссов: {gm.DefeatedBossIndices.Count}/4  |  Щит: {(gm.HasCompilerShield ? "Да" : "Нет")}";

        for (int i = 0; i < _bossButtons.Length && i < gm.Bosses.Count; i++)
        {
            var boss = gm.Bosses[i];
            string mark = gm.DefeatedBossIndices.Contains(i) ? " [Побеждён]" : "";
            _bossButtons[i].Text = $"{boss.Name}{mark}\n({boss.TopicTitle})";
        }
    }

    private void OnStartRushPressed()
    {
        AudioManager.Instance.PlaySfx("click");
        GameManager.Instance.StartBossRush();
        GetTree().ChangeSceneToFile("res://scenes/Arena.tscn");
    }

    private void OnSelectBossPressed(int bossIndex)
    {
        AudioManager.Instance.PlaySfx("click");
        GameManager.Instance.StartSingleBoss(bossIndex);
        GetTree().ChangeSceneToFile("res://scenes/Arena.tscn");
    }

    private void OnShopPressed()
    {
        AudioManager.Instance.PlaySfx("click");
        GetTree().ChangeSceneToFile("res://scenes/Shop.tscn");
    }

    private void OnResetPressed()
    {
        AudioManager.Instance.PlaySfx("click");
        GameManager.Instance.ResetProgress();
        RefreshUI();
    }
}
