<div align="center">

# 🌙 SecretSpot

**Seu jogo — da Steam ou de fora dela — numa janela compacta, sobre um wallpaper bonito, sumindo e voltando com uma tecla.**

[![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)](#requisitos)
[![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)](#-compilar-a-partir-do-código)
[![Steam e outros](https://img.shields.io/badge/jogos-Steam%20%2B%20qualquer%20.exe-1B2838?logo=steam&logoColor=white)](#-jogos-de-fora-da-steam)
[![Portátil](https://img.shields.io/badge/instalação-nenhuma%20·%20um%20só%20.exe-F7C477)](#-começando)
[![Licença MIT](https://img.shields.io/badge/licença-MIT-3FB950)](LICENSE)
[![Build](https://github.com/ViniciusNoetzold/SecretSpot/actions/workflows/build.yml/badge.svg)](https://github.com/ViniciusNoetzold/SecretSpot/actions/workflows/build.yml)

[**⬇️ Baixar**](https://github.com/ViniciusNoetzold/SecretSpot/releases/latest) ·
[Como usar](#-começando) ·
[Wallpapers](#-wallpapers) ·
[Gato e teclas](#-gato-e-teclas) ·
[Dúvidas](#-solução-de-problemas)

<img src="Scenes/Previa-Floresta.png" alt="Jogo encaixado na moldura do tema Floresta" width="860">

<sub>Tema <b>Floresta</b>: o jogo roda dentro da moldura, com a folhagem passando por cima das bordas.</sub>

</div>

---

## ✨ O que é

O **SecretSpot** é um utilitário gratuito para Windows que cuida da **janela** dos seus jogos: os da Steam aparecem sozinhos, e qualquer outro (Minecraft, jogos baixados por fora, emuladores) entra indicando o executável. Você escolhe o jogo, o monitor, o tamanho e um tema de fundo. O SecretSpot abre o jogo, encaixa a janela onde você pediu e deixa um atalho sempre pronto:

> **F1** recolhe o jogo. **F1** de novo traz ele de volta, no mesmo lugar. Prefere outra tecla? [Troque o atalho](#trocar-o-atalho).

A partida continua sendo a do próprio jogo. O SecretSpot não injeta nada no jogo nem mexe nos arquivos dele: ele posiciona, decora e esconde a janela. A única exceção é a [preferência de modo de vídeo](#-compatibilidade) de alguns jogos, trocada para janela antes de abrir.

## 🎮 Recursos

| | |
| --- | --- |
| 🎯 **Biblioteca automática** | Encontra os jogos instalados em todas as suas bibliotecas Steam, inclusive em outros discos. |
| ➕ **Qualquer jogo** | Adicione Minecraft, jogos de outras lojas ou baixados por fora pelo executável. |
| 🪄 **Modo janela forçado** | Troca a preferência de vídeo antes de abrir (Unity, Celeste, Minecraft e outros) e tenta Alt+Enter se o jogo insistir na tela cheia. |
| 🪟 **Quatro modos de janela** | Original, compacta, maximizada ou encaixada no wallpaper, sem bordas. |
| 🖥️ **Vários monitores** | Escolha a tela do jogo ou deixe no automático, que prefere a tela secundária. |
| ⌨️ **Atalho global** | F1 ou a combinação que você escolher. Recolhe e retoma mesmo com outro aplicativo em foco, sem roubar o foco dele. |
| ⏸️ **Pausa ao recolher** | Envia Esc ao jogo, usa a pausa por perda de foco do próprio jogo ou não pausa. |
| 🔇 **Silêncio ao recolher** | Corta o som do jogo enquanto ele está escondido e devolve o volume ao retomar, como no mixer de volume do Windows. |
| 🏞️ **Wallpapers de sessão** | Oito temas prontos, uma animação suave e a opção de usar a sua própria imagem. |
| 🔅 **Brilho ajustável** | Escurece a área do jogo de 0 a 100% para combinar com o tema. |
| 🙈 **Barra de tarefas discreta** | Oculta, se você quiser, o botão do jogo na barra durante a partida. |
| 🧩 **Perfil por jogo** | Cada título guarda as próprias preferências. |
| 🐱 **Gato e teclas** | Um gatinho, ou um quadro simples com as teclas e o mouse, acompanha o que você aperta num canto do jogo ou onde você arrastar na tela. Você escolhe as teclas, a transparência e se ele fica travado. |
| 📺 **Modo para streamers** | Uma janela com fundo de cor sólida para capturar no OBS e recortar com Chroma Key. |
| 🔌 **Iniciar com o Windows** | Abre na bandeja ao ligar o PC, com o atalho e o gato na tela já ativos. |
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
4. **Clique em Jogar.** O SecretSpot abre o jogo, espera a janela dele terminar de carregar e aplica tudo. A partir daí, é só usar **F1** (ou o atalho que você escolheu).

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

- O atalho funciona enquanto o SecretSpot estiver aberto, inclusive minimizado na bandeja.
- Ao retomar com outro aplicativo em foco, o jogo aparece por cima sem tirar o foco dele. **Clique no jogo** para voltar a jogar.
- Se o próprio jogo se minimizou ao perder o foco, o atalho o restaura e o traz para a frente.
- Mudanças de monitor, tamanho ou modo feitas com o jogo recolhido são aplicadas na retomada.
- Ao recolher, o SecretSpot solta as teclas que estavam pressionadas, para o personagem não sair andando sozinho.
- Ao recolher, o som do jogo é cortado, e ao retomar volta no mesmo volume. Veja [Silenciar ao recolher](#silenciar-ao-recolher).

**Pausa ao recolher** (por jogo):

| Opção | O que faz |
| --- | --- |
| **Enviar Esc** *(padrão)* | Manda Esc para o jogo antes de esconder. O efeito depende do jogo, e na maioria abre o menu de pausa. |
| **Pausa do jogo ao perder foco** | Confia na pausa automática do próprio jogo. Ative essa opção dentro do título. |
| **Sem pausa automática** | Só esconde. O jogo segue rodando normalmente. |

> [!TIP]
> Use **Testar atalho** para conferir esse fluxo no jogo que você vai usar.

### Silenciar ao recolher

**Silenciar o jogo ao recolher**, na aba **Sessão**, vem ligado em todos os jogos e pode ser desligado em cada um. O SecretSpot faz o mesmo que o mixer de volume do Windows: silencia só o jogo, e nenhum outro programa.

- Vale também para os processos que o jogo abre, porque alguns tocam o som num processo separado (jogos de RPG Maker MV e MZ, por exemplo).
- Se o jogo abrir um som novo enquanto está escondido, como ao conectar um fone, esse som também fica mudo.
- Ao retomar, só volta o que o SecretSpot silenciou. Se você tinha deixado o jogo mudo no mixer, ele continua mudo.
- O Windows lembra o mudo de cada programa. Se o SecretSpot fechar com o jogo escondido, ele devolve o som na próxima vez que abrir, assim que o jogo tocar de novo.

### Trocar o atalho

Na aba **Sessão**, clique em **Atalho para recolher e retomar** (ou selecione o campo e aperte Enter) e pressione a nova combinação. Ela passa a valer na hora e fica salva.

- **Com Ctrl ou Alt** (e Shift, se quiser), vale quase qualquer tecla: letras, números, teclado numérico, setas, Espaço e as teclas de edição. Exemplos: `Ctrl + Shift + H`, `Alt + 1`.
- **Sozinhas**, só as teclas que não digitam nada: **F1 a F11, F13 a F24, Pause e Scroll Lock**. Assim o atalho não rouba uma letra que você usa em outros programas.
- **Esc** cancela e **Backspace** volta para o F1. O F12 e os atalhos do Windows (Alt+Tab, Alt+F4, Ctrl+Alt+Del) ficam de fora.
- Se outro programa já usar a combinação, o SecretSpot avisa e mantém a anterior.

### 🔔 Bandeja do Windows

Fechar a janela pelo **X** deixa o SecretSpot na bandeja, com o atalho ainda ativo. Pelo ícone da bandeja você pode **Abrir biblioteca**, **Recolher jogo**, **Retomar jogo**, ligar ou desligar **Gato/teclas na tela**, **Travar posição na tela**, **Janela para OBS** e **Iniciar com o Windows**, ou **Sair do SecretSpot**, que devolve a janela do jogo ao estado normal antes de encerrar.

### Iniciar com o Windows

Marque **Iniciar com o Windows, na bandeja**, na aba **Sessão** (ou no menu da bandeja). Ao ligar o PC, o SecretSpot abre só na bandeja, sem janela, com o atalho pronto. Se você deixou o gato ou o quadro na tela, ele já aparece, e a janela para OBS também, se estava aberta.

A opção fica na lista de aplicativos de inicialização do Windows (Configurações → Aplicativos → Inicialização), onde também pode ser desligada. Se você mover o `SecretSpot.exe` de pasta, abra-o uma vez para a entrada apontar para o lugar novo.

## 🐱 Gato e teclas

<div align="center">
<img src="Scenes/Previa-Gato.gif" alt="Gato batendo nas teclas e usando o mouse" width="420">
<img src="Scenes/Previa-Teclas.gif" alt="Quadro com as teclas e o mouse acendendo conforme o uso" width="420">
<br>
<sub>Estilo <b>Gato</b> e estilo <b>Só teclas e mouse</b>.</sub>
</div>

Um quadro que acompanha o que você faz no teclado e no mouse, em dois estilos:

- **Gato**: um gatinho no estilo do meme dos bongôs, com um mouse e um teclado RGB virado para ele. Cada tecla de jogo que você aperta, ele bate com a pata no lugar dela; cada clique aparece no mouse dele.
- **Só teclas e mouse**: a mesma ideia, mais simples e sem o gato. Meio teclado (Esc, 1 a 5, Tab, Q W E R T, Caps, A S D F G, Shift, Z X C V B, Ctrl, Alt e Espaço) e um mouse no mousepad: a tecla acende enquanto está pressionada, os botões acendem no clique e o mouse desliza junto com o seu.

Tudo fica na aba **Gato e teclas**, com **Estilo**, **Tamanho**, **Teclas mostradas**, **Transparência** e **Travar posição**. Há três jeitos de usar:

**No canto do jogo.** Marque **Mostrar no canto do jogo durante a partida**. A opção vale para todos os jogos.

- **Posição no jogo**: quatro cantos dentro do jogo ou ao lado dele, no espaço livre do monitor (se não couber, ele volta para dentro). O tamanho é proporcional à janela.
- **Some junto com o jogo**: o atalho de recolher leva o quadro embora com a janela e o traz de volta com ela. Ele também sai quando o jogo minimiza ou fecha.
- **Só com o jogo em foco**: enquanto você digita em outro programa, ele descansa.
- Não recebe cliques: tudo passa direto para o jogo.

**Na tela, onde você quiser.** Clique em **Mostrar na tela** (ou use **Gato/teclas na tela** na bandeja). O quadro aparece por cima de todas as janelas, mesmo sem jogo aberto. Serve para jogos abertos por fora do SecretSpot ou só para enfeitar a tela.

- **Arraste** com o botão esquerdo para qualquer canto ou monitor. O SecretSpot lembra o lugar na próxima vez.
- **Botão direito** abre um menu para trocar o estilo, o tamanho, a transparência e as teclas, travar a posição, abrir a janela para OBS, abrir o SecretSpot ou tirar o quadro da tela.
- **Travar posição**: depois de arrastar para o lugar certo, trave. Os cliques passam através dele, como no modo dentro do jogo, e ele não sai do lugar por engano. Para destravar, desmarque **Travar posição** na aba ou na bandeja.
- Ele reage ao teclado e ao mouse em qualquer programa e ainda some quando você recolhe um jogo do SecretSpot.
- Enquanto ele está na tela, o do canto do jogo não aparece, para não ficar repetido.

**Numa janela para o OBS.** Clique em **Janela para OBS**. O OBS não consegue capturar o quadro que fica por cima de tudo, então essa é uma janela normal, com o gato ou o quadro sobre uma cor sólida:

1. No OBS, adicione uma fonte **Captura de janela** e escolha **SecretSpot · captura para OBS**.
2. Nos filtros da fonte, adicione **Chroma Key** (ou **Color Key**) com a mesma cor do fundo.
3. Redimensione a janela à vontade: o desenho acompanha. O botão direito troca o fundo entre **verde**, **azul** e **magenta**, para não brigar com as cores do seu jogo ou da sua câmera.

A janela reage ao teclado e ao mouse mesmo com o jogo em foco. Não a minimize: janelas minimizadas não aparecem na captura. O SecretSpot lembra o tamanho, o lugar e a cor.

Vale para todos:

- **Teclas mostradas**: por padrão, W A S D, Espaço, Shift, Ctrl, Alt, Tab, Caps, Esc, Q E R T, F G, Z X C V B e os números. Clique em **Escolher teclas…** para marcar outras no desenho de um teclado completo ou apertando-as no seu teclado: F, E, I, M, setas, teclado numérico, teclas de função. O quadro mostra as escolhidas nas mesmas posições do teclado, aproximando os grupos distantes, e o gato bate em qualquer uma delas. **Padrão do estilo** desfaz a escolha.
- **Transparência**: nenhuma, pouca, média ou muita, no jogo e na tela.
- **Mouse de verdade**: com o cursor visível, o mouse fica no mesmo ponto do cursor dentro do jogo (ou do monitor, na tela). Em jogos em 3D, que escondem o cursor, ele segue o movimento da sua mão e volta ao centro. A **rodinha** acende e mostra o sentido quando você rola, e os **botões laterais** (voltar e avançar) acendem no clique.
- **Prévia** abre uma janela para testar teclado e mouse com o estilo escolhido. **Esc** fecha.

Ele lê teclado e mouse pela Raw Input do Windows, o mesmo canal que os jogos usam, só enquanto está na tela. Nada é gravado, bloqueado ou injetado.

## 🧩 Compatibilidade

O SecretSpot funciona com jogos que rodam **em janela** (com ou sem bordas). Ao abrir um jogo, ele espera a janela terminar de carregar, cerca de 8 segundos, antes de aplicar o perfil. Mexer na janela durante o carregamento derruba alguns jogos, como os feitos em XNA (Celeste, por exemplo). Se você apertar o atalho nesse intervalo, o jogo é recolhido assim que o carregamento terminar.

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
<summary><b>Aparece "F1 está em uso por outro programa"</b></summary>

Outro programa já usa essa combinação como atalho global. [Troque o atalho](#trocar-o-atalho) na aba **Sessão**, feche o outro programa ou use **Recolher jogo** e **Retomar jogo** pela bandeja.
</details>

<details>
<summary><b>O atalho recolhe, mas o jogo continua rodando</b></summary>

Teste a opção **Enviar Esc** e veja o que a tecla faz nesse jogo. Se ele tiver pausa ao perder o foco, ative-a e escolha **Pausa do jogo ao perder foco**.
</details>

<details>
<summary><b>O jogo ficou sem som</b></summary>

Abra o SecretSpot: ele devolve o som que silenciou assim que o jogo tocar de novo. Se continuar mudo, abra o mixer de volume do Windows (botão direito no ícone de som → **Mixer de volume**) e ative o som do jogo. Para não silenciar um jogo, desmarque **Silenciar o jogo ao recolher** na aba **Sessão**.
</details>

<details>
<summary><b>O OBS não mostra o gato</b></summary>

Use **Janela para OBS** e capture essa janela com **Captura de janela**, não o quadro que fica por cima de tudo. Ela precisa estar aberta e não minimizada (pode ficar atrás de outras janelas).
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
| `settings.xml` | Perfis por jogo, jogos adicionados pelo executável, jogo selecionado, pasta da Steam, wallpaper personalizado, atalho escolhido e preferências do gato e das teclas, inclusive onde você deixou o quadro na tela e a janela para OBS. |
| `window.xml` · `taskbar.xml` · `floating.xml` | Estados temporários usados para recuperar a janela do jogo após uma interrupção. |
| `audio.xml` | Temporário: quais sons o SecretSpot silenciou, para devolvê-los se ele fechar com o jogo escondido. |
| `error.log` | Detalhes de erros inesperados. O SecretSpot avisa uma vez e continua aberto. |

A opção **Iniciar com o Windows** grava uma entrada em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, apagada ao desmarcar.

O SecretSpot não usa internet, não coleta dados e não pede login: ele conversa apenas com o cliente Steam instalado e com os jogos que você abre.

## 🔧 Compilar a partir do código

Não precisa de Visual Studio: o compilador C# do .NET Framework já vem no Windows.

```powershell
git clone https://github.com/ViniciusNoetzold/SecretSpot.git
cd SecretSpot
.\build.cmd
```

O executável portátil, com todas as artes embutidas, sai em `dist\SecretSpot.exe`. Para outro nome, passe o caminho: `.\build.cmd "dist\SecretSpot-teste.exe"`.

Para rodar os testes automáticos:

```powershell
.\test.cmd
```

Eles compilam o código do programa junto com `tests\Checks.cs` e conferem as regras do atalho, a gravação e leitura das configurações (inclusive de versões antigas), o teclado e a montagem do quadro com qualquer escolha de teclas, a posição do overlay, o desenho do gato e do quadro, o seletor de teclas, a árvore de processos e as chamadas de áudio usadas para silenciar o jogo, a inicialização com o Windows e a versão do executável.

Cada push e pull request é compilado e testado no [GitHub Actions](https://github.com/ViniciusNoetzold/SecretSpot/actions/workflows/build.yml) num Windows de verdade: `build.cmd` (C# 5, avisos tratados como erro), `test.cmd` e `tests\smoke.ps1`, que abre o `SecretSpot.exe` três vezes por alguns segundos, com configurações diferentes (primeira abertura, na bandeja com o quadro travado e a janela para OBS, e o gato na tela fora do monitor), e falha se ele fechar sozinho ou registrar um erro. O `SecretSpot.exe` de cada execução fica nos artefatos dela, e ao publicar um release o workflow `release.yml` compila, testa e anexa o executável. Se as notas do release tiverem o texto `__SHA256__`, ele é trocado pelo SHA256 do executável anexado.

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
| `ShortcutKeys.cs` | Regras e nomes do atalho de recolher e retomar. |
| `GameAudio.cs` | Silencia e devolve o som do jogo pelas sessões de áudio do Windows. |
| `Startup.cs` | Entrada de inicialização com o Windows. |
| `CatArt.cs` · `BoardArt.cs` · `KeyLayout.cs` · `CatInput.cs` · `CatOverlay.cs` | Desenho do gato e do quadro de teclas, teclado completo, leitura de teclado e mouse, animação, janela sobre o jogo ou na tela e prévia. |
| `KeyPicker.cs` · `StreamWindow.cs` | Seletor das teclas mostradas e janela de captura para OBS. |
| `sources.rsp` · `build.cmd` · `test.cmd` · `tests\` | Lista de fontes, compilação, testes automáticos e o teste que abre o programa. |

</details>

## 🎨 Créditos das artes

O gato e o quadro de teclas são desenhados em código (`CatArt.cs` e `BoardArt.cs`), sem imagens de terceiros, em homenagem ao meme Bongo Cat, criado por [DitzyFlama](https://twitter.com/DitzyFlama) sobre um desenho de [StrayRogue](https://twitter.com/StrayRogue). Os temas e o wallpaper da interface foram gerados com o ImageGen integrado. As molduras usam magenta puro para marcar onde o jogo entra, e o SecretSpot recorta essa cor ao montar a cena. Os prompts de cada arte estão em [Scenes/README.md](Scenes/README.md).

## 🤝 Contribuindo

Encontrou um jogo que não se comporta bem ou tem uma ideia de tema? Abra uma [issue](https://github.com/ViniciusNoetzold/SecretSpot/issues) contando o jogo, o modo de janela e o que aconteceu. Pull requests são bem-vindos.

## 📜 Licença

Distribuído sob a [licença MIT](LICENSE). Você pode usar, copiar, modificar e redistribuir o SecretSpot livremente, inclusive em projetos comerciais, desde que mantenha o aviso de copyright e a licença.

<div align="center">
<br>
<sub>Feito para quem quer jogar no seu cantinho secreto. 🌙</sub>
</div>
