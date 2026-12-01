using Galatica.Core.Mathematics;

namespace Galatica.Core.Systems;

/// <summary>Categorias de colisão (bitmask), no estilo "category / contact test" de motores 2D.</summary>
[Flags]
public enum CollisionCategory : uint
{
    None = 0,
    PlayerShip = 1u << 0,
    PlayerBullet = 1u << 1,
    Enemy = 1u << 2,
    EnemyBullet = 1u << 3,
    Captive = 1u << 4,
}

/// <summary>Tabela de quais categorias geram contato entre si e a prioridade de resolução.</summary>
public static class CollisionRules
{
    public static CollisionCategory ContactMask(CollisionCategory category) => category switch
    {
        CollisionCategory.PlayerBullet => CollisionCategory.Enemy | CollisionCategory.Captive,
        CollisionCategory.EnemyBullet => CollisionCategory.PlayerShip,
        CollisionCategory.Enemy => CollisionCategory.PlayerBullet | CollisionCategory.PlayerShip,
        CollisionCategory.Captive => CollisionCategory.PlayerBullet | CollisionCategory.PlayerShip,
        CollisionCategory.PlayerShip => CollisionCategory.EnemyBullet | CollisionCategory.Enemy | CollisionCategory.Captive,
        _ => CollisionCategory.None,
    };

    public static bool ShouldContact(CollisionCategory a, CollisionCategory b) =>
        (ContactMask(a) & b) != 0 && (ContactMask(b) & a) != 0;

    /// <summary>Menor valor = resolvido primeiro. Disparos do jogador têm precedência sobre colisões com a nave.</summary>
    public static int Priority(CollisionCategory a, CollisionCategory b)
    {
        var pair = a | b;
        if (pair == (CollisionCategory.PlayerBullet | CollisionCategory.Enemy)) return 0;
        if (pair == (CollisionCategory.PlayerBullet | CollisionCategory.Captive)) return 0;
        if (pair == (CollisionCategory.EnemyBullet | CollisionCategory.PlayerShip)) return 1;
        if (pair == (CollisionCategory.Enemy | CollisionCategory.PlayerShip)) return 2;
        if (pair == (CollisionCategory.Captive | CollisionCategory.PlayerShip)) return 3;
        return 9;
    }
}

public readonly record struct Collider(CollisionCategory Category, RectF Bounds, object Owner);

/// <summary>Contato normalizado: <see cref="A"/> sempre tem a categoria de menor bit.</summary>
public readonly record struct Contact(Collider A, Collider B, int Priority, float SortY);

/// <summary>
/// Detecção de contatos por caixas alinhadas. Cada par é reportado uma única vez por quadro;
/// a resolução (no GameSession) ignora participantes já consumidos, evitando vidas ou pontos duplicados.
/// </summary>
public sealed class CollisionWorld
{
    private readonly List<Collider> _colliders = new(128);

    public int Count => _colliders.Count;

    public void Clear() => _colliders.Clear();

    public void Add(CollisionCategory category, RectF bounds, object owner) =>
        _colliders.Add(new Collider(category, bounds, owner));

    public void FindContacts(List<Contact> results)
    {
        results.Clear();
        for (int i = 0; i < _colliders.Count; i++)
        {
            var a = _colliders[i];
            for (int j = i + 1; j < _colliders.Count; j++)
            {
                var b = _colliders[j];
                if (!CollisionRules.ShouldContact(a.Category, b.Category)) continue;
                if (!a.Bounds.Intersects(b.Bounds)) continue;
                var (first, second) = a.Category <= b.Category ? (a, b) : (b, a);
                // Para disparos do jogador, o alvo mais baixo (maior Y) é atingido primeiro.
                results.Add(new Contact(first, second, CollisionRules.Priority(a.Category, b.Category), -second.Bounds.Bottom));
            }
        }
        results.Sort(static (x, y) =>
        {
            int c = x.Priority.CompareTo(y.Priority);
            return c != 0 ? c : x.SortY.CompareTo(y.SortY);
        });
    }
}
