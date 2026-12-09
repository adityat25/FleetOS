namespace FleetOS.AI.DTOs;

public sealed class ChatRequestDto
{
    [System.ComponentModel.DataAnnotations.StringLength(2000)]
    public string Question { get; init; } = string.Empty;
    public string[] RecentQuestions { get; init; } = [];
    public string? ContextToken { get; init; }
}
