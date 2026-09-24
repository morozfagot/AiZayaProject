using System.ComponentModel.DataAnnotations;

namespace AiZaya.Shared.Infrastructure.Qdrant;

public sealed class QdrantOptions
{
    [Required]
    public string Host { get; init; } = string.Empty;

    public int Port { get; init; } = 6334;

    public bool Https { get; init; }
}
