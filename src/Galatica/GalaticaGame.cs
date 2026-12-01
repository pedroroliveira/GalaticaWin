using Galatica.Audio;
using Galatica.Core.Persistence;
using Galatica.Graphics;
using Galatica.Platform;
using Galatica.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica;

/// <summary>
/// Inicialização do aplicativo e da janela, laço principal (60 Hz fixo), troca de cenas,
/// teclas globais (tela cheia, áudio) e persistência das preferências.
/// </summary>
public sealed class GalaticaGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _batch;
    private Scene? _scene;
    private Scene? _nextScene;

    public GalaticaGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            SynchronizeWithVerticalRetrace = true,
            PreferMultiSampling = false,
            GraphicsProfile = GraphicsProfile.Reach,
        };
        Window.Title = "Galatica";
        IsMouseVisible = true;

        // Passo fixo de 60 Hz; intervalos anormais (arrastar janela, depurador) são limitados.
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
        MaxElapsedTime = TimeSpan.FromMilliseconds(100);

        Store = new SettingsStore();
        Settings = Store.Load();
        Display = new DisplayManager(_graphics, Window);
        Deactivated += (_, _) => OnFocusLost();
    }

    internal SettingsStore Store { get; }
    internal GameSettings Settings { get; }
    internal DisplayManager Display { get; }
    internal InputManager Input { get; } = new();
    internal AudioManager Audio { get; } = new();
    internal SpriteAtlas Atlas { get; private set; } = null!;
    internal PixelFont Font { get; private set; } = null!;
    internal WorldRenderer World { get; private set; } = null!;
    internal HudRenderer Hud { get; private set; } = null!;
    internal Starfield Stars { get; private set; } = null!;

    protected override void Initialize()
    {
        Display.Initialize(Settings.Fullscreen);
        IsMouseVisible = !Display.IsFullscreen;
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        Atlas = SpriteAtlas.Create(GraphicsDevice);
        Font = new PixelFont(Atlas);
        World = new WorldRenderer(Atlas, Font);
        Hud = new HudRenderer(Atlas, Font);
        Stars = new Starfield(72, DisplayManager.VirtualWidth, DisplayManager.VirtualHeight);
        Audio.Initialize(Settings.Muted, Settings.Volume);
        _scene = new TitleScene(this);
        _scene.Enter();
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (!float.IsFinite(dt) || dt < 0f) dt = 0f;
        dt = MathF.Min(dt, 0.1f);

        Input.Update(IsActive);
        HandleGlobalKeys();
        Audio.Update(dt);
        _scene?.Update(dt);

        if (_nextScene is not null)
        {
            _scene?.Leave();
            _scene = _nextScene;
            _nextScene = null;
            _scene.Enter();
        }
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        Display.BeginFrame(GraphicsDevice);
        if (_batch is not null && _scene is not null)
        {
            _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Display.Transform);
            _scene.Draw(_batch);
            _batch.End();
        }
        if (_screenshotRequested)
        {
            _screenshotRequested = false;
            LastScreenshot = Screenshot.Capture(GraphicsDevice);
        }

        _fpsFrames++;
        _fpsTimer += gameTime.ElapsedGameTime.TotalSeconds;
        if (_fpsTimer >= 1.0)
        {
            Fps = (float)(_fpsFrames / _fpsTimer);
            _fpsFrames = 0;
            _fpsTimer = 0;
        }
        base.Draw(gameTime);
    }

    private int _fpsFrames;
    private double _fpsTimer;

    /// <summary>Quadros desenhados por segundo (exibido no overlay das builds Debug).</summary>
    internal float Fps { get; private set; }

    private bool _screenshotRequested;

    /// <summary>Caminho da última captura de tela (F12), se houver.</summary>
    internal string? LastScreenshot { get; private set; }

    private void HandleGlobalKeys()
    {
        if (Input.Screenshot) _screenshotRequested = true;
        if (Input.Fullscreen)
        {
            Display.ToggleFullscreen();
            IsMouseVisible = !Display.IsFullscreen;
            Settings.Fullscreen = Display.IsFullscreen;
            SaveSettings();
        }
        if (Input.Mute)
        {
            Audio.Muted = !Audio.Muted;
            Settings.Muted = Audio.Muted;
            SaveSettings();
            if (!Audio.Muted) Audio.Play(Sfx.MenuSelect);
        }
    }

    private void OnFocusLost()
    {
        Input.Clear();
        _scene?.OnFocusLost();
    }

    internal void ChangeScene(Scene scene) => _nextScene = scene;

    internal void StartNewGame() => ChangeScene(new PlayScene(this));

    internal void ShowTitle() => ChangeScene(new TitleScene(this));

    internal void RecordHighScore(int score)
    {
        if (score <= Settings.HighScore) return;
        Settings.HighScore = score;
        SaveSettings();
    }

    internal void SaveSettings() => Store.Save(Settings);

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        if (_scene is PlayScene play) RecordHighScore(play.Session.Score.Score);
        SaveSettings();
        Audio.Dispose();
        base.OnExiting(sender, args);
    }

    protected override void UnloadContent()
    {
        Atlas?.Dispose();
        _batch?.Dispose();
        base.UnloadContent();
    }
}
