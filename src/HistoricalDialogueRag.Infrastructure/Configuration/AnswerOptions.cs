namespace HistoricalDialogueRag.Infrastructure.Configuration;

public sealed class AnswersOptions
{
    public const string SectionName = "Answers";

    public string Provider { get; init; } = "ollama";

    public OllamaAnswerOptions Ollama { get; init; } = new();

    public YandexAnswerOptions Yandex { get; init; } = new();
}

public sealed class OllamaAnswerOptions
{
    public string BaseUrl { get; init; } = "http://localhost:11434";

    public string Model { get; init; } = "llama3.1";

    public double Temperature { get; init; } = 0.2;

    public int NumPredict { get; init; } = 700;
}

public sealed class YandexAnswerOptions
{
    public string BaseUrl { get; init; } = "https://ai.api.cloud.yandex.net/v1";

    public string ApiKey { get; init; } = string.Empty;

    public string FolderId { get; init; } = string.Empty;

    public string Model { get; init; } = "deepseek-v32";

    public double Temperature { get; init; } = 0.2;
}