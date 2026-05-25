using HistoricalDialogueRag.Core.Application.Abstractions.Corpus;
using HistoricalDialogueRag.Core.Application.Abstractions.Dialogue;
using HistoricalDialogueRag.Core.Application.Abstractions.Indexing;
using HistoricalDialogueRag.Infrastructure.Answers;
using HistoricalDialogueRag.Infrastructure.Configuration;
using HistoricalDialogueRag.Infrastructure.Corpus;
using HistoricalDialogueRag.Infrastructure.Embeddings;
using HistoricalDialogueRag.Infrastructure.Registry;
using HistoricalDialogueRag.Infrastructure.VectorStore;
using Microsoft.Extensions.Options;

namespace HistoricalDialogueRag.Web.Composition;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<CorpusOptions>()
            .Bind(configuration.GetSection(CorpusOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.RootPath))
            .ValidateOnStart();

        services
            .AddOptions<IndexingOptions>()
            .Bind(configuration.GetSection(IndexingOptions.SectionName))
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.RegistryPath))
            .ValidateOnStart();

        services
            .AddOptions<QdrantOptions>()
            .Bind(configuration.GetSection(QdrantOptions.SectionName))
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.BaseUrl) &&
                !string.IsNullOrWhiteSpace(options.CollectionName) &&
                options.VectorSize > 0)
            .ValidateOnStart();

        services
            .AddOptions<EmbeddingsOptions>()
            .Bind(configuration.GetSection(EmbeddingsOptions.SectionName))
            .Validate(options =>
                !string.IsNullOrWhiteSpace(options.Provider) &&
                options.BatchSize > 0 &&
                !string.IsNullOrWhiteSpace(options.Ollama.BaseUrl) &&
                !string.IsNullOrWhiteSpace(options.Ollama.Model))
            .ValidateOnStart();

        services
            .AddOptions<AnswersOptions>()
            .Bind(configuration.GetSection(AnswersOptions.SectionName))
            .Validate(IsValidAnswersOptions)
            .ValidateOnStart();

        services.AddHttpClient<OllamaEmbeddingProvider>();
        services.AddHttpClient<OllamaAnswerGenerator>();
        services.AddHttpClient<QdrantVectorStore>();

        services.AddSingleton<YandexAiStudioAnswerGenerator>();

        services.AddSingleton<ICorpusDocumentProvider, ManualMarkdownCorpusDocumentProvider>();
        services.AddSingleton<IFigureProfileProvider, FileFigureProfileProvider>();

        services.AddSingleton<IEmbeddingProvider>(serviceProvider =>
            serviceProvider.GetRequiredService<OllamaEmbeddingProvider>());

        services.AddSingleton<IVectorStore>(serviceProvider =>
            serviceProvider.GetRequiredService<QdrantVectorStore>());

        services.AddSingleton<IIndexRegistry, JsonIndexRegistry>();

        services.AddSingleton<IAnswerGenerator>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<AnswersOptions>>().Value;

            return options.Provider.Trim().ToLowerInvariant() switch
            {
                "ollama" => serviceProvider.GetRequiredService<OllamaAnswerGenerator>(),
                "yandex" => serviceProvider.GetRequiredService<YandexAiStudioAnswerGenerator>(),
                _ => throw new InvalidOperationException(
                    $"Unsupported answer provider: '{options.Provider}'. Supported values: ollama, yandex.")
            };
        });

        return services;
    }

    private static bool IsValidAnswersOptions(AnswersOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Provider))
            return false;

        return options.Provider.Trim().ToLowerInvariant() switch
        {
            "ollama" =>
                !string.IsNullOrWhiteSpace(options.Ollama.BaseUrl) &&
                !string.IsNullOrWhiteSpace(options.Ollama.Model) &&
                options.Ollama.NumPredict > 0,

            "yandex" =>
                !string.IsNullOrWhiteSpace(options.Yandex.BaseUrl) &&
                !string.IsNullOrWhiteSpace(options.Yandex.ApiKey) &&
                !string.IsNullOrWhiteSpace(options.Yandex.FolderId) &&
                !string.IsNullOrWhiteSpace(options.Yandex.Model),

            _ => false
        };
    }
}