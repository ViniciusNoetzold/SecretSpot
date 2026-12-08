<div align="center">

# 🌙 SecretSpot

**Seu jogo — da Steam ou de fora dela — numa janela compacta, sobre um wallpaper bonito, sumindo e voltando com uma tecla.**

[![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)](#requisitos)
[![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)](#-compilar-a-partir-do-código)
[![Steam e outros](https://img.shields.io/badge/jogos-Steam%20%2B%20qualquer%20.exe-1B2838?logo=steam&logoColor=white)](#-jogos-de-fora-da-steam)
[![Portátil](https://img.shields.io/badge/instalação-nenhuma%20·%20um%20só%20.exe-F7C477)](#-começando)
[![Licença MIT](https://img.shields.io/badge/licença-MIT-3FB950)](LICENSE)

[**⬇️ Baixar**](https://github.com/ViniciusNoetzold/SecretSpot/releases/latest) ·
[Como usar](#-começando) ·
[Wallpapers](#-wallpapers) ·
[Gato no canto](#-gato-no-canto) ·
[Dúvidas](#-solução-de-problemas)

<img src="Scenes/Previa-Floresta.png" alt="Jogo encaixado na moldura do tema Floresta" width="860">

<sub>Tema <b>Floresta</b>: o jogo roda dentro da moldura, com a folhagem passando por cima das bordas.</sub>

</div>

---

## ✨ O que é

O **SecretSpot** é um utilitário gratuito para Windows que cuida da **janela** dos seus jogos: os da Steam aparecem sozinhos, e qualquer outro (Minecraft, jogos baixados por fora, emuladores) entra indicando o executável. Você escolhe o jogo, o monitor, o tamanho e um tema de fundo. O SecretSpot abre o jogo, encaixa a janela onde você pediu e deixa um atalho sempre pronto:

> **F1** recolhe o jogo. **F1** de novo traz ele de volta, no mesmo lugar.

A partida continua sendo a do próprio jogo. O SecretSpot não injeta nada no jogo nem mexe nos arquivos dele: ele posiciona, decora e esconde a janela. A única exceção é a [preferência de modo de vídeo](#-compatibilidade) de alguns jogos, trocada para janela antes de abrir.

## 🎮 Recursos

| | |
| --- | --- |
| 🎯 **Biblioteca automática** | Encontra os jogos instalados em todas as suas bibliotecas Steam, inclusive em outros discos. |
| ➕ **Qualquer jogo** | Adicione Minecraft, jogos de outras lojas ou baixados por fora pelo executável. |
| 🪄 **Modo janela forçado** | Troca a preferência de vídeo antes de abrir (Unity, Celeste, Minecraft e outros) e tenta Alt+Enter se o jogo insistir na tela cheia. |
| 🪟 **Quatro modos de janela** | Original, compacta, maximizada ou encaixada no wallpaper, sem bordas. |
| 🖥️ **Vários monitores** | Escolha a tela do jogo ou deixe no automático, que prefere a tela secundária. |
| ⌨️ **F1 global** | Recolhe e retoma mesmo com outro aplicativo em foco, sem roubar o foco dele. |
| ⏸️ **Pausa ao recolher** | Envia Esc ao jogo, usa a pausa por perda de foco do próprio jogo ou não pausa. |
| 🏞️ **Wallpapers de sessão** | Oito temas prontos, uma animação suave e a opção de usar a sua própria imagem. |
| 🔅 **Brilho ajustável** | Escurece a área do jogo de 0 a 100% para combinar com o tema. |
| 🙈 **Barra de tarefas discreta** | Oculta, se você quiser, o botão do jogo na barra durante a partida. |
| 🧩 **Perfil por jogo** | Cada título guarda as próprias preferências. |
| 🐱 **Gato no canto** | Um gatinho toca teclado e mouse junto com você num canto do jogo e some com ele no F1. |
| 🛟 **Recuperação segura** | Se o SecretSpot fechar inesperadamente, ele devolve a janela do jogo ao reabrir. |

## 🚀 Começando

### Requisitos

- Windows 10 ou 11 (o .NET Framework 4.8 já vem com o sistema)
- Cliente Steam instalado, para os jogos da Steam
- Ao menos um jogo instalado, da Steam ou adicionado pelo executável

### Em quatro passos

1. **Baixe** o `SecretSpot.exe` na página de [Releases](https://github.com/ViniciusNoetzold/SecretSpot/releases/latest) e abra. Não precisa instalar.
2. **Escolha um jogo** na biblioteca à esquerda. Se ele não aparecer, clique em **Atualizar**, indique a pasta em **Pasta da Steam** ou use **+ Adicionar jogo**.
3. **Configure a sessão**: modo da janela, monitor e tamanho na aba **Sessão**; tema e brilho na aba **Wallpaper do jogo**. Use **Prévia do tema** para ver o resultado antes.
4. **Clique em Jogar.** O SecretSpot abre o jogo, espera a janela dele terminar de carregar e aplica tudo. A partir daí, é só usar **F1**.

> [!TIP]
> Se o jogo já estiver aberto, o SecretSpot reconhece a janela em execução e aplica o perfil a ela.

## ➕ Jogos de fora da Steam

Clique em **+ Adicionar jogo**, abaixo de **Biblioteca**, e preencha:

| Campo | Para que serve |
| --- | --- |
| **Nome** | Como o jogo aparece na lista. |
| **Executável** | O `.exe` que abre o jogo ou o launcher dele. |
| **Argumentos** | Opcional. Passados ao executável, como `-windowed`. |
| **Processo da janela** | Opcional. Use quando o launcher abre o jogo em outro programa. |
| **Título contém** | Opcional. Separa a janela certa quando o processo é compartilhado. |

Sem os campos opcionais, o SecretSpot reconhece qualquer janela aberta por um programa da pasta do executável. Isso cobre a maioria dos jogos baixados por fora.

> [!TIP]
> **Minecraft:** escolha o executável do launcher, abra o jogo uma vez e clique em **Usar janela aberta…** para selecionar a janela do Minecraft. O SecretSpot preenche `javaw.exe` e `Minecraft` sozinho.

Os jogos adicionados aparecem com a etiqueta **PC**. Clique com o botão direito neles para **Editar** ou **Remover da biblioteca**. Remover não apaga nada do computador.

## 🪟 Modos de janela

| Modo | Como fica |
| --- | --- |
| **Janela original** | Mantém o tamanho e o modo de vídeo do jogo, apenas levando-o ao monitor escolhido. |
| **Compacta** | Usa o tamanho escolhido, centralizado na área útil do monitor. |
| **Maximizada** | Ocupa a área útil do monitor. |
| **Compacta no wallpaper** | Sem bordas, encaixada na moldura ou na área de jogo do tema. |

**Tamanhos disponíveis:** Preencher abertura · 1600 × 900 · 1280 × 720 · 960 × 540 · 800 × 450 · 640 × 360 · 480 × 270 (16:9) · 800 × 600 · 640 × 480 (4:3).

<sub>O tamanho vale para a janela. A resolução interna continua sendo definida pelo jogo, que também pode exigir um tamanho mínimo.</sub>

## 🌄 Wallpapers

<table>
<tr>
<td width="50%"><img src="Scenes/Previa-Lago-Azul.png" alt="Tema Lago azul"><br><b>Lago azul</b> · paisagem contínua</td>
<td width="50%"><img src="Scenes/Previa-Escuro-em-Movimento.png" alt="Tema Escuro em movimento"><br><b>Escuro em movimento</b> · fitas animadas suaves</td>
</tr>
</table>

| Tipo | Temas | Como o jogo aparece |
| --- | --- | --- |
| 🌄 **Contínuos** | Lago azul · Vale verde · Escuro em movimento · Minha imagem | A janela se funde à paisagem com bordas suaves. |
| 🖼️ **Com moldura** | Janela · Quarto · Floresta · TV retrô 4:3 | O jogo entra na abertura da arte: uma janela, um monitor, um portal ou uma TV antiga. |
| ⬛ **Sem wallpaper** | — | A janela fica sobre a sua área de trabalho normal. |

- **Minha imagem** aceita PNG, JPG, JPEG ou BMP. O SecretSpot guarda o caminho do arquivo, então mantenha a imagem no mesmo lugar.
- O wallpaper fica atrás das outras janelas e apenas no monitor do jogo.
- Na aba **Sessão**, **Trocar wallpaper** e **Prévia** mostram uma imagem panorâmica em uma, duas ou três telas. **Esc** fecha a prévia.

## 🎹 Recolher, pausar e retomar

```text
 Jogando ──F1──▶ Recolhido ──F1──▶ Jogando de novo
           │                  │
           └─ pausa opcional  └─ volta por cima, na mesma posição
```

- O **F1** funciona enquanto o SecretSpot estiver aberto, inclusive minimizado na bandeja.
- Ao retomar com outro aplicativo em foco, o jogo aparece por cima sem tirar o foco dele. **Clique no jogo** para voltar a jogar.
- Se o próprio jogo se minimizou ao perder o foco, o F1 o restaura e o traz para a frente.
- Mudanças de monitor, tamanho ou modo feitas com o jogo recolhido são aplicadas na retomada.
- Ao recolher, o SecretSpot solta as teclas que estavam pressionadas, para o personagem não sair andando sozinho.

**Pausa ao recolher** (por jogo):

| Opção | O que faz |
| --- | --- |
| **Enviar Esc** *(padrão)* | Manda Esc para o jogo antes de esconder. O efeito depende do jogo, e na maioria abre o menu de pausa. |
| **Pausa do jogo ao perder foco** | Confia na pausa automática do próprio jogo. Ative essa opção dentro do título. |
| **Sem pausa automática** | Só esconde. O jogo segue rodando normalmente. |

> [!TIP]
> Use **Testar atalho** para conferir esse fluxo no jogo que você vai usar.

### 🔔 Bandeja do Windows

Fechar a janela pelo **X** deixa o SecretSpot na bandeja, com o F1 ainda ativo. Pelo ícone da bandeja você pode **Abrir biblioteca**, **Recolher jogo**, **Retomar jogo** ou **Sair do SecretSpot**, que devolve a janela do jogo ao estado normal antes de encerrar.

## 🐱 Gato no canto

<div align="center">
<img src="Scenes/Previa-Gato.gif" alt="Gato batendo nas teclas e usando o mouse" width="480">
</div>

Um gatinho no estilo do meme dos bongôs fica num canto do jogo com um mouse e um teclado RGB virado para ele. Cada tecla de jogo que você aperta, ele bate com a pata no lugar dela; cada clique aparece no mouse dele.

- **Ative** na aba **Gato no canto**, em **Mostrar o gato no canto durante o jogo**. A opção vale para todos os jogos.
- **Some junto com o jogo**: o F1 leva o gato embora com a janela e o traz de volta com ela. Ele também sai quando o jogo minimiza ou fecha.
- **Teclas que ele toca**: W A S D, Espaço, Shift, Ctrl, Alt, Tab, Caps, Esc, os números de 1 a 0, Q E R T, F G e Z X C V B. As outras teclas ficam só de enfeite.
- **Mouse de verdade**: com o cursor visível, o mouse do gato fica no mesmo ponto do cursor dentro do jogo. Em jogos em 3D, que escondem o cursor, ele segue o movimento da sua mão e volta ao centro.
- **Só com o jogo em foco**: enquanto você digita em outro programa, o gato descansa com a pata levantada.
- **Posição**: quatro cantos dentro do jogo ou ao lado dele, no espaço livre do monitor (se não couber, ele volta para dentro). **Tamanho**: pequeno, médio ou grande, proporcional à janela.
- **Prévia do gato** abre uma janela para testar teclado e mouse antes de jogar. **Esc** fecha.

O gato não recebe cliques: tudo passa direto para o jogo. Ele lê teclado e mouse pela Raw Input do Windows, o mesmo canal que os jogos usam, só enquanto está na tela. Nada é gravado, bloqueado ou injetado.

## 🧩 Compatibilidade

O SecretSpot funciona com jogos que rodam **em janela** (com ou sem bordas). Ao abrir um jogo, ele espera a janela terminar de carregar, cerca de 8 segundos, antes de aplicar o perfil. Mexer na janela durante o carregamento derruba alguns jogos, como os feitos em XNA (Celeste, por exemplo). Se você apertar **F1** nesse intervalo, o jogo é recolhido assim que o carregamento terminar.

Um jogo em **tela cheia exclusiva** não aceita ser movido nem redimensionado de fora. Por isso, nos modos Compacta, Maximizada e Compacta no wallpaper, o SecretSpot age em etapas:

1. **Antes de abrir**, com o jogo fechado, troca a preferência de vídeo para janela, no tamanho do perfil quando o jogo guarda esse valor:

   | Jogo ou engine | O que é ajustado |
   | --- | --- |
   | **Jogos Unity** (detectados pela pasta `*_Data`) | Modo e resolução nas preferências do jogo no registro do Windows. |
   | **Celeste** | `Fullscreen` em `Saves\settings.celeste`. |
   | **Minecraft** | `fullscreen` em `%APPDATA%\.minecraft\options.txt`. |
   | **BattleBlock Theater** · **DISTRAINT** | Veja os detalhes abaixo. |

2. **Depois de abrir**, se a janela continuar ocupando o monitor inteiro, envia **Alt+Enter** uma vez, o atalho de tela cheia de muitos jogos (DirectX, Unity, Unreal, GameMaker), e reaplica o perfil.
3. Se nada disso funcionar, o SecretSpot avisa. Escolha o modo janela nas opções de vídeo do jogo e clique em **Mostrar jogo**.

Para jogos da Steam que aceitam opções de inicialização (como `-windowed`), configure-as em **Steam → Propriedades do jogo → Opções de inicialização**. Para jogos adicionados pelo executável, use o campo **Argumentos**.

<details>
<summary><b>Suporte especial: BattleBlock Theater e DISTRAINT</b></summary>

<br>

**BattleBlock Theater** (App ID `238460`) — nos modos Compacta, Maximizada e Compacta no wallpaper, o SecretSpot ajusta a preferência do jogo para abrir em janela antes de iniciá-lo pela Steam. Se a preferência não puder ser alterada, ele pede o modo janela à Steam com `-windowed`, como recomenda o [suporte oficial](https://support.thebehemoth.com/hc/en-us/articles/201627999-My-game-won-t-boot-crashes-at-boot-or-boots-to-a-black-screen-What-should-I-do). O modo janela continua salvo no jogo depois. Para voltar à tela cheia, ajuste o vídeo dentro dele.

**DISTRAINT** (App ID `395170`) — os modos gerenciados também deixam o vídeo em **Janela** antes de abrir. Se o jogo já estiver em tela cheia, feche-o e inicie pelo SecretSpot, ou use **Opções → Vídeo → Modo tela → Janela** no jogo e depois **Mostrar jogo** no SecretSpot.

Em ambos, o jogo precisa estar fechado para a preferência ser alterada.

</details>

## 🧰 Solução de problemas

<details>
<summary><b>O jogo não aparece na biblioteca</b></summary>

Confirme que ele está instalado pela Steam e clique em **Atualizar**. Se a biblioteca fica em outro disco, indique-a em **Pasta da Steam**.
</details>

<details>
<summary><b>O jogo abre em tela cheia ou ignora o tamanho</b></summary>

Coloque o jogo em modo janela nas opções de vídeo dele, feche-o e abra pelo SecretSpot com um perfil compacto.
</details>

<details>
<summary><b>Aparece "F1 está indisponível"</b></summary>

Outro programa já usa F1 como atalho global. Feche-o ou use **Recolher jogo** e **Retomar jogo** pela bandeja.
</details>

<details>
<summary><b>F1 recolhe, mas o jogo continua rodando</b></summary>

Teste a opção **Enviar Esc** e veja o que a tecla faz nesse jogo. Se ele tiver pausa ao perder o foco, ative-a e escolha **Pausa do jogo ao perder foco**.
</details>

<details>
<summary><b>O jogo voltou, mas o teclado continua em outro aplicativo</b></summary>

É o esperado: o SecretSpot não rouba o foco. Clique dentro da janela do jogo.
</details>

<details>
<summary><b>O SecretSpot fechou e o jogo ficou escondido</b></summary>

Abra o SecretSpot de novo. Ele restaura a janela se o mesmo processo do jogo ainda estiver aberto.
</details>

<details>
<summary><b>Abri uma versão nova e continua a antiga</b></summary>

Só uma instância roda por vez. Use **Sair do SecretSpot** na bandeja e abra o novo executável. Seus perfis são mantidos.
</details>

## 📁 Onde ficam seus dados

Tudo fica em `%LOCALAPPDATA%\SecretSpot`, só no seu computador.

| Arquivo | Conteúdo |
| --- | --- |
| `settings.xml` | Perfis por jogo, jogos adicionados pelo executável, jogo selecionado, pasta da Steam, wallpaper personalizado e preferências do gato. |
| `window.xml` · `taskbar.xml` · `floating.xml` | Estados temporários usados para recuperar a janela do jogo após uma interrupção. |
| `error.log` | Detalhes de erros inesperados. O SecretSpot avisa uma vez e continua aberto. |

O SecretSpot não usa internet, não coleta dados e não pede login: ele conversa apenas com o cliente Steam instalado e com os jogos que você abre.

## 🔧 Compilar a partir do código

Não precisa de Visual Studio: o compilador C# do .NET Framework já vem no Windows.

```powershell
git clone https://github.com/ViniciusNoetzold/SecretSpot.git
cd SecretSpot
.\build.cmd
```

O executável portátil, com todas as artes embutidas, sai em `dist\SecretSpot.exe`. Para outro nome, passe o caminho: `.\build.cmd "dist\SecretSpot-teste.exe"`.

<details>
<summary><b>Mapa do código</b></summary>

<br>

| Arquivo | Responsabilidade |
| --- | --- |
| `Program.cs` | Entrada, instância única e tratamento global de erros. |
| `DesktopSession.cs` | Ciclo da sessão: abrir, acompanhar, recolher, retomar e recuperar. |
| `MainForm.cs` | Interface da biblioteca e das configurações. |
| `SteamCatalog.cs` | Descoberta das bibliotecas e jogos Steam e abertura pela Steam. |
| `WindowInterop.cs` | Posição, bordas, ordem e visibilidade da janela do jogo. |
| `GameInput.cs` | Envio de Esc e Alt+Enter, e liberação de teclas ao recolher. |
| `WindowedMode.cs` | Preferência de modo janela antes de abrir (Unity, Celeste, Minecraft e os jogos abaixo). |
| `CustomGameDialog.cs` | Janela para adicionar e editar jogos de fora da Steam. |
| `SceneCatalog.cs` · `AmbientComposition.cs` · `SceneOverlay.cs` · `WallpaperSpan.cs` · `DarkMotion.cs` | Temas, recorte das molduras, composição e animação dos wallpapers. |
| `GameTaskbar.cs` | Botão do jogo na barra de tarefas. |
| `BattleBlockDisplayMode.cs` · `DistraintDisplayMode.cs` | Preparação do modo janela desses dois jogos. |
| `CatArt.cs` · `CatInput.cs` · `CatOverlay.cs` | Desenho do gato, leitura de teclado e mouse, animação, janela sobre o jogo e prévia. |

</details>

## 🎨 Créditos das artes

O gato é desenhado em código (`CatArt.cs`), sem imagens de terceiros, em homenagem ao meme Bongo Cat, criado por [DitzyFlama](https://twitter.com/DitzyFlama) sobre um desenho de [StrayRogue](https://twitter.com/StrayRogue). Os temas e o wallpaper da interface foram gerados com o ImageGen integrado. As molduras usam magenta puro para marcar onde o jogo entra, e o SecretSpot recorta essa cor ao montar a cena. Os prompts de cada arte estão em [Scenes/README.md](Scenes/README.md).

## 🤝 Contribuindo

Encontrou um jogo que não se comporta bem ou tem uma ideia de tema? Abra uma [issue](https://github.com/ViniciusNoetzold/SecretSpot/issues) contando o jogo, o modo de janela e o que aconteceu. Pull requests são bem-vindos.

## 📜 Licença

Distribuído sob a [licença MIT](LICENSE). Você pode usar, copiar, modificar e redistribuir o SecretSpot livremente, inclusive em projetos comerciais, desde que mantenha o aviso de copyright e a licença.

<div align="center">
<br>
<sub>Feito para quem quer jogar no seu cantinho secreto. 🌙</sub>
</div>
