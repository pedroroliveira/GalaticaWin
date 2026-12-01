using Galatica.Audio;
using Galatica.Core.Config;
using Galatica.Core.Entities;
using Galatica.Core.Session;
using Galatica.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
#if DEBUG
using Microsoft.Xna.Framework.Input;
#endif

namespace Galatica.Scenes;

/// <summary>Partida em andamento, com pausa manual e automática (perda de foco).</summary>
internal sealed class PlayScene : Scene
{
    private readonly GameSession _session;
    private bool _paused;
#if DEBUG
    private string? _debugMessage;
    private float _debugMessageTimer;
#endif

    public PlayScene(GalaticaGame game) : base(game)
    {
        _session = new GameSession(GameConfig.Default, game.Settings.HighScore);
    }

    public GameSession Session => _session;
    public bool IsPaused => _paused;

    public override void Enter() => Game.Audio.StopLoops(); // o som de início da fase chega como evento no 1º quadro

    public override void Leave() => Game.Audio.StopLoops();

    public override void Update(float dt)
    {
        base.Update(dt);
        var input = Game.Input;

        if (_paused)
        {
            if (input.Pause || input.Confirm)
            {
                _paused = false;
                Game.Audio.Play(Sfx.Pause);
                if (_session.Beam is not null) Game.Audio.SetBeamLoop(true);
            }
            return; // tempo congelado: nenhuma simulação durante a pausa
        }

        if (input.Pause && _session.Phase != SessionPhase.GameOver)
        {
            SetPaused();
            Game.Audio.Play(Sfx.Pause);
            return;
        }

#if DEBUG
        HandleDebugKeys(dt);
#endif

        _session.Update(dt, input.ToPlayerInput());
        Game.Audio.HandleEvents(_session.Events);
        Game.Stars.Update(dt, _session.StarSpeed);

        if (_session.Phase == SessionPhase.GameOver && (input.Restart || input.Confirm))
        {
            Game.RecordHighScore(_session.Score.Score);
            Game.StartNewGame();
            return;
        }

        if (_session.IsFinished)
        {
            Game.RecordHighScore(_session.Score.Score);
            Game.ChangeScene(new GameOverScene(Game, _session));
        }
    }

    public override void OnFocusLost()
    {
        if (!_paused && _session.Phase != SessionPhase.GameOver) SetPaused();
    }

    private void SetPaused()
    {
        _paused = true;
        Game.Audio.StopLoops();
    }

    public override void Draw(SpriteBatch batch)
    {
        var hud = Game.Hud;
        Game.Stars.Draw(batch, Game.Atlas);
        Game.World.Draw(batch, _session, _session.Time);

        hud.DrawTop(batch, _session.Score.Score, _session.Score.HighScore, _session.Stage, blink1Up: !_paused, Time);
        hud.DrawBottom(batch, _session.Player.Reserve, _session.Stage, Game.Audio.Muted);
        hud.DrawBanner(batch, _session.Banner.Lines, Time);

#if DEBUG
        DrawDebugOverlay(batch);
#endif

        if (_paused) DrawPause(batch);
    }

    private void DrawPause(SpriteBatch batch)
    {
        var font = Game.Font;
        Game.Hud.Fill(batch, new Rectangle(0, 0, 224, 288), new Color(0, 0, 0, 170));
        font.DrawShadowed(batch, "PAUSED", new Vector2(112, 96), HudRenderer.Yellow, 2f, TextAlign.Center);
        font.Draw(batch, "P / ESC / ENTER  CONTINUE", new Vector2(112, 130), HudRenderer.White, 1f, TextAlign.Center);
        font.Draw(batch, Game.Audio.Muted ? "M  SOUND ON" : "M  SOUND OFF", new Vector2(112, 142), HudRenderer.White, 1f, TextAlign.Center);
        font.Draw(batch, "F11  FULL SCREEN", new Vector2(112, 154), HudRenderer.White, 1f, TextAlign.Center);
        if (!Game.Audio.Available)
            font.Draw(batch, "NO AUDIO DEVICE - SILENT MODE", new Vector2(112, 166), HudRenderer.Red, 1f, TextAlign.Center);
#if DEBUG
        font.Draw(batch, "DEBUG KEYS", new Vector2(112, 180), HudRenderer.Magenta, 1f, TextAlign.Center);
        font.Draw(batch, "F1 CHALLENGE STAGE", new Vector2(40, 192), HudRenderer.Gray);
        font.Draw(batch, "F2 FORCE CAPTURE", new Vector2(40, 202), HudRenderer.Gray);
        font.Draw(batch, "F3 RESCUE (DIVE / DESTROY)", new Vector2(40, 212), HudRenderer.Gray);
        font.Draw(batch, "F4 SKIP STAGE", new Vector2(40, 222), HudRenderer.Gray);
        font.Draw(batch, "F5 INVINCIBLE", new Vector2(40, 232), HudRenderer.Gray);
        font.Draw(batch, "F6 FILL FORMATION", new Vector2(40, 242), HudRenderer.Gray);
#endif
    }

#if DEBUG
    private void HandleDebugKeys(float dt)
    {
        var input = Game.Input;
        if (_debugMessageTimer > 0f) _debugMessageTimer -= dt;

        if (input.WasPressed(Keys.F1)) { _session.DebugJumpToChallenge(); ShowDebug("JUMP TO CHALLENGE"); }
        if (input.WasPressed(Keys.F2)) ShowDebug(_session.DebugForceCapture() ? "CAPTURE DIVE" : "CAPTURE NOT POSSIBLE");
        if (input.WasPressed(Keys.F3)) ShowDebug(_session.DebugRescueStep());
        if (input.WasPressed(Keys.F4)) { _session.DebugSkipStage(); ShowDebug("SKIP STAGE"); }
        if (input.WasPressed(Keys.F5)) { _session.Invincible = !_session.Invincible; ShowDebug(_session.Invincible ? "INVINCIBLE ON" : "INVINCIBLE OFF"); }
        if (input.WasPressed(Keys.F6)) { _session.DebugFillFormation(); ShowDebug("FORMATION FILLED"); }
    }

    private void ShowDebug(string message)
    {
        _debugMessage = message;
        _debugMessageTimer = 1.6f;
    }

    private void DrawDebugOverlay(SpriteBatch batch)
    {
        var font = Game.Font;
        string flags = $"DBG {Game.Fps:0}FPS" + (_session.Invincible ? " INV" : "") + (Game.Audio.Available ? "" : " NOAUDIO");
        font.Draw(batch, flags, new Vector2(112, 19), HudRenderer.Magenta * 0.8f, 1f, TextAlign.Center);
        if (_debugMessageTimer > 0f && _debugMessage is not null)
            font.DrawShadowed(batch, _debugMessage, new Vector2(112, 236), HudRenderer.Magenta, 1f, TextAlign.Center);
    }
#endif
}
