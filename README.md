# SecretSpot

Gerenciador de janelas para jogos instalados pela Steam no Windows. O SecretSpot aplica um perfil de vídeo por jogo, posiciona a janela no monitor escolhido e oferece um atalho para recolher e retomar a sessão. A partida continua na janela do próprio jogo.

## Requisitos

- Windows 10 ou 11 com .NET Framework 4.8.
- Cliente Steam instalado e acesso aos jogos pela conta conectada na Steam.
- Pelo menos um jogo instalado para iniciar uma partida. As prévias de wallpaper também abrem com a biblioteca vazia.

## Primeira partida

1. Abra `SecretSpot.exe`. Baixe o executável em **Releases** no GitHub ou compile com `build.cmd`, que o gera em `dist`.
2. Selecione um jogo na biblioteca. Se ele não aparecer, use **Atualizar**. Para usar outro local, clique em **Pasta da Steam** e informe a pasta da Steam ou da biblioteca que contém `steamapps`.
3. Na aba **Sessão**, escolha **Janela do jogo**, **Monitor do jogo** e, nos modos compactos, **Tamanho da tela**. **Auto · tela secundária** escolhe a primeira tela secundária disponível e usa a principal quando só há uma.
4. Em **Wallpaper do jogo**, escolha um tema, o brilho e, se quiser, veja **Prévia do tema**. **Sem wallpaper** deixa a janela do jogo sobre o ambiente normal do Windows.
5. Clique em **Jogar**. O SecretSpot pede a abertura ao cliente Steam e aguarda a janela do jogo. Se o título já estiver aberto e for identificado, o SecretSpot pode aproveitar a janela que está em execução.
6. Use **F1** para recolher e **F1** de novo para exibir a mesma janela. Clique nela quando quiser voltar a controlar o jogo.

## Modos de janela

| Modo | O que faz |
| --- | --- |
| **Janela original** | Respeita o modo de vídeo e as dimensões do jogo, dentro dos limites do monitor escolhido. |
| **Compacta** | Usa o tamanho selecionado e centraliza a janela na área útil do monitor. |
| **Maximizada** | Ajusta a janela à área útil do monitor escolhido. |
| **Compacta no wallpaper** | Posiciona a janela sem bordas na abertura ou na área de jogo da arte. Com **Sem wallpaper**, aplica um enquadramento compacto. |

Em **Compacta no wallpaper**, **Preencher abertura** usa o maior tamanho que cabe na composição respeitando a proporção. Os tamanhos **1600 × 900**, **1280 × 720**, **960 × 540**, **800 × 450**, **640 × 360** e **480 × 270** são 16:9. **800 × 600** e **640 × 480** são 4:3. Esses valores descrevem a área da janela. O jogo controla a resolução interna de renderização e pode impor um tamanho mínimo.

## Recolher, pausar e retomar

**F1** é o atalho global enquanto o SecretSpot está em execução, inclusive quando a biblioteca está recolhida na bandeja. Ele controla a janela do jogo acompanhado pelo SecretSpot. Quando outro aplicativo tem o foco, a retomada procura mostrar o jogo por cima, na mesma posição, sem tirar o foco desse aplicativo. Clique na janela do jogo para jogar. Se o próprio jogo se minimizou ao perder o foco, F1 o restaura e o traz para frente. Alterações de monitor, tamanho ou modo feitas com o jogo recolhido são aplicadas na retomada. **Retomar jogo** na bandeja também permite a ativação da janela quando o Windows exige.

A preferência **Pausa ao recolher** fica no perfil de cada jogo.

| Opção | Comportamento |
| --- | --- |
| **Enviar Esc** | Padrão dos perfis novos. Envia Esc diretamente à janela do jogo antes de recolher. O jogo determina o efeito da tecla. |
| **Pausa do jogo ao perder foco** | Usa o comportamento de pausa que o próprio jogo oferece ao perder o foco. Ative essa opção dentro do título quando disponível. |
| **Sem pausa automática** | Recolhe a janela e deixa a sessão seguir o comportamento normal do jogo em segundo plano. |

O SecretSpot tenta soltar as teclas de jogo pressionadas ao recolher. Quando Esc abre a pausa, você pode fechá-la no próprio jogo depois da retomada. Use **Testar atalho** para validar esse fluxo no título que você vai jogar.

**Ocultar botão do jogo na barra de tarefas** é uma opção por título aplicada durante a partida. O SecretSpot procura devolver o botão ao desmarcar a opção ou encerrar a sessão.

### Bandeja do Windows

- **Abrir biblioteca** mostra o SecretSpot. Um clique duplo no ícone também abre a biblioteca.
- **Recolher jogo** e **Retomar jogo** controlam a janela quando há uma sessão.
- Fechar a biblioteca pelo **X** recolhe o SecretSpot para a bandeja. **Sair do SecretSpot** encerra o aplicativo e tenta devolver a janela do jogo ao estado em que o Windows pode abri-la diretamente.
- Para trocar de versão, encerre a instância atual com **Sair do SecretSpot** e abra o executável novo. O app usa uma instância por sessão do Windows.

## Wallpapers e monitores

### Durante a partida

- **Lago azul** e **Vale verde** são paisagens contínuas. A transição nas bordas da área de jogo usa a própria imagem de fundo.
- **Escuro em movimento** usa uma animação suave desenhada pelo app.
- **Janela**, **Quarto**, **Floresta** e **TV retrô · 4:3** posicionam o jogo na abertura da arte. Na Floresta, parte da vegetação pode aparecer sobre as bordas da janela.
- **Minha imagem** aceita PNG, JPG, JPEG ou BMP. Use **Escolher imagem…** para substituir a imagem. O SecretSpot guarda o caminho do arquivo, então mantenha-o acessível enquanto quiser usar o tema.
- **Brilho da área do jogo** controla o escurecimento de 0 a 100% no perfil. Nos fundos contínuos, o efeito acompanha os tons da imagem.
- **Sem wallpaper** usa o ambiente de trabalho normal. **Prévia do tema** mostra a composição configurada no monitor do jogo quando há uma arte selecionada.

O papel de parede da partida fica atrás das outras janelas e restrito ao monitor do jogo. Ele pode continuar visível ao recolher a partida. A quantidade de telas selecionada em **Monitores da prévia** vale para a prévia panorâmica separada.

### Prévia panorâmica

Na aba **Sessão**, use **Trocar wallpaper** para escolher a imagem e **Monitores da prévia** para escolher uma, duas ou três telas disponíveis. Clique em **Prévia** para ver a imagem contínua distribuída pelas telas. **Esc** fecha essa prévia e volta à biblioteca. A imagem escolhida também fica disponível em **Minha imagem**.

## Compatibilidade com jogos Steam

O SecretSpot procura jogos instalados nas bibliotecas da Steam e acompanha a janela do processo do jogo. A compatibilidade varia conforme o modo de vídeo, as dimensões mínimas da janela, a forma como o título abre seus processos e o suporte a comandos de pausa em segundo plano. Jogos com tela cheia exclusiva podem exigir que o modo janela seja escolhido dentro do jogo antes de usar um perfil gerenciado.

### BattleBlock Theater

Para **BattleBlock Theater** (App ID Steam `238460`), **Compacta**, **Maximizada** e **Compacta no wallpaper** preparam a preferência do jogo para abrir em janela antes de iniciar pela Steam. Quando a janela aparece, o SecretSpot aplica o monitor e as dimensões do perfil. Feche o jogo por completo e clique em **Jogar** no SecretSpot para aplicar a configuração de lançamento.

Quando a preferência está ambígua ou indisponível para gravação, o SecretSpot solicita o modo janela à Steam com `-windowed` nessa abertura. O resultado depende de como o cliente e o jogo recebem a opção. O suporte do estúdio também orienta usar esse parâmetro nas opções de lançamento do título. [Suporte oficial de BattleBlock Theater](https://support.thebehemoth.com/hc/en-us/articles/201627999-My-game-won-t-boot-crashes-at-boot-or-boots-to-a-black-screen-What-should-I-do).

O modo janela aplicado pode continuar gravado nas preferências do jogo após o encerramento. **Janela original** usa o modo atualmente salvo no jogo. Para voltar à tela cheia, ajuste o modo de vídeo dentro do BattleBlock Theater.

### DISTRAINT

Para **DISTRAINT** (App ID Steam `395170`), os modos gerenciados também preparam a preferência de vídeo para **Janela** antes do lançamento, com o jogo fechado. Se ele já estiver em tela cheia, feche-o e inicie pelo SecretSpot. Você também pode usar **Opções → Vídeo → Modo tela → Janela** dentro do jogo e depois escolher **Mostrar jogo** no SecretSpot para reaplicar o perfil.

## Solução de problemas

| Sintoma | O que verificar |
| --- | --- |
| O jogo não aparece na biblioteca | Confirme que está instalado pela Steam e use **Atualizar**. Se a biblioteca fica em outro disco, indique-a em **Pasta da Steam**. |
| O jogo abre em tela cheia ou insiste em outro tamanho | Selecione modo janela nas opções de vídeo do jogo, feche-o e tente iniciá-lo pelo SecretSpot com um perfil compacto. Consulte as instruções específicas acima para BattleBlock Theater e DISTRAINT. |
| F1 aparece como indisponível | Outro programa pode já estar usando o atalho global. Use **Recolher jogo** e **Retomar jogo** na bandeja. |
| F1 recolhe, mas o jogo continua rodando | Teste **Enviar Esc** e verifique o que a tecla faz nesse título. Se ele oferece pausa ao perder o foco, ative-a no jogo e selecione **Pausa do jogo ao perder foco** no perfil. |
| A janela volta por cima, mas o controle ainda está no outro aplicativo | Clique dentro da janela do jogo. Esse é o fluxo esperado quando F1 é usado com outro aplicativo em foco. |
| Uma sessão ficou recolhida depois de o SecretSpot fechar inesperadamente | Reabra o SecretSpot. Ele tenta restaurar a janela se o mesmo processo do jogo ainda estiver ativo. |
| O wallpaper personalizado sumiu | Em **Wallpaper do jogo → Minha imagem**, use **Escolher imagem…** e indique um arquivo que continue acessível. |
| O app mantém a versão anterior em execução | Abra a bandeja, escolha **Sair do SecretSpot** e inicie o novo `SecretSpot.exe`. |

## Preferências e recuperação

O aplicativo usa a pasta `%LOCALAPPDATA%\SecretSpot` do usuário. Abra esse caminho pelo Explorador de Arquivos.

| Arquivo | Conteúdo |
| --- | --- |
| `settings.xml` | Perfil por App ID, jogo selecionado, pasta da Steam, caminho do wallpaper personalizado e quantidade de monitores da prévia. |
| `window.xml` | Estado temporário para recuperar a janela recolhida após uma interrupção do SecretSpot. |
| `taskbar.xml` | Estado temporário para restaurar o botão do jogo na barra de tarefas. |
| `floating.xml` | Estado temporário para devolver a ordem da janela ao encerrar o app ou recuperar uma sessão anterior. |
| `error.log` | Detalhes de erros inesperados. O SecretSpot avisa uma vez e continua em execução. |

O SecretSpot valida o identificador e o processo da janela antes de aplicar um registro de recuperação. A nova versão lê os perfis dessa mesma pasta ao trocar de executável.

## Compilar no Windows

Execute na raiz do projeto.

```powershell
.\build.cmd
```

O script usa o compilador C# do .NET Framework incluído no Windows. Ele gera `dist\SecretSpot.exe` e incorpora as artes no executável portátil. Para compilar com outro nome, use um caminho de saída existente.

```powershell
.\build.cmd "dist\SecretSpot-teste.exe"
```

## Código e artes

Os pontos de entrada estão em `Program.cs` e `DesktopSession.cs`. `MainForm.cs` contém a interface WinForms. `SteamCatalog.cs` faz a descoberta e o acionamento da Steam, e `WindowInterop.cs` e `GameInput.cs` cuidam da janela e dos comandos de teclado do jogo.

Os cenários ficam em `Scenes`. O SecretSpot remove a cor de recorte das artes com abertura e desenha a composição no tamanho físico do monitor. [Artes e prompts de geração](Scenes/README.md).

O arquivo `Wallpaper.png` foi gerado com o ImageGen integrado usando este prompt.

> Wide 16:9 desktop wallpaper for SecretSpot, game session utility. Photorealistic, quiet dusk mountain ridge and still alpine lake, viewed from a low bank. Deep muted plum shadows, lavender clouds, a thin amber horizon and a subtle reflection. Put the strongest warm light and detail on the right half. Keep the left half darker and quiet behind application text. Natural, tactile, subtle film grain, well-defined near-dark tones. No lettering, logos, people, buildings, or UI.
