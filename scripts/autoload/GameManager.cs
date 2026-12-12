using System;
using System.Collections.Generic;
using System.Text.Json;
using CodeArenaGodot.Data;
using Godot;

namespace CodeArenaGodot.Autoload;

public partial class GameManager : Node
{
    public static GameManager Instance { get; private set; } = null!;

    private const string SavePath = "user://save.json";
    private const string QuestionsPath = "res://data/questions.json";

    public const int PriceCompilerShield = 150;
    public const int PriceDebugger5050 = 80;
    public const int PriceDocScroll = 60;
    public const int PriceSharpenedSword = 200;

    public const int VictoryGoldReward = 100;
    public const int ConsolationGoldPerHp = 15;
    public const int BossMaxHp = 4;

    public int Gold { get; private set; } = 100;
    public bool HasCompilerShield { get; private set; }
    public int Debugger5050Count { get; private set; }
    public int DocScrollCount { get; private set; }
    public bool HasSharpenedGreatsword { get; private set; }

    public int CurrentBossIndex { get; private set; }
    public bool IsBossRushMode { get; private set; }
    public HashSet<int> DefeatedBossIndices { get; private set; } = new();

    public IReadOnlyList<BossDefinition> Bosses { get; } = new List<BossDefinition>
    {
        new(0, "Страж ООП", "Основы ООП", "oop", BossShape.Cube, new Color(0.20f, 0.45f, 0.95f)),
        new(1, "Архитектор Лабиринта", "Алгоритмы и структуры данных", "algorithms", BossShape.Pyramid, new Color(0.62f, 0.25f, 0.90f)),
        new(2, "Хранитель Таблиц", "SQL и базы данных", "sql", BossShape.Cylinder, new Color(0.18f, 0.78f, 0.42f)),
        new(3, "Титан Систем", "Архитектура ПО", "architecture", BossShape.Octahedron, new Color(0.92f, 0.22f, 0.22f))
    };

    private QuestionBank _questionBank = new();
    private readonly Random _rng = new();

    [Signal]
    public delegate void StateChangedEventHandler();

    public override void _Ready()
    {
        Instance = this;
        LoadQuestions();
        LoadSave();
    }

    public BossDefinition GetCurrentBoss() => Bosses[Math.Clamp(CurrentBossIndex, 0, Bosses.Count - 1)];

    public void StartSingleBoss(int bossIndex)
    {
        CurrentBossIndex = Math.Clamp(bossIndex, 0, Bosses.Count - 1);
        IsBossRushMode = false;
    }

    public void StartBossRush()
    {
        CurrentBossIndex = 0;
        IsBossRushMode = true;
    }

    public bool AdvanceBossRush()
    {
        if (!IsBossRushMode) return false;
        if (CurrentBossIndex + 1 < Bosses.Count)
        {
            CurrentBossIndex++;
            return true;
        }
        return false;
    }

    public List<QuestionItem> GetShuffledQuestionsForBoss(string categoryKey)
    {
        List<QuestionItem> source = categoryKey switch
        {
            "oop" => _questionBank.Oop,
            "algorithms" => _questionBank.Algorithms,
            "sql" => _questionBank.Sql,
            "architecture" => _questionBank.Architecture,
            _ => _questionBank.Oop
        };

        var copy = new List<QuestionItem>(source);
        for (int i = copy.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (copy[i], copy[j]) = (copy[j], copy[i]);
        }
        return copy;
    }

    public void RegisterBossVictory(int bossIndex)
    {
        Gold += VictoryGoldReward;
        DefeatedBossIndices.Add(bossIndex);
        SaveGame();
        EmitSignal(SignalName.StateChanged);
    }

    public int RegisterDefeat(int damageDealtToBoss)
    {
        int reward = Math.Max(0, damageDealtToBoss) * ConsolationGoldPerHp;
        Gold += reward;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return reward;
    }

    public bool TryBuyCompilerShield()
    {
        if (HasCompilerShield || Gold < PriceCompilerShield) return false;
        Gold -= PriceCompilerShield;
        HasCompilerShield = true;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public bool TryBuyDebugger5050()
    {
        if (Gold < PriceDebugger5050) return false;
        Gold -= PriceDebugger5050;
        Debugger5050Count++;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public bool TryBuyDocScroll()
    {
        if (Gold < PriceDocScroll) return false;
        Gold -= PriceDocScroll;
        DocScrollCount++;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public bool TryBuySharpenedSword()
    {
        if (HasSharpenedGreatsword || Gold < PriceSharpenedSword) return false;
        Gold -= PriceSharpenedSword;
        HasSharpenedGreatsword = true;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public bool ConsumeCompilerShield()
    {
        if (!HasCompilerShield) return false;
        HasCompilerShield = false;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public bool ConsumeDebugger5050()
    {
        if (Debugger5050Count <= 0) return false;
        Debugger5050Count--;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public bool ConsumeDocScroll()
    {
        if (DocScrollCount <= 0) return false;
        DocScrollCount--;
        SaveGame();
        EmitSignal(SignalName.StateChanged);
        return true;
    }

    public void ResetProgress()
    {
        Gold = 100;
        HasCompilerShield = false;
        Debugger5050Count = 0;
        DocScrollCount = 0;
        HasSharpenedGreatsword = false;
        DefeatedBossIndices.Clear();
        SaveGame();
        EmitSignal(SignalName.StateChanged);
    }

    private void LoadQuestions()
    {
        if (!Godot.FileAccess.FileExists(QuestionsPath))
        {
            GD.PushError($"Questions file not found at {QuestionsPath}");
            return;
        }

        using var file = Godot.FileAccess.Open(QuestionsPath, Godot.FileAccess.ModeFlags.Read);
        string json = file.GetAsText();
        var loaded = JsonSerializer.Deserialize<QuestionBank>(json);
        if (loaded != null)
        {
            _questionBank = loaded;
        }
    }

    public void SaveGame()
    {
        var data = new SaveData
        {
            Gold = Gold,
            HasCompilerShield = HasCompilerShield,
            Debugger5050Count = Debugger5050Count,
            DocScrollCount = DocScrollCount,
            HasSharpenedGreatsword = HasSharpenedGreatsword,
            DefeatedBossIndices = new List<int>(DefeatedBossIndices)
        };

        string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        using var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Write);
        file?.StoreString(json);
    }

    private void LoadSave()
    {
        if (!Godot.FileAccess.FileExists(SavePath)) return;

        try
        {
            using var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Read);
            string json = file.GetAsText();
            var data = JsonSerializer.Deserialize<SaveData>(json);
            if (data == null) return;

            Gold = data.Gold;
            HasCompilerShield = data.HasCompilerShield;
            Debugger5050Count = data.Debugger5050Count;
            DocScrollCount = data.DocScrollCount;
            HasSharpenedGreatsword = data.HasSharpenedGreatsword;
            DefeatedBossIndices = new HashSet<int>(data.DefeatedBossIndices ?? new List<int>());
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Failed to load save.json: {ex.Message}");
        }
    }

    private class SaveData
    {
        public int Gold { get; set; }
        public bool HasCompilerShield { get; set; }
        public int Debugger5050Count { get; set; }
        public int DocScrollCount { get; set; }
        public bool HasSharpenedGreatsword { get; set; }
        public List<int>? DefeatedBossIndices { get; set; }
    }
}
