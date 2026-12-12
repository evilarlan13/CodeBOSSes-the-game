using CodeArenaGodot.Autoload;
using Godot;

namespace CodeArenaGodot.UI;

public partial class ShopUI : Control
{
    private Label _goldLabel = null!;
    private Button _buyShieldBtn = null!;
    private Button _buyDebuggerBtn = null!;
    private Button _buyScrollBtn = null!;
    private Button _buySwordBtn = null!;
    private Button _nextBattleBtn = null!;

    public override void _Ready()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlayMenuMusic();

        _goldLabel = GetNode<Label>("MarginContainer/VBoxContainer/HeaderRow/GoldLabel");
        _buyShieldBtn = GetNode<Button>("MarginContainer/VBoxContainer/ItemsContainer/ShieldCard/HBoxContainer/BuyShieldButton");
        _buyDebuggerBtn = GetNode<Button>("MarginContainer/VBoxContainer/ItemsContainer/DebuggerCard/HBoxContainer/BuyDebuggerButton");
        _buyScrollBtn = GetNode<Button>("MarginContainer/VBoxContainer/ItemsContainer/ScrollCard/HBoxContainer/BuyScrollButton");
        _buySwordBtn = GetNode<Button>("MarginContainer/VBoxContainer/ItemsContainer/SwordCard/HBoxContainer/BuySwordButton");

        var backMenuBtn = GetNode<Button>("MarginContainer/VBoxContainer/FooterRow/BackMenuButton");
        _nextBattleBtn = GetNode<Button>("MarginContainer/VBoxContainer/FooterRow/NextBattleButton");

        _buyShieldBtn.Pressed += () => { if (GameManager.Instance.TryBuyCompilerShield()) PlayBuyAndRefresh(); };
        _buyDebuggerBtn.Pressed += () => { if (GameManager.Instance.TryBuyDebugger5050()) PlayBuyAndRefresh(); };
        _buyScrollBtn.Pressed += () => { if (GameManager.Instance.TryBuyDocScroll()) PlayBuyAndRefresh(); };
        _buySwordBtn.Pressed += () => { if (GameManager.Instance.TryBuySharpenedSword()) PlayBuyAndRefresh(); };

        backMenuBtn.Pressed += () =>
        {
            AudioManager.Instance.PlaySfx("click");
            GetTree().ChangeSceneToFile("res://scenes/MainMenu.tscn");
        };

        _nextBattleBtn.Pressed += () =>
        {
            AudioManager.Instance.PlaySfx("click");
            GetTree().ChangeSceneToFile("res://scenes/Arena.tscn");
        };

        RefreshUI();
    }

    private void PlayBuyAndRefresh()
    {
        AudioManager.Instance.PlaySfx("click");
        RefreshUI();
    }

    private void RefreshUI()
    {
        var gm = GameManager.Instance;
        _goldLabel.Text = $"Золото: {gm.Gold}";

        _buyShieldBtn.Disabled = gm.HasCompilerShield || gm.Gold < GameManager.PriceCompilerShield;
        _buyShieldBtn.Text = gm.HasCompilerShield ? "Активен" : $"Купить ({GameManager.PriceCompilerShield})";

        _buyDebuggerBtn.Disabled = gm.Gold < GameManager.PriceDebugger5050;
        _buyDebuggerBtn.Text = $"Купить ({GameManager.PriceDebugger5050}) [В наличии: {gm.Debugger5050Count}]";

        _buyScrollBtn.Disabled = gm.Gold < GameManager.PriceDocScroll;
        _buyScrollBtn.Text = $"Купить ({GameManager.PriceDocScroll}) [В наличии: {gm.DocScrollCount}]";

        _buySwordBtn.Disabled = gm.HasSharpenedGreatsword || gm.Gold < GameManager.PriceSharpenedSword;
        _buySwordBtn.Text = gm.HasSharpenedGreatsword ? "Куплено" : $"Купить ({GameManager.PriceSharpenedSword})";

        var boss = gm.GetCurrentBoss();
        _nextBattleBtn.Text = $"В бой: {boss.Name}";
    }
}
