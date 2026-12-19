namespace BracketNight.Core.ReadModels;

public record LeaderboardRow(int Rank, int PlayerId, string GamerTag, int Rating, int MatchesPlayed, int Wins, int Losses);
