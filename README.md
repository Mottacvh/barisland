![BarIsland, programa para personalizar a barra de tarefas do Windows 11](imagens/capa.png)

# BarIsland: personalize a barra de tarefas do Windows 11

**Português** | [English](README.en.md)

Programa grátis e de código aberto para **personalizar a barra de tarefas do Windows 11**: mude a cor, deixe transparente, arredonde os cantos, centralize, coloque efeitos e mova para qualquer lado da tela. Também traz um **notch** ou uma **ilha dinâmica (Dynamic Island) para Windows**, com música, relógio, timer e notas.

![Barra de tarefas do Windows 11 arredondada](imagens/barra.png)

![Painel para personalizar a barra de tarefas](imagens/painel.png)

## O que faz

**Barra**
- Embaixo, em cima, na esquerda ou na direita, e dá para arrastar com o mouse
- Tamanho, arredondamento (até canto por canto), espaço, contorno e transparência
- Cor fixa, degradê, arco-íris, por horário ou pela capa da música
- Janela de cores própria, com a barra mudando ao vivo e conta-gotas
- Estilos prontos, e você pode salvar os seus
- Exportar um estilo para um arquivo e importar o de outra pessoa
- Fixar programas (dá para arrastar para cima da barra) e ocultar sozinha
- Miniaturas das janelas abertas
- Botões extras: visão de tarefas, lixeira, música e mostrar a área de trabalho

**Efeitos**
- Ícones que crescem sozinhos ou em onda
- Ao clicar: pular, pulsar, girar ou confete
- Sombra ou brilho colorido em volta da barra, reflexo de luz e contorno arco-íris
- Três jeitos de aparecer e sumir, com a velocidade que você quiser

![Efeitos da barra: confete, onda e neon](imagens/efeitos.png)

**Notch**
- Música, com capa, controles e volume
- Relógio, cronômetro e timer
- Notas, tarefas e lembretes
- CPU, memória, bateria, disco e atalhos

**Ilha dinâmica** (no lugar do notch)
- Pílula solta do topo, com tamanho, cor e distância próprios
- Mostra a capa da música, ondas em movimento e o tempo do timer ao lado da hora
- Cresce sozinha ao trocar de música, mudar o volume e ligar ou tirar o carregador

![Ilha dinâmica no Windows 11](imagens/ilha.png)

![Notch](imagens/notch.png)

## Como instalar

1. Baixe o `BarIsland.zip` em [Releases](../../releases/latest).
2. Extraia o arquivo inteiro e, dentro da pasta `BarIsland`, abra o `BarIsland.exe`. Não tire ele da pasta.
3. No painel, ligue **Usar a barra nova**.
4. Para a barra abrir sozinha ao ligar o computador, ligue também **Iniciar junto com o Windows**, logo abaixo.

Precisa do Windows 11 de 64 bits. Não precisa instalar mais nada.

O Windows pode mostrar o aviso "O Windows protegeu o computador", porque o programa não tem assinatura digital paga. Se preferir, confira o código e compile você mesmo.

## Como voltar à barra do Windows

Clique com o botão direito numa parte vazia da barra e escolha **Voltar para a barra do Windows**. Se o programa for encerrado à força, a barra original volta sozinha.

## Como desinstalar

No painel, use **Geral > Desinstalar o BarIsland**. Ele devolve a barra do Windows, apaga só os próprios arquivos e pergunta se você quer guardar suas notas e configurações.

## Atalhos

- `Ctrl+Alt+B` esconde ou mostra a barra
- `Ctrl+Alt+N` abre o notch

## Limitações

- Aparece só no monitor principal.
- Os ícones perto do relógio não ficam na barra. A setinha `^` abre a janelinha deles.
- Não mostra o número de mensagens nos ícones.
- Testado só no Windows 11 26H2.

## Privacidade

As notas e configurações ficam só no seu PC. O programa não envia nada pela internet.

## Compilar

Com o [SDK do .NET 9](https://dotnet.microsoft.com/download):

```
dotnet publish codigo -c Release -r win-x64 --self-contained true -o publicar/BarIsland
```

## Licença

[MIT](LICENSE)
