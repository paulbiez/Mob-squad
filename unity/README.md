# Mob Squad: o jogo em Unity

MVP do jogo descrito no [README](../README.md) da raiz (estilo "Mob Control"),
com **uma fase de teste**. O jogador é o pintinho amarelo em pixel art
(`art-source/image/chick`). Feito do mesmo jeito que o Breakitthru: projeto
Unity **6000.6.7f1**, construído em linha de comando pelo `build.ps1`, saída em
APK Android.

## Como se joga

- Arraste o dedo (ou o mouse, ou ← →) para mover o pintinho na base da pista.
- Ele dispara pintinhos sem parar. Cada portão `x2`/`x3` que um pintinho
  atravessa o multiplica (uma vez por portão; os clones herdam isso).
- Pintinho que encosta num inimigo vermelho: os dois somem e você ganha 1 moeda.
- O chefe (grandão amarelo com chifres) perde 1 HP por pintinho; vale 50 moedas.
- Se um inimigo chegar à linha vermelha, é fim de jogo. Vença as 3 ondas
  (a última tem o chefe) para concluir a fase. Toque para jogar de novo.

## Como gerar o APK

Requisitos: **Unity 6000.6.7f1** com o módulo Android (o mesmo do Breakitthru)
e **Node.js 22+**.

No PowerShell, dentro de `unity/`, com o Unity Editor fechado:

| Comando | Resultado |
|---|---|
| `.\build.ps1 test` | testes EditMode, `Builds\test-results.xml` |
| `.\build.ps1 android` | APK de teste (assinado com chave de debug): `Builds\Android\MobSquad.apk` |
| `.\build.ps1 install` | instala o APK no celular ligado por USB (depuração USB ativada) e abre o jogo |
| `.\build.ps1 windows` | `Builds\Windows\MobSquad.exe`, para testar no PC |

Cada comando copia antes a arte (`node Tools/sync-assets.mjs`). A cena não é
versionada: `Mob Squad > Setup Project` (ou qualquer build) cria
`Assets/MobSquad/Scenes/Main.unity`, uma câmera com o `GameView`.

Para abrir no Editor: rode `node unity/Tools/sync-assets.mjs` na raiz, abra a
pasta `unity/` no Unity Hub, rode **Mob Squad > Setup Project** uma vez e aperte ▶
com a cena `Main` aberta.

O app id é `tech.systemware.game.mobsquad` (em `Editor/Release.cs`, junto com o
nome e a versão). O build de release assinado para a Google Play ainda não foi
feito; dá para copiar o do Breakitthru (`Release.ReleaseAndroid` e
`Tools/make-android-keystore.ps1`) quando chegar a hora.

## Organização

```
unity/
├── Assets/MobSquad/
│   ├── Scripts/Simulation/   Regras do jogo em C# puro (sem Unity): GameSimulation,
│   │                         SpatialGrid, Level (a fase de teste), Config (ajustes).
│   │                         Pixels lógicos numa tela 540x960, y para baixo.
│   ├── Scripts/Game/         Front end Unity: GameView (câmera, toque, desenho, HUD),
│   │                         Shapes (sprites desenhados em código), SpritePool, SfxSynth
│   ├── Editor/               Setup do projeto, builds, ícone/identidade, importação dos sprites
│   ├── Tests/EditMode/       Testes das regras
│   └── Art/                  Ícones do app (feitos por Tools/make-icon.py)
└── Tools/                    sync-assets.mjs (copia a arte), make-icon.py
```

Inimigos, chefe, pista, portões, blocos "+1" e tubos de moedas são desenhados
em código (`Shapes.cs`); só o pintinho vem de imagem. Os sons também são
sintetizados (`SfxSynth.cs`).

## Ajustes

- Dificuldade e números: `Scripts/Simulation/Config.cs` (velocidades, cadência de
  tiro, raio das unidades, limite de 900 pintinhos, moedas por abate).
- A fase: `Scripts/Simulation/Level.cs` (portões e ondas: quantos inimigos, em
  quantas colunas, quando entram, HP do chefe).

## Testes

`Tests/EditMode/SimulationTests.cs` roda as regras sem a Unity: portão multiplica
uma vez só e clones não repetem, portões em cadeia (x3 e depois x2 = 6), portões
oscilam, pintinho e inimigo se destroem e pagam a moeda, chefe perde 1 HP por
pintinho e some em 0, inimigo na linha encerra o jogo, a multidão se espalha sem
sair da pista, pico de lag é limitado a 33 ms, limite de pintinhos, e a própria
fase de teste: um bot que segue o inimigo mais perto vence em 3 sementes, e
ficar parado num canto perde.
