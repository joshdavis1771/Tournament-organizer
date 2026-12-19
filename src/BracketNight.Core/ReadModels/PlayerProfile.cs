namespace BracketNight.Core.ReadModels;

// Everything shown on a player's profile page, gathered in one read-only query
public record PlayerProfile(
  int Id,
  string GamerTag,
  IReadOnlyList<PlayerGameRating> Ratings,
  int TournamentsPlayed,
  int TournamentsWon,
  int MatchesWon,
  int MatchesLost,
  IReadOnlyList<RecentMatch> RecentMatches);

public record PlayerGameRating(int GameId, string GameName, int Rating, int MatchesPlayed, int Wins, int Losses);

public record RecentMatch(
  int MatchId,
  int TournamentId,
  string TournamentName,
  string GameName,
  int Round,
  int OpponentPlayerId,
  string OpponentGamerTag,
  int ScoreFor,
  int ScoreAgainst,
  bool Won,
  int? RatingChange,
  DateTime FinishedAt);
