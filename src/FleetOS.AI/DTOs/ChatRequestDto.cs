namespace FleetOS.AI.DTOs;

public sealed class ChatRequestDto
{
    public string Question { get; init; } = string.Empty;
    public string[] RecentQuestions { get; init; } = [];
}
