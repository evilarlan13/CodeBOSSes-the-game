using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CodeArenaGodot.Data;

public class QuestionItem
{
    [JsonPropertyName("question")]
    public string Question { get; set; } = string.Empty;

    [JsonPropertyName("options")]
    public List<string> Options { get; set; } = new();

    [JsonPropertyName("correctIndex")]
    public int CorrectIndex { get; set; }

    [JsonPropertyName("hint")]
    public string Hint { get; set; } = string.Empty;

    [JsonPropertyName("explanation")]
    public string Explanation { get; set; } = string.Empty;
}

public class QuestionBank
{
    [JsonPropertyName("oop")]
    public List<QuestionItem> Oop { get; set; } = new();

    [JsonPropertyName("algorithms")]
    public List<QuestionItem> Algorithms { get; set; } = new();

    [JsonPropertyName("sql")]
    public List<QuestionItem> Sql { get; set; } = new();

    [JsonPropertyName("architecture")]
    public List<QuestionItem> Architecture { get; set; } = new();
}

public enum BossShape
{
    Cube,
    Pyramid,
    Cylinder,
    Octahedron
}

public record BossDefinition(
    int Index,
    string Name,
    string TopicTitle,
    string CategoryKey,
    BossShape Shape,
    Godot.Color Color
);
