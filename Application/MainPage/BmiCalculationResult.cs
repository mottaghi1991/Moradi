using System.Text.Json.Serialization;

namespace Application.MainPage;

public sealed class BmiCalculationResult
{
    [JsonPropertyName("bmiValue")]
    public double BMIValue { get; init; }

    [JsonPropertyName("weightStatus")]
    public string? WeightStatus { get; init; }

    [JsonPropertyName("idealWeight")]
    public double IdealWeight { get; init; }

    [JsonPropertyName("healthyWeight")]
    public double HealthyWeight { get; init; }

    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    [JsonPropertyName("adviceTitle")]
    public string AdviceTitle { get; init; } = string.Empty;

    [JsonPropertyName("adviceDetail")]
    public string AdviceDetail { get; init; } = string.Empty;

    [JsonPropertyName("buttonText")]
    public string ButtonText { get; init; } = string.Empty;

    [JsonPropertyName("dangerText")]
    public string DangerText { get; init; } = string.Empty;

    [JsonPropertyName("color")]
    public string? Color { get; init; }

    [JsonPropertyName("showadvice")]
    public bool showadvice { get; init; }
}
