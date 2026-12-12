using System.Collections.Generic;
using CodeArenaGodot.Autoload;
using CodeArenaGodot.Boss;
using CodeArenaGodot.Data;
using CodeArenaGodot.Player;
using CodeArenaGodot.UI;
using Godot;

namespace CodeArenaGodot.Arena;

public partial class ArenaManager : Node3D
{
    private PlayerController _player = null!;
    private BossController _boss = null!;
    private Camera3D _camera = null!;
    private Node3D _aoeContainer = null!;
    private HudUI _hud = null!;
    private QuizPanelUI _quizPanel = null!;

    private PanelContainer _defeatPanel = null!;
    private Label _defeatRewardLabel = null!;
    private Label _defeatCorrectLabel = null!;
    private Label _defeatExplanationLabel = null!;

    private PanelContainer _victoryPanel = null!;
    private Label _victoryInfoLabel = null!;
    private Button _nextOrShopBtn = null!;

    private BossDefinition _bossDef = null!;
    private List<QuestionItem> _questionDeck = new();
    private int _questionCursor;
    private QuestionItem? _activeQuestion;
    private bool _battleEnded;
    private bool _isQuizOpen;
    private Vector3 _cameraBasePos;

    public override void _Ready()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlayBattleMusic();

        _player = GetNode<PlayerController>("Player");
        _boss = GetNode<BossController>("Boss");
        _camera = GetNode<Camera3D>("Camera3D");
        _aoeContainer = GetNode<Node3D>("AoEContainer");

        _hud = GetNode<HudUI>("CanvasLayer/HUD");
        _quizPanel = GetNode<QuizPanelUI>("CanvasLayer/QuizPanel");

        _defeatPanel = GetNode<PanelContainer>("CanvasLayer/DefeatPanel");
        _defeatRewardLabel = GetNode<Label>("CanvasLayer/DefeatPanel/VBoxContainer/RewardLabel");
        _defeatCorrectLabel = GetNode<Label>("CanvasLayer/DefeatPanel/VBoxContainer/CorrectAnswerLabel");
        _defeatExplanationLabel = GetNode<Label>("CanvasLayer/DefeatPanel/VBoxContainer/ExplanationLabel");

        _victoryPanel = GetNode<PanelContainer>("CanvasLayer/VictoryPanel");
        _victoryInfoLabel = GetNode<Label>("CanvasLayer/VictoryPanel/VBoxContainer/VictoryInfoLabel");
        _nextOrShopBtn = GetNode<Button>("CanvasLayer/VictoryPanel/VBoxContainer/VictoryButtons/NextOrShopButton");

        _defeatPanel.Visible = false;
        _victoryPanel.Visible = false;
        _cameraBasePos = _camera.Position;

        _bossDef = GameManager.Instance.GetCurrentBoss();
        _questionDeck = GameManager.Instance.GetShuffledQuestionsForBoss(_bossDef.CategoryKey);
        _questionCursor = 0;

        _boss.Initialize(_bossDef, _aoeContainer, _player);
        _hud.SetBossInfo(_bossDef, _boss.CurrentHp, _boss.MaxHp);

        _player.AttackRequested += OnPlayerAttackRequested;
        _quizPanel.AnswerSubmitted += OnQuizAnswerSubmitted;
        _boss.AoEPlayerHit += OnBossAoEPlayerHit;
        _boss.BossDefeated += OnBossDefeated;

        GetNode<Button>("CanvasLayer/DefeatPanel/VBoxContainer/DefeatButtons/RetryButton").Pressed += OnRetryPressed;
        GetNode<Button>("CanvasLayer/DefeatPanel/VBoxContainer/DefeatButtons/ShopButton").Pressed += OnGoShopPressed;
        GetNode<Button>("CanvasLayer/DefeatPanel/VBoxContainer/DefeatButtons/MenuButton").Pressed += OnGoMenuPressed;

        _nextOrShopBtn.Pressed += OnVictoryNextOrShopPressed;
        GetNode<Button>("CanvasLayer/VictoryPanel/VBoxContainer/VictoryButtons/MenuButton").Pressed += OnGoMenuPressed;
    }

    public override void _Process(double delta)
    {
        if (!_battleEnded && !_isQuizOpen)
        {
            _hud.SetAttackPromptVisible(_player.IsBossInRange);
        }
        else
        {
            _hud.SetAttackPromptVisible(false);
        }
    }

    private void OnPlayerAttackRequested()
    {
        if (_battleEnded || _isQuizOpen || _questionDeck.Count == 0) return;

        if (_questionCursor >= _questionDeck.Count)
        {
            _questionDeck = GameManager.Instance.GetShuffledQuestionsForBoss(_bossDef.CategoryKey);
            _questionCursor = 0;
        }

        _activeQuestion = _questionDeck[_questionCursor++];
        _isQuizOpen = true;
        _player.InputEnabled = false;

        Engine.TimeScale = 0.2f;
        AudioManager.Instance.SetQuestionMuffle(true);
        _quizPanel.OpenQuestion(_bossDef.TopicTitle, _activeQuestion);
    }

    private void OnQuizAnswerSubmitted(bool isCorrect, float elapsedSeconds)
    {
        _isQuizOpen = false;
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.SetQuestionMuffle(false);

        if (isCorrect)
        {
            _player.InputEnabled = true;
            _player.PlaySwordSwingAnimation();
            AudioManager.Instance.PlaySfx("swing");
            AudioManager.Instance.PlaySfx("hit");
            ShakeCamera();

            int damage = (GameManager.Instance.HasSharpenedGreatsword && elapsedSeconds < 5.0f) ? 2 : 1;
            _boss.TakeDamage(damage);
            _hud.UpdateBossHp(_boss.CurrentHp);
        }
        else
        {
            if (GameManager.Instance.ConsumeCompilerShield())
            {
                AudioManager.Instance.PlaySfx("shield_break");
                ShakeCamera(0.25f);
                _player.InputEnabled = true;
            }
            else
            {
                TriggerDefeat(
                    _activeQuestion != null ? _activeQuestion.Options[_activeQuestion.CorrectIndex] : "-",
                    _activeQuestion?.Explanation ?? "Неверный ответ привёл к контратаке босса."
                );
            }
        }
    }

    private void OnBossAoEPlayerHit()
    {
        if (_battleEnded) return;

        if (GameManager.Instance.ConsumeCompilerShield())
        {
            AudioManager.Instance.PlaySfx("shield_break");
            ShakeCamera(0.25f);
            return;
        }

        if (_isQuizOpen)
        {
            _quizPanel.Visible = false;
            _isQuizOpen = false;
            Engine.TimeScale = 1.0f;
            AudioManager.Instance.SetQuestionMuffle(false);
        }

        TriggerDefeat(
            "Уклонение от AoE-зоны",
            "Вы остались в красной зоне атаки босса до завершения 1.5 сек задержки. Выходите из зоны заранее!"
        );
    }

    private void OnBossDefeated()
    {
        _battleEnded = true;
        _player.InputEnabled = false;
        GameManager.Instance.RegisterBossVictory(_bossDef.Index);

        bool hasNextRushBoss = GameManager.Instance.AdvanceBossRush();
        _victoryInfoLabel.Text = $"Босс «{_bossDef.Name}» повержен!\nНаграда: +{GameManager.VictoryGoldReward} золота.\nВсего золота: {GameManager.Instance.Gold}";
        _nextOrShopBtn.Text = hasNextRushBoss ? "В магазин перед следующим боссом" : "В магазин";
        _victoryPanel.Visible = true;
    }

    private void TriggerDefeat(string correctAnswerText, string explanationText)
    {
        _battleEnded = true;
        _player.InputEnabled = false;
        _boss.SetCombatActive(false);

        AudioManager.Instance.FadeOutOnDeath();

        int damageDealt = _boss.MaxHp - _boss.CurrentHp;
        int consolationGold = GameManager.Instance.RegisterDefeat(damageDealt);

        _defeatRewardLabel.Text = $"Снято HP босса: {damageDealt}/{_boss.MaxHp}  |  Утешительная награда: +{consolationGold} золота";
        _defeatCorrectLabel.Text = $"Правильный ответ: {correctAnswerText}";
        _defeatExplanationLabel.Text = $"Пояснение: {explanationText}";
        _defeatPanel.Visible = true;
    }

    private void ShakeCamera(float intensity = 0.35f)
    {
        var tween = CreateTween();
        tween.TweenProperty(_camera, "position", _cameraBasePos + new Vector3(intensity, intensity * 0.5f, -intensity), 0.04);
        tween.TweenProperty(_camera, "position", _cameraBasePos + new Vector3(-intensity, -intensity * 0.4f, intensity), 0.04);
        tween.TweenProperty(_camera, "position", _cameraBasePos + new Vector3(intensity * 0.5f, 0.0f, intensity * 0.5f), 0.04);
        tween.TweenProperty(_camera, "position", _cameraBasePos, 0.05);
    }

    private void OnRetryPressed()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlaySfx("click");
        GetTree().ReloadCurrentScene();
    }

    private void OnGoShopPressed()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlaySfx("click");
        GetTree().ChangeSceneToFile("res://scenes/Shop.tscn");
    }

    private void OnVictoryNextOrShopPressed()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlaySfx("click");
        GetTree().ChangeSceneToFile("res://scenes/Shop.tscn");
    }

    private void OnGoMenuPressed()
    {
        Engine.TimeScale = 1.0f;
        AudioManager.Instance.PlaySfx("click");
        GetTree().ChangeSceneToFile("res://scenes/MainMenu.tscn");
    }
}
