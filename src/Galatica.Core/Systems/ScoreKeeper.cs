using Galatica.Core.Config;

namespace Galatica.Core.Systems;

/// <summary>Pontuação, recorde e concessão de naves extras (cada limite é concedido uma única vez).</summary>
public sealed class ScoreKeeper
{
    private readonly LivesConfig _lives;

    public ScoreKeeper(LivesConfig lives, int highScore)
    {
        _lives = lives;
        HighScore = Math.Max(0, highScore);
    }

    public int Score { get; private set; }
    public int HighScore { get; private set; }
    public int ExtraLivesAwarded { get; private set; }
    public bool NewHighScore { get; private set; }

    public int NextExtraLifeAt =>
        ExtraLivesAwarded >= _lives.MaxExtraLives ? int.MaxValue : _lives.ExtraLifeThreshold(ExtraLivesAwarded);

    /// <summary>Soma pontos e retorna quantas naves extras foram conquistadas nesta soma.</summary>
    public int Add(int points)
    {
        if (points <= 0) return 0;
        Score = (int)Math.Min(int.MaxValue, (long)Score + points);
        if (Score > HighScore)
        {
            HighScore = Score;
            NewHighScore = true;
        }

        int earned = 0;
        while (ExtraLivesAwarded < _lives.MaxExtraLives && Score >= _lives.ExtraLifeThreshold(ExtraLivesAwarded))
        {
            ExtraLivesAwarded++;
            earned++;
        }
        return earned;
    }
}
