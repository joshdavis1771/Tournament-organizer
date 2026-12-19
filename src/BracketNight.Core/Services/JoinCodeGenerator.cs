using System.Security.Cryptography;
namespace BracketNight.Core.Services;
public static class JoinCodeGenerator
{
  public const int Length = 6;
  // No 0/0 1/I/L, so codes are easy tp read out loud
  public const string AllowedCharacters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
  public static string Generate() =>
    RandomNumberGenerator.GetString(AllowedCharacters, Length);
}