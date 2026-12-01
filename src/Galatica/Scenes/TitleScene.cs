using Galatica.Audio;
using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Scenes;

/// <summary>Tela inicial: logotipo, tabela de pontos, controles e "PRESS ENTER".</summary>
internal sealed class TitleScene : Scene
{
    private readonly ScoreTable _score = GameConfig.Default.Score;
    private readonly LivesConfig _lives = GameConfig.Default.Lives;

    public TitleScene(GalaticaGame game) : base(game) { }

    public override void Enter() => Game.Audio.StopLoops();

    public override void Update(float dt)
    {
        base.Update(dt);
        Game.Stars.Update(dt, 1f);
        var input = Game.Input;
        if (input.Confirm)
        {
            Game.Audio.Play(Sfx.MenuSelect);
            Game.StartNewGame();
        }
        else if (input.Back)
        {
            Game.Exit();
        }
    }

    public override void Draw(SpriteBatch batch)
    {
        var font = Game.Font;
        var atlas = Game.Atlas;
        Game.Stars.Draw(batch, atlas);
        Game.Hud.DrawTop(batch, 0, Game.Settings.HighScore, 0, blink1Up: false, Time);

        // Logotipo com leve flutuação.
        var logo = atlas["logo"];
        float bob = MathF.Round(MathF.Sin(Time * 2f) * 1.5f);
        batch.Draw(atlas.Texture, new Vector2(112 - logo.Width * 2, 28 + bob), logo, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0f);
        font.Draw(batch, "ARCADE SPACE SHOOTER", new Vector2(112, 70), HudRenderer.Cyan, 1f, TextAlign.Center);

        // Tabela de pontos.
        font.Draw(batch, "FORMATION", new Vector2(126, 84), HudRenderer.Gray, 1f, TextAlign.Center);
        font.Draw(batch, "ATTACK", new Vector2(186, 84), HudRenderer.Gray, 1f, TextAlign.Center);
        int frame = (int)(Time * 2.2f) % 2;
        Row(batch, WorldRenderer.EnemySpriteName(EnemyKind.Bee, false, frame), 98, _score.BeeInFormation.ToString(), _score.BeeAttacking.ToString(), 0f);
        Row(batch, WorldRenderer.EnemySpriteName(EnemyKind.Butterfly, false, frame), 115, _score.ButterflyInFormation.ToString(), _score.ButterflyAttacking.ToString(), 0f);
        Row(batch, WorldRenderer.EnemySpriteName(EnemyKind.Commander, (int)(Time / 1.5f) % 2 == 1, frame), 133,
            _score.CommanderInFormation.ToString(), $"{_score.CommanderAttacking[0]}-{_score.CommanderAttacking[^1]}", 0f);
        Row(batch, "fighter_captured", 151, _score.CapturedFighter.ToString(), _score.CapturedFighter.ToString(), MathF.PI);

        // Controles.
        font.Draw(batch, "CONTROLS", new Vector2(112, 166), HudRenderer.Cyan, 1f, TextAlign.Center);
        ControlLine(batch, 178, "ARROWS / A D", "MOVE");
        ControlLine(batch, 188, "SPACE", "FIRE");
        ControlLine(batch, 198, "P / ESC", "PAUSE");
        ControlLine(batch, 208, "M", "SOUND ON/OFF");
        ControlLine(batch, 218, "F11", "FULL SCREEN");

        if ((int)(Time * 2.5f) % 2 == 0)
            font.DrawShadowed(batch, "PRESS ENTER TO START", new Vector2(112, 236), HudRenderer.Yellow, 1f, TextAlign.Center);

        string bonus = $"BONUS SHIP {_lives.ExtraLifeThreshold(0)} {_lives.ExtraLifeThreshold(1)} +{_lives.ExtraLifeRepeatEvery}";
        font.Draw(batch, bonus, new Vector2(112, 252), HudRenderer.White, 1f, TextAlign.Center);
        font.Draw(batch, "ESC  QUIT", new Vector2(112, 264), HudRenderer.Gray, 1f, TextAlign.Center);
#if DEBUG
        font.Draw(batch, "DEBUG BUILD", new Vector2(112, 278), HudRenderer.Magenta, 1f, TextAlign.Center);
#endif
        if (Game.Audio.Muted)
            batch.Draw(atlas.Texture, new Vector2(4, 278), atlas["speaker_muted"], HudRenderer.Gray);
    }

    private void Row(SpriteBatch batch, string sprite, float y, string formation, string attack, float rotation)
    {
        Game.World.DrawCentered(batch, sprite, new Vector2(56, y), rotation, Color.White);
        Game.Font.Draw(batch, formation, new Vector2(126, y - 3), HudRenderer.White, 1f, TextAlign.Center);
        Game.Font.Draw(batch, attack, new Vector2(186, y - 3), HudRenderer.Yellow, 1f, TextAlign.Center);
    }

    private void ControlLine(SpriteBatch batch, float y, string keys, string action)
    {
        Game.Font.Draw(batch, keys, new Vector2(108, y), HudRenderer.White, 1f, TextAlign.Right);
        Game.Font.Draw(batch, action, new Vector2(118, y), HudRenderer.Gray, 1f, TextAlign.Left);
    }
}
