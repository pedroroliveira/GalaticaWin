using Microsoft.Xna.Framework;

namespace Galatica.Graphics;

/// <summary>
/// Sprites em pixel art originais, definidos como mapas de caracteres + paleta.
/// '.' é transparente. Inimigos são desenhados "olhando para baixo" (cabeça embaixo);
/// a nave do jogador olha para cima.
/// </summary>
internal static class PixelArt
{
    public sealed record Sprite(string[] Rows, Dictionary<char, Color> Palette);

    private static Color C(int r, int g, int b) => new(r, g, b);

    // ------------------------------------------------------------------ Nave do jogador
    public static readonly string[] Fighter =
    [
        ".......W.......",
        ".......W.......",
        "......WWW......",
        "......WCW......",
        "......WCW......",
        "..R...WWW...R..",
        "..R..WWWWW..R..",
        "..W..WWRWW..W..",
        "R.W.WWRRRWW.W.R",
        "R.WWWWWRWWWWW.R",
        "WWWWWWWWWWWWWWW",
        "WW.WWWWWWWWW.WW",
        "W...BWWWWWB...W",
        "....BB.W.BB....",
        ".....B...B.....",
        "...............",
    ];

    public static readonly Dictionary<char, Color> FighterPalette = new()
    {
        ['W'] = C(236, 236, 246), ['C'] = C(90, 205, 255), ['R'] = C(236, 52, 52), ['B'] = C(70, 112, 255),
    };

    /// <summary>Nave capturada: tons de vermelho.</summary>
    public static readonly Dictionary<char, Color> CapturedPalette = new()
    {
        ['W'] = C(232, 58, 58), ['C'] = C(255, 232, 100), ['R'] = C(255, 255, 255), ['B'] = C(255, 160, 40),
    };

    // ------------------------------------------------------------------ Abelha (amarelo/vermelho)
    public static readonly string[] BeeA =
    [
        ".....YRY.....",
        "....YRYRY....",
        "..BBRYRYRBB..",
        ".BWWYRYRYWWB.",
        "BWWWRYRYRWWWB",
        ".BWWYRYRYWWB.",
        "..BB.RYR.BB..",
        ".....YYY.....",
        "....RWYWR....",
        ".....YYY.....",
        "....Y...Y....",
        "...Y.....Y...",
    ];

    public static readonly string[] BeeB =
    [
        ".BB..YRY..BB.",
        "BWWBYRYRYBWWB",
        "BWWBRYRYRBWWB",
        ".BBWYRYRYWBB.",
        "...BRYRYRB...",
        "....YRYRY....",
        ".....RYR.....",
        ".....YYY.....",
        "....RWYWR....",
        ".....YYY.....",
        "....Y...Y....",
        "...Y.....Y...",
    ];

    public static readonly Dictionary<char, Color> BeePalette = new()
    {
        ['Y'] = C(255, 214, 40), ['R'] = C(226, 40, 40), ['B'] = C(60, 120, 255), ['W'] = C(200, 226, 255),
    };

    // ------------------------------------------------------------------ Borboleta (azul)
    public static readonly string[] ButterflyA =
    [
        ".DD.........DD.",
        "DBBD...R...DBBD",
        "DBWBD.RWR.DBWBD",
        "DBBBBDRWRDBBBBD",
        ".DBBBBRRRBBBBD.",
        "..DDBBRWRBBDD..",
        ".DBBBDRWRDBBBD.",
        "DBWBD.RRR.DBWBD",
        ".DD...YWY...DD.",
        "......R.R......",
        ".....R...R.....",
        "...............",
    ];

    public static readonly string[] ButterflyB =
    [
        "...............",
        "..DD...R...DD..",
        ".DBBD.RWR.DBBD.",
        ".DBWBDRWRDBWBD.",
        "..DBBBRRRBBBD..",
        "...DDBRWRBDD...",
        "..DBBDRWRDBBD..",
        ".DBWD.RRR.DWBD.",
        "..DD..YWY..DD..",
        "......R.R......",
        ".....R...R.....",
        "...............",
    ];

    public static readonly Dictionary<char, Color> ButterflyPalette = new()
    {
        ['D'] = C(30, 60, 205), ['B'] = C(72, 142, 255), ['W'] = C(236, 242, 255), ['R'] = C(232, 40, 72), ['Y'] = C(255, 222, 60),
    };

    // ------------------------------------------------------------------ Comandante (verde, maior)
    public static readonly string[] CommanderA =
    [
        "......DGD......",
        ".....DGLGD.....",
        "..D..GLYLG..D..",
        ".DG.DGYOYGD.GD.",
        "DGLGDGLYLGDGLGD",
        "DGLGGGGLGGGGLGD",
        "DGGLGGGGGGGLGGD",
        ".DGGLGYGYGLGGD.",
        "..DGGGGGGGGGD..",
        "...DD.GWG.DD...",
        ".....DGRGD.....",
        ".....GWGWG.....",
        "....DG.Y.GD....",
        "....G.....G....",
        "...Y.......Y...",
    ];

    public static readonly string[] CommanderB =
    [
        "......DGD......",
        "..D..DGLGD..D..",
        ".DG..GLYLG..GD.",
        ".DLGDGYOYGDGLD.",
        ".DLGGGLYLGGGLD.",
        "..DLGGGLGGGLD..",
        "..DGLGGGGGLGD..",
        "...DGLYGYLGD...",
        "....DGGGGGD....",
        ".....DGWGD.....",
        ".....DGRGD.....",
        ".....GWGWG.....",
        "....DG.Y.GD....",
        "....G.....G....",
        "...Y.......Y...",
    ];

    public static readonly Dictionary<char, Color> CommanderPalette = new()
    {
        ['D'] = C(20, 112, 40), ['G'] = C(40, 192, 70), ['L'] = C(150, 255, 120), ['Y'] = C(255, 222, 40),
        ['O'] = C(255, 132, 30), ['W'] = C(255, 255, 255), ['R'] = C(232, 30, 30),
    };

    /// <summary>Comandante danificado: muda para roxo/ciano.</summary>
    public static readonly Dictionary<char, Color> CommanderDamagedPalette = new()
    {
        ['D'] = C(80, 30, 140), ['G'] = C(152, 70, 222), ['L'] = C(232, 172, 255), ['Y'] = C(90, 232, 255),
        ['O'] = C(255, 90, 172), ['W'] = C(255, 255, 255), ['R'] = C(255, 230, 60),
    };

    // ------------------------------------------------------------------ Projéteis
    public static readonly string[] PlayerBullet =
    [
        ".W.",
        "CWC",
        "CWC",
        ".W.",
        ".W.",
        ".R.",
        ".R.",
    ];

    public static readonly Dictionary<char, Color> PlayerBulletPalette = new()
    {
        ['W'] = C(255, 255, 255), ['C'] = C(110, 220, 255), ['R'] = C(255, 80, 60),
    };

    public static readonly string[] EnemyBullet =
    [
        ".R.",
        "RWR",
        "RWR",
        ".R.",
        ".Y.",
    ];

    public static readonly Dictionary<char, Color> EnemyBulletPalette = new()
    {
        ['R'] = C(255, 60, 60), ['W'] = C(255, 255, 255), ['Y'] = C(255, 210, 60),
    };

    // ------------------------------------------------------------------ Marcadores de fase
    public static readonly string[] Pennant =
    [
        "WRR...",
        "WRYR..",
        "WRYYR.",
        "WRYR..",
        "WRR...",
        "W.....",
        "W.....",
        "W.....",
        "W.....",
        "W.....",
        "WW....",
    ];

    public static readonly Dictionary<char, Color> Pennant1Palette = new()
    {
        ['W'] = C(220, 220, 220), ['R'] = C(232, 48, 48), ['Y'] = C(255, 220, 60),
    };

    public static readonly Dictionary<char, Color> Pennant5Palette = new()
    {
        ['W'] = C(220, 220, 220), ['R'] = C(60, 110, 255), ['Y'] = C(255, 255, 255),
    };

    public static readonly string[] Shield =
    [
        ".YYYYY.",
        "YGGGGGY",
        "YGWGWGY",
        "YGGGGGY",
        "YGWGWGY",
        ".YGGGY.",
        "..YGY..",
        "...Y...",
    ];

    public static readonly Dictionary<char, Color> ShieldPalette = new()
    {
        ['Y'] = C(255, 220, 60), ['G'] = C(40, 180, 70), ['W'] = C(255, 255, 255),
    };

    public static readonly string[] Star =
    [
        "...M...",
        "...M...",
        "..MWM..",
        "MMWWWMM",
        ".MMWMM.",
        "..MMM..",
        ".MM.MM.",
        ".M...M.",
    ];

    public static readonly Dictionary<char, Color> StarPalette = new()
    {
        ['M'] = C(230, 70, 220), ['W'] = C(255, 230, 255),
    };

    public static readonly string[] Diamond =
    [
        "...C...",
        "..CWC..",
        ".CWCWC.",
        "CWCCCWC",
        ".CWCWC.",
        "..CWC..",
        "...C...",
    ];

    public static readonly Dictionary<char, Color> DiamondPalette = new()
    {
        ['C'] = C(60, 220, 240), ['W'] = C(230, 255, 255),
    };

    public static readonly string[] Crown =
    [
        "Y...Y...Y",
        "YY.YRY.YY",
        "YYYYYYYYY",
        "YRYYRYYRY",
        "YYYYYYYYY",
    ];

    public static readonly Dictionary<char, Color> CrownPalette = new()
    {
        ['Y'] = C(255, 200, 40), ['R'] = C(232, 40, 60),
    };

    // ------------------------------------------------------------------ Ícone de som
    public static readonly string[] Speaker =
    [
        "...W....",
        "..WW..W.",
        "WWWW...W",
        "WWWW.W.W",
        "WWWW...W",
        "..WW..W.",
        "...W....",
    ];

    public static readonly string[] SpeakerMuted =
    [
        "...W....",
        "..WW....",
        "WWWW.W.W",
        "WWWW..W.",
        "WWWW.W.W",
        "..WW....",
        "...W....",
    ];
}
