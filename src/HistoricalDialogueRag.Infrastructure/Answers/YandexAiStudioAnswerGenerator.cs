using System.ClientModel;
using HistoricalDialogueRag.Core.Application.Abstractions.Dialogue;
using HistoricalDialogueRag.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;

namespace HistoricalDialogueRag.Infrastructure.Answers;

public sealed class YandexAiStudioAnswerGenerator : IAnswerGenerator
{
    private readonly ChatClient _chatClient;
    private readonly AnswersOptions _options;

    public YandexAiStudioAnswerGenerator(IOptions<AnswersOptions> options)
    {
        _options = options.Value;

        var yandex = _options.Yandex;

        if (string.IsNullOrWhiteSpace(yandex.ApiKey))
            throw new InvalidOperationException("Yandex API key is required for Yandex answer provider.");

        if (string.IsNullOrWhiteSpace(yandex.BaseUrl))
            throw new InvalidOperationException("Yandex base URL is required for Yandex answer provider.");

        var modelUri = BuildModelUri(yandex);

        _chatClient = new ChatClient(
            model: modelUri,
            credential: new ApiKeyCredential(yandex.ApiKey.Trim()),
            options: new OpenAIClientOptions
            {
                Endpoint = new Uri(yandex.BaseUrl.TrimEnd('/'))
            });
    }

    public async Task<GeneratedAnswer> GenerateAsync(
        AnswerGenerationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ContextChunks.Count == 0)
            return new GeneratedAnswer(request.FallbackMessage);

        if (string.IsNullOrWhiteSpace(request.Prompt))
            return new GeneratedAnswer(request.FallbackMessage);

        var messages = new ChatMessage[]
        {
            new UserChatMessage(request.Prompt)
        };

        var options = new ChatCompletionOptions
        {
            Temperature = (float)_options.Yandex.Temperature
        };

        ChatCompletion completion;

        try
        {
            completion = await _chatClient.CompleteChatAsync(
                messages,
                options,
                cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Yandex AI Studio operation failed: generate answer.",
                ex);
        }

        var answer = completion.Content.Count > 0
            ? completion.Content[0].Text?.Trim()
            : null;

        return string.IsNullOrWhiteSpace(answer)
            ? new GeneratedAnswer(request.FallbackMessage)
            : new GeneratedAnswer(answer);
    }

    private static string BuildModelUri(YandexAnswerOptions options)
    {
        var model = options.Model.Trim();

        if (model.StartsWith("gpt://", StringComparison.OrdinalIgnoreCase))
            return model;

        if (string.IsNullOrWhiteSpace(options.FolderId))
            throw new InvalidOperationException(
                "Yandex folder ID is required when model is not a full gpt:// model URI.");

        return $"gpt://{options.FolderId.Trim()}/{model}";
    }
}