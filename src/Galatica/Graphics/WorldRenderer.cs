using Galatica.Core.Entities;
using Galatica.Core.Session;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NVector2 = System.Numerics.Vector2;

namespace Galatica.Graphics;

/// <summary>Desenha o estado de uma <see cref="GameSession"/>: inimigos, nave, feixe, projéteis e efeitos.</summary>
internal sealed class WorldRenderer
{
    private readonly SpriteAtlas _atlas;
    private readonly PixelFont _font;

    private static readonly Color[] s_beamColors =
    [
        new(90, 220, 255), new(70, 110, 255), new(220, 120, 255), new(40, 60, 150),
    ];

    public WorldRenderer(SpriteAtlas atlas, PixelFont font)
    {
        _atlas = atlas;
        _font = font;
    }

    public static Vector2 V(NVector2 v) => new(v.X, v.Y);

    public void Draw(SpriteBatch batch, GameSession s, float time)
    {
        if (s.Beam is { } beam) DrawBeam(batch, beam);

        foreach (var e in s.Enemies)
            if (e.IsAlive) DrawEnemy(batch, e, s, time);

        if (s.Captive is { } captive) DrawCaptive(batch, captive, time);

        foreach (var b in s.PlayerBullets)
            DrawCentered(batch, "bullet_player", V(b.Position), 0f, Color.White);
        foreach (var b in s.EnemyBullets)
            DrawCentered(batch, "bullet_enemy", V(b.Position), 0f, Color.White);

        DrawPlayer(batch, s, time);

        foreach (var x in s.Explosions) DrawExplosion(batch, x);

        foreach (var p in s.Popups)
        {
            var pos = V(p.Position) + new Vector2(0f, -6f - p.Age * 8f);
            var color = ((int)(p.Age * 10f) % 2 == 0) ? new Color(90, 230, 255) : new Color(255, 230, 80);
            _font.DrawShadowed(batch, p.Value.ToString(), pos, color, 1f, TextAlign.Center);
        }
    }

    public void DrawCentered(SpriteBatch batch, string name, Vector2 position, float rotation, Color tint, float scale = 1f)
    {
        var src = _atlas[name];
        var origin = new Vector2(src.Width / 2f, src.Height / 2f);
        batch.Draw(_atlas.Texture, position, src, tint, rotation, origin, scale, SpriteEffects.None, 0f);
    }

    public static string EnemySpriteName(EnemyKind kind, bool damaged, int frame) => kind switch
    {
        EnemyKind.Bee => frame == 0 ? "bee_0" : "bee_1",
        EnemyKind.Butterfly => frame == 0 ? "butterfly_0" : "butterfly_1",
        EnemyKind.Commander => damaged
            ? (frame == 0 ? "commander_hurt_0" : "commander_hurt_1")
            : (frame == 0 ? "commander_0" : "commander_1"),
        _ => "fighter_captured",
    };

    private void DrawEnemy(SpriteBatch batch, Enemy e, GameSession s, float time)
    {
        // Na formação todos batem as asas em sincronia; em voo, mais rápido e individual.
        int frame = e.IsInFormation
            ? (int)(s.Formation.Time * 2.2f) % 2
            : (int)(e.AnimTime * 7f) % 2;
        var pos = V(e.Position);
        if (e.State == EnemyState.Beaming) pos.Y += MathF.Sin(time * 6f) * 1f;

        float rotation = e.Rotation;
        if (e.Kind == EnemyKind.CapturedFighter) rotation += MathF.PI; // sprite da nave olha para cima
        DrawCentered(batch, EnemySpriteName(e.Kind, e.IsDamaged, frame), pos, rotation, Color.White);
    }

    private void DrawCaptive(SpriteBatch batch, CapturedFighter c, float time)
    {
        string name = c.State switch
        {
            CaptiveState.Held => "fighter_captured",
            CaptiveState.Pulled => ((int)(time * 10f) % 2 == 0) ? "fighter" : "fighter_captured",
            _ => "fighter",
        };
        DrawCentered(batch, name, V(c.Position), c.Rotation, Color.White);
    }

    private void DrawPlayer(SpriteBatch batch, GameSession s, float time)
    {
        var p = s.Player;
        if (p.State is not (PlayerState.Active or PlayerState.Docking)) return;
        if (p.Invulnerable > 0f && (int)(time * 14f) % 2 == 1) return;
        foreach (var ship in p.Ships)
            DrawCentered(batch, "fighter", V(p.ShipPosition(ship)), 0f, Color.White);
    }

    private void DrawExplosion(SpriteBatch batch, Explosion x)
    {
        if (x.Kind == ExplosionKind.Player)
        {
            int f = Math.Min(SpriteAtlas.PlayerExplosionFrames - 1, (int)(x.Progress * SpriteAtlas.PlayerExplosionFrames));
            DrawCentered(batch, $"exp_p_{f}", V(x.Position), 0f, Color.White);
        }
        else
        {
            int f = Math.Min(SpriteAtlas.EnemyExplosionFrames - 1, (int)(x.Progress * SpriteAtlas.EnemyExplosionFrames));
            float scale = x.Kind == ExplosionKind.Commander ? 1.35f : 1f;
            DrawCentered(batch, $"exp_e_{f}", V(x.Position), 0f, Color.White, scale);
        }
    }

    /// <summary>Feixe trator: faixas curvas que descem e se alargam, em azul/ciano/magenta.</summary>
    private void DrawBeam(SpriteBatch batch, TractorBeam beam)
    {
        var origin = V(beam.Origin);
        float total = MathF.Max(1f, beam.BottomY - origin.Y);
        float bottom = beam.CurrentBottom;
        const int segments = 8;
        for (float y = origin.Y; y < bottom; y += 1f)
        {
            float t = (y - origin.Y) / total;
            float half = 3f + (beam.BottomHalfWidth - 3f) * t;
            float segW = half * 2f / segments;
            for (int k = 0; k < segments; k++)
            {
                float u = (k + 0.5f) / segments * 2f - 1f; // -1..1
                float curve = u * u * 5f * t;
                int band = (int)MathF.Floor((y - origin.Y - beam.Age * 46f - curve) / 4f);
                int idx = ((band % 4) + 4) % 4;
                if (idx == 3 && ((int)(beam.Age * 20f) % 2 == 0)) continue;
                var color = s_beamColors[idx] * 0.85f;
                batch.Draw(_atlas.Texture, new Vector2(origin.X - half + k * segW, y), _atlas.Pixel, color, 0f, Vector2.Zero, new Vector2(segW + 0.05f, 1f), SpriteEffects.None, 0f);
            }
        }
    }
}
