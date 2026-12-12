using System;
using System.Collections.Generic;
using CodeArenaGodot.Autoload;
using CodeArenaGodot.Data;
using Godot;

namespace CodeArenaGodot.UI;

public partial class QuizPanelUI : PanelContainer
{
    private Label _topicLabel = null!;
    private Label _critTimerLabel = null!;
    private Label _questionLabel = null!;
    private Label _hintLabel = null!;
    private Button[] _optionButtons = null!;
    private Button _useDebuggerBtn = null!;
    private Button _useScrollBtn = null!;

    private QuestionItem? _currentQuestion;
    private ulong _openTimeMsec;
    private bool _debuggerUsedThisQuestion;
    private bool _scrollUsedThisQuestion;
    private readonly Random _rng = new();

    [Signal]
    public delegate void AnswerSubmittedEventHandler(bool isCorrect, float elapsedSeconds);

    public override void _Ready()
    {
        Visible = false;
        ProcessMode = ProcessModeEnum.Always;

        _topicLabel = GetNode<Label>("VBoxContainer/QuizHeader/TopicLabel");
        _critTimerLabel = GetNode<Label>("VBoxContainer/QuizHeader/CritTimerLabel");
        _questionLabel = GetNode<Label>("VBoxContainer/QuestionLabel");
        _hintLabel = GetNode<Label>("VBoxContainer/HintLabel");

        _optionButtons = new[]
        {
            GetNode<Button>("VBoxContainer/OptionsContainer/OptionButton0"),
            GetNode<Button>("VBoxContainer/OptionsContainer/OptionButton1"),
            GetNode<Button>("VBoxContainer/OptionsContainer/OptionButton2"),
            GetNode<Button>("VBoxContainer/OptionsContainer/OptionButton3")
        };

        _useDebuggerBtn = GetNode<Button>("VBoxContainer/ConsumablesBar/UseDebuggerButton");
        _useScrollBtn = GetNode<Button>("VBoxContainer/ConsumablesBar/UseScrollButton");

        for (int i = 0; i < _optionButtons.Length; i++)
        {
            int idx = i;
            _optionButtons[i].Pressed += () => OnOptionSelected(idx);
        }

        _useDebuggerBtn.Pressed += UseDebugger5050;
        _useScrollBtn.Pressed += UseDocScroll;
    }

    public void OpenQuestion(string topicTitle, QuestionItem item)
    {
        _currentQuestion = item;
        _openTimeMsec = Time.GetTicksMsec();
        _debuggerUsedThisQuestion = false;
        _scrollUsedThisQuestion = false;

        _topicLabel.Text = $"Тема: {topicTitle}";
        _questionLabel.Text = item.Question;
        _hintLabel.Visible = false;
        _hintLabel.Text = string.Empty;

        for (int i = 0; i < _optionButtons.Length; i++)
        {
            if (i < item.Options.Count)
            {
                _optionButtons[i].Text = $"{i + 1}) {item.Options[i]}";
                _optionButtons[i].Disabled = false;
                _optionButtons[i].Visible = true;
            }
            else
            {
                _optionButtons[i].Visible = false;
            }
        }

        RefreshConsumableButtons();
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;

        float elapsed = (Time.GetTicksMsec() - _openTimeMsec) / 1000.0f;
        if (GameManager.Instance.HasSharpenedGreatsword)
        {
            float remaining = Mathf.Max(0.0f, 5.0f - elapsed);
            _critTimerLabel.Text = remaining > 0.0f
                ? $"Крит (2 HP): {remaining:0.0}с"
                : "Крит: время вышло (1 HP)";
        }
        else
        {
            _critTimerLabel.Text = $"Время: {elapsed:0.0}с";
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible) return;

        if (@event.IsActionPressed("use_debugger"))
        {
            UseDebugger5050();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("use_scroll"))
        {
            UseDocScroll();
            GetViewport().SetInputAsHandled();
        }
    }

    private void RefreshConsumableButtons()
    {
        var gm = GameManager.Instance;
        _useDebuggerBtn.Text = $"[1] Дебаггер 50/50 (x{gm.Debugger5050Count})";
        _useDebuggerBtn.Disabled = _debuggerUsedThisQuestion || gm.Debugger5050Count <= 0;

        _useScrollBtn.Text = $"[2] Свиток документации (x{gm.DocScrollCount})";
        _useScrollBtn.Disabled = _scrollUsedThisQuestion || gm.DocScrollCount <= 0;
    }

    private void UseDebugger5050()
    {
        if (_currentQuestion == null || _debuggerUsedThisQuestion) return;
        if (!GameManager.Instance.ConsumeDebugger5050()) return;

        _debuggerUsedThisQuestion = true;
        AudioManager.Instance.PlaySfx("click");

        var wrongIndices = new List<int>();
        for (int i = 0; i < _optionButtons.Length; i++)
        {
            if (i != _currentQuestion.CorrectIndex && !_optionButtons[i].Disabled)
            {
                wrongIndices.Add(i);
            }
        }

        for (int removed = 0; removed < 2 && wrongIndices.Count > 0; removed++)
        {
            int pick = _rng.Next(wrongIndices.Count);
            int btnIdx = wrongIndices[pick];
            wrongIndices.RemoveAt(pick);
            _optionButtons[btnIdx].Disabled = true;
            _optionButtons[btnIdx].Text += " [УБРАНО]";
        }

        RefreshConsumableButtons();
    }

    private void UseDocScroll()
    {
        if (_currentQuestion == null || _scrollUsedThisQuestion) return;
        if (!GameManager.Instance.ConsumeDocScroll()) return;

        _scrollUsedThisQuestion = true;
        AudioManager.Instance.PlaySfx("click");
        _hintLabel.Text = $"Подсказка: {_currentQuestion.Hint}";
        _hintLabel.Visible = true;
        RefreshConsumableButtons();
    }

    private void OnOptionSelected(int index)
    {
        if (_currentQuestion == null) return;

        float elapsed = (Time.GetTicksMsec() - _openTimeMsec) / 1000.0f;
        bool isCorrect = index == _currentQuestion.CorrectIndex;

        Visible = false;
        EmitSignal(SignalName.AnswerSubmitted, isCorrect, elapsed);
    }
}
