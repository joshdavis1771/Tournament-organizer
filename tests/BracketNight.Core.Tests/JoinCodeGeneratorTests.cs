using BracketNight.Core.Services;

namespace BracketNight.Core.Tests;

public class JoinCodeGeneratorTests
{
  [Fact]
  public void Generate_ReturnsSixCharacters()
  {
    var code = JoinCodeGenerator.Generate();

    Assert.Equal(6, code.Length);
  }

  [Fact]
  public void Generate_OnlyUsesAllowedCharacters()
  {
    for (var i = 0; i < 500; i++)
    {
      var code = JoinCodeGenerator.Generate();

      foreach (var c in code)
      {
        Assert.Contains(c.ToString(), JoinCodeGenerator.AllowedCharacters);
      }
    }
  }
}
