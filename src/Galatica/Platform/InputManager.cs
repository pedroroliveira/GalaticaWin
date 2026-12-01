using Galatica.Core.Session;
using Microsoft.Xna.Framework.Input;

namespace Galatica.Platform;

/// <summary>
/// Teclado por amostragem de estado a cada quadro (movimento contínuo, sem depender da repetição
/// automática do sistema). Ao perder o foco, limpa tudo; ao recuperar, ignora teclas que já estavam
/// pressionadas até serem soltas (evita teclas "presas").
/// </summary>
internal sealed class InputManager
{
    private KeyboardState _current;
    private KeyboardState _previous;
    private readonly HashSet<Keys> _blocked = new();
    private bool _wasActive = true;

    public void Update(bool isActive)
    {
        if (!isActive)
        {
            Clear();
            _wasActive = false;
            return;
        }

        var state = Keyboard.GetState();
        if (!_wasActive)
        {
            _wasActive = true;
            _blocked.Clear();
            foreach (var k in state.GetPressedKeys()) _blocked.Add(k);
        }
        if (_blocked.Count > 0) _blocked.RemoveWhere(k => state.IsKeyUp(k));

        _previous = _current;
        _current = state;
    }

    public void Clear()
    {
        _current = default;
        _previous = default;
        _blocked.Clear();
    }

    public bool IsDown(Keys key) => _current.IsKeyDown(key) && !_blocked.Contains(key);

    public bool WasPressed(Keys key) => IsDown(key) && !_previous.IsKeyDown(key);

    private bool AltDown => IsDown(Keys.LeftAlt) || IsDown(Keys.RightAlt);

    public bool Left => IsDown(Keys.Left) || IsDown(Keys.A);
    public bool Right => IsDown(Keys.Right) || IsDown(Keys.D);
    public bool FireHeld => IsDown(Keys.Space);
    public bool FirePressed => WasPressed(Keys.Space);
    public bool Confirm => !AltDown && (WasPressed(Keys.Enter));
    public bool Pause => WasPressed(Keys.P) || WasPressed(Keys.Escape);
    public bool Back => WasPressed(Keys.Escape);
    public bool Restart => WasPressed(Keys.R);
    public bool Mute => WasPressed(Keys.M);
    public bool Fullscreen => WasPressed(Keys.F11) || (AltDown && WasPressed(Keys.Enter));
    public bool Screenshot => WasPressed(Keys.F12);

    public PlayerInput ToPlayerInput()
    {
        bool left = Left, right = Right;
        if (left && right) left = right = false;
        return new PlayerInput(left, right, FireHeld, FirePressed);
    }
}
