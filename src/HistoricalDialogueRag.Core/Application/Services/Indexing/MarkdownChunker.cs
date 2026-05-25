using HistoricalDialogueRag.Core.Application.Abstractions.Indexing;
using HistoricalDialogueRag.Core.Domain.Corpus;

namespace HistoricalDialogueRag.Core.Application.Services.Indexing;

public sealed class MarkdownChunker : IChunker
{
    private const int MaxChunkChars = 1200;

    public IReadOnlyList<DocumentChunk> Chunk(SourceDocument document)
    {
        var body = NormalizeBody(document.Body);

        if (string.IsNullOrWhiteSpace(body))
            return [];

        var blocks = SplitIntoSafeBlocks(body);

        if (blocks.Count == 0)
            return [];

        var chunks = new List<DocumentChunk>();
        var current = string.Empty;
        var chunkIndex = 0;

        foreach (var block in blocks)
        {
            if (string.IsNullOrWhiteSpace(block))
                continue;

            if (string.IsNullOrWhiteSpace(current))
            {
                current = block;
                continue;
            }

            var candidateLength = current.Length + 2 + block.Length;

            if (candidateLength <= MaxChunkChars)
            {
                current = $"{current}\n\n{block}";
                continue;
            }

            AddChunk(document, chunks, current, chunkIndex++);
            current = block;
        }

        if (!string.IsNullOrWhiteSpace(current))
            AddChunk(document, chunks, current, chunkIndex);

        return chunks;
    }

    private static string NormalizeBody(string body)
    {
        return body
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Trim();
    }

    private static IReadOnlyList<string> SplitIntoSafeBlocks(string body)
    {
        var paragraphs = body
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(paragraph => !string.IsNullOrWhiteSpace(paragraph))
            .ToList();

        var blocks = new List<string>();

        foreach (var paragraph in paragraphs)
            blocks.AddRange(SplitOversizedParagraph(paragraph));

        return blocks;
    }

    private static IEnumerable<string> SplitOversizedParagraph(string paragraph)
    {
        var normalized = paragraph
            .Replace("\n", " ")
            .Trim();

        if (normalized.Length <= MaxChunkChars)
        {
            yield return normalized;
            yield break;
        }

        var sentences = SplitIntoSentences(normalized);
        var current = string.Empty;

        foreach (var sentence in sentences)
        {
            foreach (var part in SplitOversizedSentence(sentence))
            {
                if (string.IsNullOrWhiteSpace(current))
                {
                    current = part;
                    continue;
                }

                var candidateLength = current.Length + 1 + part.Length;

                if (candidateLength <= MaxChunkChars)
                {
                    current = $"{current} {part}";
                    continue;
                }

                yield return current;
                current = part;
            }
        }

        if (!string.IsNullOrWhiteSpace(current))
            yield return current;
    }

    private static IReadOnlyList<string> SplitIntoSentences(string text)
    {
        var sentences = new List<string>();
        var start = 0;

        for (var i = 0; i < text.Length; i++)
        {
            if (!IsSentenceTerminator(text[i]))
                continue;

            var length = i + 1 - start;
            var sentence = text.Substring(start, length).Trim();

            if (!string.IsNullOrWhiteSpace(sentence))
                sentences.Add(sentence);

            start = i + 1;
        }

        if (start < text.Length)
        {
            var tail = text[start..].Trim();

            if (!string.IsNullOrWhiteSpace(tail))
                sentences.Add(tail);
        }

        return sentences.Count == 0
            ? [text]
            : sentences;
    }

    private static bool IsSentenceTerminator(char value)
    {
        return value is '.' or '!' or '?' or ';' or ':' or '…';
    }

    private static IEnumerable<string> SplitOversizedSentence(string sentence)
    {
        if (sentence.Length <= MaxChunkChars)
        {
            yield return sentence;
            yield break;
        }

        var words = sentence.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var current = string.Empty;

        foreach (var word in words)
        {
            if (word.Length > MaxChunkChars)
            {
                if (!string.IsNullOrWhiteSpace(current))
                {
                    yield return current;
                    current = string.Empty;
                }

                foreach (var hardPart in SplitHard(word))
                    yield return hardPart;

                continue;
            }

            if (string.IsNullOrWhiteSpace(current))
            {
                current = word;
                continue;
            }

            var candidateLength = current.Length + 1 + word.Length;

            if (candidateLength <= MaxChunkChars)
            {
                current = $"{current} {word}";
                continue;
            }

            yield return current;
            current = word;
        }

        if (!string.IsNullOrWhiteSpace(current))
            yield return current;
    }

    private static IEnumerable<string> SplitHard(string text)
    {
        for (var start = 0; start < text.Length; start += MaxChunkChars)
        {
            var length = Math.Min(MaxChunkChars, text.Length - start);
            yield return text.Substring(start, length);
        }
    }

    private static void AddChunk(
        SourceDocument document,
        List<DocumentChunk> chunks,
        string text,
        int chunkIndex)
    {
        var normalized = text.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
            return;

        var chunkId = $"{document.Metadata.DocumentId}-chunk-{chunkIndex:D4}";

        chunks.Add(new DocumentChunk(
            chunkId,
            document.Metadata.FigureId,
            document.Metadata.DocumentId,
            chunkIndex,
            normalized,
            document.Metadata));
    }
}