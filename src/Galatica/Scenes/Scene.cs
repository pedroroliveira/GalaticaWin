using Microsoft.Xna.Framework.Graphics;

namespace Galatica.Scenes;

/// <summary>Uma tela do aplicativo (título, partida, game over).</summary>
internal abstract class Scene
{
    protected Scene(GalaticaGame game) => Game = game;

    protected GalaticaGame Game { get; }

    /// <summary>Tempo de vida da cena (animações de interface).</summary>
    protected float Time { get; private set; }

    public virtual void Enter() { }

    public virtual void Leave() { }

    public virtual void Update(float dt) => Time += dt;

    public abstract void Draw(SpriteBatch batch);

    /// <summary>A janela perdeu o foco.</summary>
    public virtual void OnFocusLost() { }
}
