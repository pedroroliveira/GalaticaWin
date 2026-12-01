using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Platform;

/// <summary>
/// Janela redimensionável e tela cheia, preservando a proporção do campo vertical (224 x 288)
/// com faixas pretas (letterbox). Usa escala inteira quando ela aproveita bem a janela.
/// </summary>
internal sealed class DisplayManager
{
    public const int VirtualWidth = 224;
    public const int VirtualHeight = 288;

    private readonly GraphicsDeviceManager _gdm;
    private readonly GameWindow _window;
    private Point _windowedSize;
    private bool _applying;

    public DisplayManager(GraphicsDeviceManager gdm, GameWindow window)
    {
        _gdm = gdm;
        _window = window;
    }

    public Rectangle ViewportRect { get; private set; }
    public float Scale { get; private set; } = 1f;
    public Matrix Transform => Matrix.CreateScale(Scale, Scale, 1f);
    public bool IsFullscreen => _gdm.IsFullScreen;

    /// <summary>Configura o tamanho inicial da janela de acordo com a altura útil do monitor.</summary>
    public void Initialize(bool fullscreen)
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        int scale = Math.Clamp((mode.Height - 140) / VirtualHeight, 1, 5);
        _windowedSize = new Point(VirtualWidth * scale, VirtualHeight * scale);

        _gdm.HardwareModeSwitch = false; // tela cheia "sem bordas": troca rápida e segura
        _gdm.IsFullScreen = false;
        _gdm.PreferredBackBufferWidth = _windowedSize.X;
        _gdm.PreferredBackBufferHeight = _windowedSize.Y;
        _gdm.ApplyChanges();

        _window.AllowUserResizing = true;
        _window.ClientSizeChanged += OnClientSizeChanged;
        if (fullscreen) SetFullscreen(true);
    }

    private void OnClientSizeChanged(object? sender, EventArgs e)
    {
        if (_applying || _gdm.IsFullScreen) return;
        var bounds = _window.ClientBounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return; // minimizada
        _windowedSize = new Point(bounds.Width, bounds.Height);
        if (bounds.Width == _gdm.PreferredBackBufferWidth && bounds.Height == _gdm.PreferredBackBufferHeight) return;
        _applying = true;
        try
        {
            _gdm.PreferredBackBufferWidth = bounds.Width;
            _gdm.PreferredBackBufferHeight = bounds.Height;
            _gdm.ApplyChanges();
        }
        finally
        {
            _applying = false;
        }
    }

    public void ToggleFullscreen() => SetFullscreen(!_gdm.IsFullScreen);

    public void SetFullscreen(bool on)
    {
        if (on == _gdm.IsFullScreen) return;
        _applying = true;
        try
        {
            if (on)
            {
                var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                _gdm.PreferredBackBufferWidth = mode.Width;
                _gdm.PreferredBackBufferHeight = mode.Height;
                _gdm.IsFullScreen = true;
            }
            else
            {
                _gdm.IsFullScreen = false;
                _gdm.PreferredBackBufferWidth = Math.Max(VirtualWidth, _windowedSize.X);
                _gdm.PreferredBackBufferHeight = Math.Max(VirtualHeight, _windowedSize.Y);
            }
            _gdm.ApplyChanges();
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>Recalcula escala e área útil a partir do tamanho real do back buffer.</summary>
    public void Update(GraphicsDevice device)
    {
        var pp = device.PresentationParameters;
        int w = Math.Max(1, pp.BackBufferWidth), h = Math.Max(1, pp.BackBufferHeight);
        float scale = MathF.Min(w / (float)VirtualWidth, h / (float)VirtualHeight);
        float snapped = MathF.Floor(scale);
        if (snapped >= 1f && snapped / scale >= 0.88f) scale = snapped;
        int vw = Math.Max(1, (int)MathF.Round(VirtualWidth * scale));
        int vh = Math.Max(1, (int)MathF.Round(VirtualHeight * scale));
        ViewportRect = new Rectangle((w - vw) / 2, (h - vh) / 2, vw, vh);
        Scale = scale;
    }


    /// <summary>Limpa a tela inteira e restringe o desenho à área do campo de jogo.</summary>
    public void BeginFrame(GraphicsDevice device)
    {
        Update(device);
        var pp = device.PresentationParameters;
        device.Viewport = new Viewport(0, 0, pp.BackBufferWidth, pp.BackBufferHeight);
        device.Clear(Color.Black);
        device.Viewport = new Viewport(ViewportRect);
    }
}
