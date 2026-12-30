![Pulse 7.4 Beta — Overlays para osu!](pulse.svg)

<p align="center"><a href="https://github.com/Muge18/Pulse/releases/tag/v7.4-beta"><b>Baixar para Windows</b></a>　 ·　 <a href="Guia.txt">Guia completo</a>　 ·　 <a href="https://github.com/Muge18/Pulse/issues">Reportar um problema</a></p>

## Do replay ao clipe vertical

Monte um HUD para **osu!stable ou osu!lazer** e leve a cena ao OBS. Comece com um preset ou misture peças da galeria. O Pulse salva cada composição no seu PC.

| Para lives em 16∶9 | Para vídeos em 9∶16 |
| --- | --- |
| Combine perfil, HP, PP, teclas e Hit Error. Reserve espaço para câmera e chat. | Mova o jogo e a câmera, escolha a capa e confira o espaço para legendas. |
| **1920 × 1080** | **1080 × 1920** |

![Galeria de componentes do Pulse com dados de exemplo](shelf73.png)

## Primeira cena

1. Baixe o instalador na [versão 7.4 Beta](https://github.com/Muge18/Pulse/releases/tag/v7.4-beta). Feche versões anteriores e abra o instalador.
2. Inicie um dos clientes do osu! e abra **Pulse Beta**. Escolha **Horizontal** ou **Vertical**.
3. Em **OBS**, copie o endereço para uma fonte de navegador ou use a montagem pelo WebSocket. Deixe o Pulse aberto durante a transmissão.

| Fonte | Endereço local |
| --- | --- |
| Horizontal | `http://127.0.0.1:27419/horizontal` |
| Vertical | `http://127.0.0.1:27419/overlay` |

No vertical, coloque as capturas de jogo e câmera **abaixo** da fonte de navegador. Reaplique a montagem quando mudar a posição ou o tamanho dessas áreas.

## Antes da live

- Use Windows x64 com WebView2 Runtime e .NET Framework 4.8. O instalador inclui o .NET 8. Esta beta não tem assinatura digital do Windows.
- O Pulse lê dados do processo do jogo. Atualizações do osu! podem afetar essa leitura. Teste uma partida ou replay antes de transmitir.
- O HUD pode exibir apelido, avatar e estatísticas na live. Confira a prévia. Recursos online, como perfis, ranking e pedidos da Twitch, usam serviços externos.
- A atualização opcional por pasta requer um pacote assinado pelo projeto. Para atualizar manualmente, use a seção Releases.

## Encontrou um bug?

Informe o cliente, o formato, o preset e os passos para reproduzir. Em **7.4 Beta → Exportar diagnóstico**, você pode gerar um relatório local. Revise qualquer anexo antes de publicar. Remova nomes, senhas, caminhos pessoais e mensagens privadas.

## Compilar

No Windows com SDK .NET 8, execute na raiz do projeto.

```powershell
dotnet publish Pulse.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o release
.\build.ps1
```

O script monta o instalador com o compilador do .NET Framework. A chave em `public.xml` é pública e serve para verificar atualizações.

Projeto independente, sem afiliação oficial com osu! ou OBS. [GPL-3.0-or-later](COPYING.txt). Consulte os [créditos e referências técnicas](Guia.txt) e a [licença do rosu-pp](LICENSE-rosu.txt).
