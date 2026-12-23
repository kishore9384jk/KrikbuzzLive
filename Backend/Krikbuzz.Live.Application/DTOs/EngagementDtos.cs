using System.ComponentModel.DataAnnotations;

namespace Krikbuzz.Live.Application.DTOs;

public class PredictionRequestDto
{
    [Range(1, int.MaxValue)] public int Innings { get; set; }
    [Range(1, 50)] public int Over { get; set; }
    [Required, RegularExpression(@"^(0-5|6-10|11\+)$")] public string Bucket { get; set; } = "";
}
public record PredictionResponseDto(long Id, string MatchId, int Innings, int Over, string Bucket, int Points, bool IsScored);
public record LeaderboardRow(Guid UserId, string Name, int Points, int Correct, int Total);
public record LeaderboardEntryDto(int Rank, string Name, int TotalPoints, int CorrectPredictions, int TotalPredictions);
public class ChatRequestDto { [Required, MaxLength(300)] public string Text { get; set; } = ""; }
public record ChatMessageDto(long Id, string MatchId, string UserName, string Text, DateTime CreatedAt);
public class AskRequestDto { [Required, StringLength(300, MinimumLength = 3)] public string Question { get; set; } = ""; }
public record AskResponseDto(string Answer);
