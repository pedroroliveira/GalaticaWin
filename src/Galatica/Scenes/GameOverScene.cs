using System.Globalization;
using Galatica.Audio;
using Galatica.Core.Session;
using Galatica.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Scenes;

/// <summary>Resultado final da partida e opção de jogar novamente.</summary>
internal sealed class GameOverScene : Scene
{
    private readonly int _score;
    private readonly int _highScore;
    private readonly bool _newRecord;
    private readonly int _stage;
    private readonly int _shots;
    private readonly int _hits;
    private readonly float _ratio;
    private readonly int _rescues;

    public GameOverScene(GalaticaGame game, GameSession session) : base(game)
    {
        _score = session.Score.Score;
        _highScore = session.Score.HighScore;
        _newRecord = session.Score.NewHighScore && _score > 0;
        _stage = session.Stage;
        _shots = session.Stats.ShotsFired;
        _hits = session.Stats.Hits;
        _ratio = session.Stats.HitRatio;
        _rescues = session.Stats.Rescues;
    }

    public override void Enter() => Game.Audio.StopLoops();

    public override void Update(float dt)
    {
        base.Update(dt);
        Game.Stars.Update(dt, 0.3f);
        var input = Game.Input;
        if (input.Restart || input.Confirm)
        {
            Game.Audio.Play(Sfx.MenuSelect);
            Game.StartNewGame();
        }
        else if (input.Back)
        {
            Game.ShowTitle();
        }
    }

    public override void Draw(SpriteBatch batch)
    {
        var font = Game.Font;
        Game.Stars.Draw(batch, Game.Atlas);
        Game.Hud.DrawTop(batch, _score, Math.Max(_highScore, Game.Settings.HighScore), _stage, blink1Up: false, Time);

        font.DrawShadowed(batch, "GAME OVER", new Vector2(112, 44), HudRenderer.Red, 2f, TextAlign.Center);
        if (_newRecord && (int)(Time * 3f) % 2 == 0)
            font.DrawShadowed(batch, "NEW HIGH SCORE!", new Vector2(112, 70), HudRenderer.Yellow, 1f, TextAlign.Center);

        float y = 92;
        Line(batch, ref y, "SCORE", _score.ToString(), HudRenderer.White);
        Line(batch, ref y, "HIGH SCORE", Math.Max(_highScore, Game.Settings.HighScore).ToString(), HudRenderer.White);
        Line(batch, ref y, "STAGE REACHED", _stage.ToString(), HudRenderer.Cyan);
        y += 6;
        Line(batch, ref y, "SHOTS FIRED", _shots.ToString(), HudRenderer.Yellow);
        Line(batch, ref y, "HITS", _hits.ToString(), HudRenderer.Yellow);
        Line(batch, ref y, "HIT RATIO", _ratio.ToString("0.0", CultureInfo.InvariantCulture) + " %", HudRenderer.Yellow);
        Line(batch, ref y, "SHIPS RESCUED", _rescues.ToString(), HudRenderer.Yellow);

        if ((int)(Time * 2.5f) % 2 == 0)
            font.DrawShadowed(batch, "R / ENTER  PLAY AGAIN", new Vector2(112, 222), HudRenderer.Yellow, 1f, TextAlign.Center);
        font.Draw(batch, "ESC  TITLE SCREEN", new Vector2(112, 236), HudRenderer.Gray, 1f, TextAlign.Center);
    }

    private void Line(SpriteBatch batch, ref float y, string label, string value, Color valueColor)
    {
        Game.Font.Draw(batch, label, new Vector2(30, y), HudRenderer.Gray);
        Game.Font.Draw(batch, value, new Vector2(194, y), valueColor, 1f, TextAlign.Right);
        y += 12;
    }
}
