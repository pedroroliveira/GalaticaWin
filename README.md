# Galatica

Jogo arcade 2D de tiro espacial vertical para Windows, escrito em C# com MonoGame (DesktopGL) sobre .NET 10.
É inspirado nos shooters de formação clássicos de fliperama. Tem formação inimiga, mergulhos em curva, feixe trator que captura a nave, nave dupla após o resgate e fases de desafio.

Nome, sprites, fonte, efeitos sonoros e jingles são criações originais deste projeto. Todos são gerados por código, sem arquivos de mídia externos, e o jogo funciona offline.

---

## Download

Baixe a versão pronta na página de [Releases](https://github.com/pedroroliveira/GalaticaWin/releases/latest):

| Arquivo | Para quem |
|---|---|
| `Galatica-1.0.0-win-x64-selfcontained.zip` | Qualquer Windows 10/11 x64. Não exige .NET instalado |
| `Galatica-1.0.0-win-x64.zip` | Quem já tem o runtime .NET 10 instalado (download bem menor) |

Extraia o zip e execute `Galatica.exe`.

## Requisitos

| Item | Versão |
|---|---|
| Sistema operacional | Windows 10 1809+ ou Windows 11, **x86_64** (testado no Windows 11 x64 com CPU Intel, em máquina virtual) |
| SDK | .NET SDK **10.0.100 ou superior** (testado com 10.0.404; fixado por `global.json`, aceita qualquer 10.0.x) |
| IDE (opcional) | Visual Studio 2026 (18.x), carga de trabalho "Desenvolvimento para desktop com .NET" (testado com 18.12) |
| Vídeo | Driver com OpenGL 3.0 ou superior (GPU integrada é suficiente) |
| Áudio | Opcional. Sem dispositivo, o jogo roda em modo silencioso |

**Alvo de implantação escolhido:**
- `net10.0` com `RuntimeIdentifier=win-x64` e `PlatformTarget=x64`;
- versão mínima do SO declarada: `10.0.17763` (Windows 10 1809);
- build dependente de framework: requer o runtime **Microsoft.NETCore.App 10**. `RollForward=Major` aceita runtimes mais novos.

Dependências NuGet: só `MonoGame.Framework.DesktopGL 3.8.6.1`, que já traz SDL2 e OpenAL. O projeto de testes usa xUnit. A internet só é necessária na primeira restauração de pacotes.

## Como abrir e executar

**Visual Studio**
1. Abra `Galatica.sln`.
2. Defina **Galatica** como projeto de inicialização (botão direito → *Definir como Projeto de Inicialização*).
3. Escolha a configuração `Debug` ou `Release` (plataforma `x64`) e pressione **F5**.

**Linha de comando** (na raiz do repositório)

```powershell
dotnet build Galatica.sln -c Release                 # compila tudo (x64)
dotnet test  Galatica.sln -c Release                 # 76 testes de lógica
dotnet run --project src/Galatica -c Release         # executa o jogo
# ou diretamente:
src\Galatica\bin\Release\net10.0\Galatica.exe

# Pacote autocontido (roda sem .NET instalado, cerca de 82 MB):
dotnet publish src/Galatica/Galatica.csproj -c Release -r win-x64 --self-contained true -o publish
```

## Controles

| Tecla | Ação |
|---|---|
| ← → ou A / D | Mover (contínuo, independente da repetição do teclado) |
| Espaço | Disparar (segurar repete automaticamente; toques rápidos disparam mais rápido) |
| Enter | Iniciar / confirmar / continuar da pausa |
| P ou Esc | Pausar / continuar (Esc no título sai do jogo; Esc no Game Over volta ao título) |
| R | Nova partida na tela de Game Over |
| M | Ativar / desativar áudio (salvo) |
| F11 ou Alt+Enter | Tela cheia / janela (salvo) |
| F12 | Captura de tela em `Imagens\Galatica\*.bmp` |

Ao perder o foco, o jogo pausa sozinho e limpa as teclas pressionadas. Teclas que já estavam pressionadas ao recuperar o foco são ignoradas até serem soltas.

### Atalhos de teste (somente builds Debug)

| Tecla | Efeito |
|---|---|
| F1 | Pula para a próxima fase de desafio |
| F2 | Um comandante desce imediatamente e emite o feixe sobre a nave |
| F3 | Resgate: 1º toque faz o comandante que segura a nave mergulhar; 2º toque o destrói em pleno mergulho |
| F4 | Pula a fase |
| F5 | Invencibilidade (impede também a captura) |
| F6 | Preenche a formação instantaneamente |

O overlay Debug mostra `DBG <fps>FPS`, `INV` (invencível) e `NOAUDIO` (sem áudio). A lista de atalhos aparece na tela de pausa.

## Regras do jogo

- **Vidas:** 3 naves no total, contando a ativa. Os ícones na base mostram a reserva.
- **Naves extras:** aos 20.000 e 70.000 pontos, depois a cada 70.000, até 5 extras e reserva máxima de 6.
- **Pontuação:**

  | Inimigo | Na formação | Atacando |
  |---|---|---|
  | Abelha (amarela/vermelha) | 50 | 100 |
  | Borboleta (azul) | 80 | 160 |
  | Comandante (verde, 2 disparos) | 150 | 400 sozinho, 800 ou 1600 se 1 ou 2 escoltas forem abatidas antes |
  | Nave capturada (presa ou hostil) | 1000 | 1000 |

- **Comandante:** fica roxo depois do primeiro disparo e é destruído no segundo.
- **Captura:** o comandante interrompe o mergulho e emite o feixe trator. Se a nave estiver sob o feixe, ela é puxada e passa a acompanhar o comandante. Isso consome a nave em jogo.
  - Com reserva, entra uma nova nave ("READY").
  - Se era a última nave, a partida termina.
  - Não há captura enquanto a nave é dupla nem quando já existe uma nave capturada.
- **Resgate:** destruir o comandante enquanto ele **não** está na formação (mergulhando ou voltando) liberta a nave. Ela gira, desce e se acopla à nave ativa, formando a **nave dupla**:
  - fica mais larga e dispara dois projéteis paralelos;
  - um impacto destrói só uma das naves e volta à configuração simples, sem gastar reserva;
  - se o jogador estiver sem nave no momento do resgate, a nave libertada passa a ser a nave em jogo e não consome reserva.
- **Casos especiais:**
  - comandante destruído **na formação**: a nave capturada vira inimiga hostil, ocupa a posição dele, mergulha e vale 1000 pontos;
  - acertar a nave capturada a destrói (1000 pontos, sem resgate);
  - destruir o comandante **durante** a puxada devolve a nave sem perder vida.
- **Fases de desafio:** fases 3, 7, 11… (configurável). Cinco grupos de 8 inimigos percorrem trajetórias especiais sem atacar e saem da tela.
  - Cada acerto vale 100, e cada grupo completo dá um bônus.
  - No fim aparecem os acertos e o bônus (acertos × 100). Com 40/40 aparece **PERFECT!** e o bônus é de 10.000.
- **Dificuldade:** a cada fase aumentam a frequência de mergulhos, o número de atacantes simultâneos, as velocidades, os tiros por mergulho e o limite de projéteis inimigos. Todos têm teto jogável.
- **Fim de fase:** só quando todos os inimigos relevantes foram destruídos ou concluíram a saída prevista (desafio), e nenhum resgate está em andamento.

## Organização do projeto

```
Galatica.sln
global.json                 SDK .NET 10 (rollForward latestFeature)
Directory.Build.props       net10.0, x64, nullable, C# latest
src/Galatica.Core/          Lógica pura (sem MonoGame); 100% testável
  Config/GameConfig.cs        Tabela de pontos, vidas, fases, captura e jogador (ponto único de ajuste)
  Config/DifficultyConfig.cs  Curvas de dificuldade por fase, com tetos
  Mathematics/FlightPath.cs   Trajetórias (Bézier cúbicas e arcos) com parametrização por comprimento de arco
  Mathematics/MathUtil.cs     Retângulos, ângulos, RNG determinístico
  Entities/                   Enemy (máquina de estados), PlayerFleet (simples/dupla, reserva),
                              TractorBeam/CapturedFighter, projéteis, explosões, pop-ups de pontos
  Systems/Formation.cs        Grade 5x10 com balanço (entrada) e "respiração"
  Systems/StagePatterns.cs    Ondas de entrada e grupos das fases de desafio
  Systems/DivePaths.cs        Trajetórias de mergulho, laço de retorno e aproximação de captura
  Systems/AttackDirector.cs   Escolha de mergulhos, pares, escoltas e tentativas de captura
  Systems/Collision.cs        Categorias e máscaras de contato, detecção e prioridade
  Systems/ScoreKeeper.cs      Pontos, recorde e naves extras
  Session/GameSession*.cs     Partida: fases, inimigos, combate, captura/resgate, ganchos de teste
  Persistence/SettingsStore.cs  Recorde e preferências em JSON
src/Galatica/               Aplicativo MonoGame
  Program.cs, GalaticaGame.cs Inicialização, janela, laço de 60 Hz, cenas, teclas globais
  Platform/DisplayManager.cs  Janela redimensionável, tela cheia, letterbox e escala
  Platform/InputManager.cs    Teclado por estado e tratamento de perda de foco
  Platform/Screenshot.cs      Captura F12
  Scenes/                     Title, Play (com pausa), GameOver
  Graphics/                   PixelArt (sprites), SpriteAtlas (atlas único gerado), PixelFont,
                              Starfield, WorldRenderer, HudRenderer
  Audio/                      SoundSynth (síntese PCM), AudioManager (tolerante a falhas)
tests/Galatica.Tests/       xUnit: pontuação, vidas, captura/resgate, fases, trajetórias,
                            colisões, persistência e simulações de partidas completas
tools/make-icons.ps1        Gera Icon.ico / Icon.bmp a partir do sprite da nave
```

### Notas técnicas

- **Tempo:** passo fixo de 60 Hz (`IsFixedTimeStep`) com `MaxElapsedTime` de 100 ms. Além disso, a sessão limita cada passo a 1/30 s e descarta valores negativos ou NaN. A pausa congela a simulação.
- **Contatos únicos:**
  - cada par de categorias é resolvido uma vez por quadro, em ordem de prioridade;
  - projétil usado, inimigo morto e nave perdida são ignorados nos contatos seguintes;
  - a invulnerabilidade pós-renascimento evita perdas em cadeia.
- **Limpeza:** projéteis fora da tela, explosões e pop-ups terminados são removidos a cada quadro. Reiniciar cria uma nova `GameSession`, sem temporizadores ou estados herdados.
- **Desempenho:** uma textura de atlas e um único lote de desenho por quadro. Medido a 60 FPS na VM sem GPU dedicada.
- **Persistência:** o equivalente Windows a "UserDefaults" é `%APPDATA%\Galatica\settings.json`, com recorde, mudo, volume e tela cheia. A gravação é atômica, e um arquivo corrompido volta aos padrões.
- **Áudio:** sons sintetizados em memória (PCM 16 bits).
  - Qualquer falha do OpenAL deixa o jogo em modo silencioso.
  - Para simular a ausência de dispositivo, defina `GALATICA_DISABLE_AUDIO=1`.
- **Falhas fatais** (ex.: driver OpenGL ausente) são registradas em `%APPDATA%\Galatica\crash.log`.

### Adaptações em relação ao pedido original

O pedido citava Xcode, Mac Intel e `UserDefaults`. Num projeto Windows/MonoGame, os equivalentes usados são:
- compilação com o `dotnet`/MSBuild do .NET 10 (ou Visual Studio);
- execução no Windows 11 x86_64;
- persistência em JSON no `%APPDATA%`.

O backend escolhido foi o **DesktopGL**, não o WindowsDX, porque o WindowsDX depende do runtime `Microsoft.WindowsDesktop.App 10`, que não está instalado neste ambiente.

## Verificação realizada

- Build Debug e Release sem erros nem avisos. Os binários foram conferidos como x86_64 (cabeçalho PE `0x8664`).
- 76 testes automatizados passando em Debug e Release. Incluem simulações de partidas completas com verificação de invariantes a cada quadro: sem vidas negativas ou duplicadas, sem NaN e fim de jogo sempre alcançado.
- Execução real com teclas sintetizadas e capturas de tela:
  - título, início, ondas em curva, formação, movimento e disparo;
  - mergulhos com escolta e perda de vidas;
  - captura (F2) com "SHIP CAPTURED" e nova nave;
  - resgate (F3) com formação da nave dupla e 400 pontos;
  - fase de desafio (F1);
  - pausa manual e automática por perda de foco;
  - janela redimensionada com letterbox e tela cheia 5120x2880, verificada pela captura interna F12;
  - Game Over por capturas, reinício com R e persistência de recorde e mudo;
  - modo sem áudio e executável Release e publicação autocontida.

## Limitações conhecidas

- O som foi inicializado sem erros, mas a qualidade sonora não foi avaliada de ouvido (o ambiente de verificação não permite escutar).
- A captura de tela do Windows (GDI) não enxerga o jogo em tela cheia nesta VM. Para registrar a tela cheia, use a captura interna F12.
- O teste de 60 FPS foi feito numa VM com GPU virtual (Parallels), não num PC físico com GPU Intel integrada.
- Não há suporte a controle (gamepad) nem a dois jogadores.
