using System.Text.RegularExpressions;
using AiZaya.Modules.SessionHistory.Domain.Chunks.Events;
using AiZaya.Modules.SessionHistory.Domain.Messages;
using AiZaya.Modules.SessionHistory.Domain.Sessions;
using AiZaya.Shared.Domain.Abstractions;
using AiZaya.Shared.Domain.Results;

namespace AiZaya.Modules.SessionHistory.Domain.Chunks;

/// <summary>
/// Chunk — фрагмент сообщения для векторного поиска.
/// Хранит ТОЛЬКО текст фрагмента (Content) + метаданные. Immutable после создания.
/// Вектор эмбеддинга НЕ хранится: он transient, передаётся напрямую в Qdrant-хранилище
/// вместе с метаданными из чанка (не поле агрегата).
/// </summary>
/// <remarks>
/// Фильтрация шума — инвариант агрегата. Паттерны живут здесь как private static
/// и подбираются в <see cref="Create"/> в зависимости от <see cref="ChunkRole"/>.
/// Никаких доменных сервисов.
/// Размерность при создании НЕ задаётся: чанк хранит СПИСОК размерностей
/// (<see cref="IndexedDimensions"/>), в которых он проиндексирован (как сообщение).
/// Список пополняется при индексации чанка (<see cref="AddIndexedDimension"/>).
/// </remarks>
public sealed partial class Chunk : AggregateRoot<ChunkId>
{
    public SessionId SessionId { get; private set; } = null!;
    public Source Source { get; private set; } = null!;
    public MessageId MessageId { get; private set; } = null!;
    public ChunkIndex ChunkIndex { get; private set; } = null!;
    public Content Content { get; private set; } = null!;
    public ChunkRole Role { get; private set; }
    public IReadOnlyList<Dimension> IndexedDimensions { get; private set; } = [];
    public IndexingState IndexingState { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Chunk()
    {
    }

    public static Result<Chunk> Create(
        SessionId sessionId,
        Source source,
        MessageId messageId,
        ChunkIndex chunkIndex,
        Content content,
        ChunkRole role)
    {
        var rule = Rule.CreateBuilder()
            .ErrorIf(nameof(SessionId), sessionId is null || string.IsNullOrWhiteSpace(sessionId.Value), "SessionId не может быть пустым")
            .ErrorIf(nameof(Source), source is null || string.IsNullOrWhiteSpace(source.Value), "Source должен быть валидным")
            .ErrorIf(nameof(MessageId), messageId is null || string.IsNullOrWhiteSpace(messageId.Value), "MessageId не может быть пустым")
            .ErrorIf(nameof(ChunkIndex), chunkIndex is null, "ChunkIndex должен быть указан")
            .ErrorIf(nameof(Content), content is null || string.IsNullOrWhiteSpace(content.Value), "Content не может быть пустым")
            .ErrorIf(nameof(ChunkRole), !Enum.IsDefined(typeof(ChunkRole), (int)role), "ChunkRole должен быть валидным")
            .ErrorIf(nameof(Chunk), IsNoise(content!.Value), "Content является шумом и не может быть проиндексирован")
            .Build();

        if (rule.IsFailure)
        {
            return rule.Error;
        }

        var chunk = new Chunk
        {
            Id = ChunkId.Create(sessionId!, chunkIndex!)!.Value!,
            SessionId = sessionId!,
            Source = source!,
            MessageId = messageId!,
            ChunkIndex = chunkIndex!,
            Content = content!,
            Role = role,
            IndexedDimensions = [],
            IndexingState = IndexingState.Pending,
            CreatedAt = DateTime.UtcNow
        };

        chunk.Raise(new ChunkCreatedDomainEvent(
            chunk.SessionId.Value,
            chunk.ChunkIndex.Value,
            chunk.Source.Value,
            chunk.MessageId.Value,
            ComputeTextHash(chunk.Content.Value),
            (int)chunk.Role,
            chunk.CreatedAt));

        return chunk;
    }

    /// <summary>
    /// Устанавливает чанк в состояние индексации. Вызывается при создании чанка
    /// и при запуске повторной индексации через StartIndexing.
    /// Возвращает ошибку, если чанк уже индексируется.
    /// </summary>
    public Result MarkIndexing()
    {
        if (IndexingState == IndexingState.Indexing)
        {
            return ChunkErrors.AlreadyIndexing(Id);
        }

        IndexingState = IndexingState.Indexing;
        return Result.Success();
    }

    /// <summary>
    /// Регистрирует успешную индексацию чанка в размерности:
    /// пополняет <see cref="IndexedDimensions"/> и публикует <see cref="ChunkIndexedDomainEvent"/>.
    /// Повторная индексация той же размерности — ошибочный сценарий (как в Message).
    /// </summary>
    public Result MarkIndexed(Dimension dimension)
    {
        if (dimension is null)
        {
            return ChunkErrors.InvalidDimension;
        }

        if (IndexedDimensions.Contains(dimension))
        {
            return ChunkErrors.AlreadyIndexed(Id, dimension);
        }

        var updated = IndexedDimensions.Append(dimension).ToArray();
        IndexedDimensions = updated;
        IndexingState = IndexingState.Indexed;

        Raise(new ChunkIndexedDomainEvent(
            Id.SessionId.Value,
            Id.ChunkIndex.Value,
            MessageId.Value,
            dimension.Value,
            DateTime.UtcNow));

        return Result.Success();
    }

    /// <summary>
    /// Очистка индекса чанка в размерности: сбрасывает список размерностей,
    /// статус в Pending и публикует <see cref="IndexClearedDomainEvent"/>.
    /// Количество удалённых чанков указывается только в событии сообщения
    /// (<see cref="MessageIndexClearedDomainEvent"/>).
    /// </summary>
    public void ClearIndexedDimension(Dimension dimension)
    {
        IndexedDimensions = IndexedDimensions.Where(d => d != dimension).ToArray();
        IndexingState = IndexingState.Pending;

        Raise(new IndexClearedDomainEvent(
            Id.SessionId.Value,
            dimension.Value,
            DateTime.UtcNow));
    }

    public void MarkError() => IndexingState = IndexingState.Error;

    private static string ComputeTextHash(string text)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes);
    }

    /// <summary>
    /// Проверяет, является ли контент шумом (невалидным для индексации).
    /// Подбор паттернов зависит от роли чанка. Перенесено из morozcode isRrrNoiseChunk.
    /// </summary>
    private static bool IsNoise(string content)
    {
        var trimmed = content.Trim();

        // Короткие фрагменты — вероятно обрывки системного boilerplate.
        if (trimmed.Length < 5)
        {
            return true;
        }

        // Слишком длинные JSON/JSONL-логи (raw logs).
        if (trimmed.Length > 2000 && (trimmed.StartsWith('{') || trimmed.StartsWith('[')))
        {
            return true;
        }

        // Листинг каталога (tool output команды dir/list_files) — невалидный шум.
        if (LooksLikeDirectoryListing(trimmed))
        {
            return true;
        }

        return CommonPatterns.Any(pattern => pattern.IsMatch(trimmed)); // надо теперь еще выяснять че еще за тул аутпут паттерны у нас и нахрена они были нужны. есть определенная дыра которую надо продумать - сообщение может быть тул кол или тул резалт, но при этом должна быть некая информация о таких сообщениях для векторного поиска, но важная. чанковать я так предполагаю нечего в таких сообщениях, ибо они емкие но мапить их на чанки все равно надо так как вектора в чанках хранятся. вот действительно ли есть какие-то фильтры для тул юз и тул резалт чанков? коли так нужно в чанк еще тип чанка добавлять тогда. просто для меня это странно, а че там фильтровать вообще э я тут тебе комментарий вообще-то написал
    } 

    /// <summary>
    /// Паттерны листинга каталога (H90): строки вида "Directory of C:\..." либо
    /// перечисление директорий/файлов с пробелами (list_files вывод).
    /// </summary>
    private static bool LooksLikeDirectoryListing(string text)
    {
        return DirectoryListingPattern.IsMatch(text) || text.StartsWith("Directory of ");
    }

    /// <summary>
    /// Общие паттерны шума: system prompt boilerplate, environment_details, reminders,
    /// WS-search фрагменты, Preview, [Code Fragment N], служебные фразы ассистента.
    /// </summary>
    private static readonly IReadOnlyList<Regex> CommonPatterns =
    [
        new Regex(@"<system_prompt>[\s\S]*?</system_prompt>"),
        new Regex(@"<environment_details>[\s\S]*?</environment_details>"),
        new Regex(@"<slug>|</slug>|<name>|</name>|<model>|</model>"),
        new Regex(@"^={3,}$", RegexOptions.Multiline),
        new Regex(@"^MARKDOWN RULES$", RegexOptions.Multiline),
        new Regex(@"^ALL responses MUST show", RegexOptions.Multiline),
        new Regex(@"^You are STRICTLY FORBIDDEN", RegexOptions.Multiline),
        new Regex(@"^You should NOT be conversational", RegexOptions.Multiline),
        new Regex(@"^NEVER end attempt_completion", RegexOptions.Multiline),
        new Regex(@"^When presented with images", RegexOptions.Multiline),
        new Regex(@"^# Current Mode$", RegexOptions.Multiline),
        new Regex(@"^REMINDERS$", RegexOptions.Multiline),
        new Regex(@"^Below is your current list of reminders", RegexOptions.Multiline),
        new Regex(@"^VSCode Visible Files$", RegexOptions.Multiline),
        new Regex(@"^## (Current Working Directory|Environment Details|Current Time|Current Cost|Current Mode|Current Workspace Directory|File Context:|System-reminder|Mandatory Skill Check|Linked File Handling|Internal Verification|Context Notes|Available Skills|Capabilities|Modes|Rules|Next Steps)$", RegexOptions.Multiline),
        new Regex(@"^TOOL USE$", RegexOptions.Multiline),
        new Regex(@"^You have access to a set of tools", RegexOptions.Multiline),
        new Regex(@"^# Tool Use Guidelines$", RegexOptions.Multiline),
        new Regex(@"^(WS search|Workspace search|Search results?)\s*:"),
        new Regex(@"^File path: .+\n?Score: [0-9.]+$", RegexOptions.Multiline),
        new Regex(@"^Score: [0-9.]+$", RegexOptions.Multiline),
        new Regex(@"^Code Chunk: "),
        new Regex(@"^Task was interrupted before this tool call", RegexOptions.Multiline),
        new Regex(@"^Request to switch to a different mode$", RegexOptions.Multiline),
        new Regex(@"^Found \d+ results\.$", RegexOptions.Multiline),
        new Regex(@"^File: .+\nIMPORTANT: File content truncated", RegexOptions.Multiline),
        new Regex(@"^Error: ", RegexOptions.Multiline),
        new Regex(@"^Теперь у меня есть полный ответ", RegexOptions.Multiline),
        new Regex(@"^Ключевые данные:", RegexOptions.Multiline),
        new Regex(@"^Отвечаю на все вопросы", RegexOptions.Multiline),
        new Regex(@"^Итог для Code", RegexOptions.Multiline)
    ];

    /// <summary>
    /// Паттерны шума для tool_output: JSON статусы denied/approved/error, path/operation,
    /// read_file вывод с номерами строк, Preview, Directory of, [Code Fragment N], docker build.
    /// </summary>
    private static readonly IReadOnlyList<Regex> ToolOutputPatterns =
    [
        new Regex(@"^\{[^{}]*""status"":""(?:denied|approved|error)""", RegexOptions.Multiline),
        new Regex(@"^\{[^{}]*""path"":", RegexOptions.Multiline),
        new Regex(@"^\{[^{}]*""operation"":", RegexOptions.Multiline),
        new Regex(@"^File: .+\n\s*\d+\s*\| ", RegexOptions.Multiline),
        new Regex(@"^Preview:"),
        new Regex(@"^Directory of "),
        new Regex(@"^\[Code Fragment \d+\]", RegexOptions.Multiline),
        new Regex(@"^#\d+ \[build", RegexOptions.Multiline)
    ];

    private static readonly Regex DirectoryListingPattern = new(
        @"^(\s*(Directory|Directory Listing|Listing of)\s)|^(\s*[^\s]+\s+[-+]?\s*\d{1,3}%?\s+[A-Za-z0-9_.\-/\\]+$)",
        RegexOptions.Multiline);

    private IEnumerable<object> GetComparisonValues() => [Id];
}

public partial class Chunk : IEquatable<Chunk>
{
    public bool Equals(Chunk? other)
    {
        if (other is null) return false;
        return GetComparisonValues().SequenceEqual(other.GetComparisonValues());
    }

    public override bool Equals(object? obj) => obj is Chunk other && Equals(other);

    public override int GetHashCode() => Id.GetHashCode();

    public static bool operator ==(Chunk? left, Chunk? right)
    {
        if (left is null) return right is null;
        return left.Equals(right);
    }

    public static bool operator !=(Chunk? left, Chunk? right) => !(left == right);
}
