# Minha Barra

Uma barra de tarefas personalizável para o Windows 11, com um notch no topo da tela.

![Barra](imagens/barra.png)

![Painel](imagens/painel.png)

## O que faz

**Barra**
- Embaixo, em cima, na esquerda ou na direita, e dá para arrastar com o mouse
- Tamanho, arredondamento (até canto por canto), espaço, contorno e transparência
- Cor fixa, degradê, arco-íris, por horário ou pela capa da música
- Estilos prontos, e você pode salvar os seus
- Fixar programas, ocultar sozinha e ícones que crescem com o mouse

**Notch**
- Música, com capa, controles e volume
- Relógio, cronômetro e timer
- Notas, tarefas e lembretes
- CPU, memória, bateria, disco e atalhos

![Notch](imagens/notch.png)

## Como instalar

1. Baixe o `MinhaBarra.zip` em [Releases](../../releases/latest).
2. Extraia para uma pasta e abra o `MinhaBarra.exe`.
3. No painel, ligue **Usar a barra nova**.

Precisa do Windows 11 de 64 bits. Não precisa instalar mais nada.

O Windows pode mostrar o aviso "O Windows protegeu o computador", porque o programa não tem assinatura digital paga. Se preferir, confira o código e compile você mesmo.

## Como voltar à barra do Windows

Clique com o botão direito numa parte vazia da barra e escolha **Voltar para a barra do Windows**. Se o programa for encerrado à força, a barra original volta sozinha.

Para remover, use **Geral > Restaurar a barra original**, desligue **Iniciar junto com o Windows**, feche o programa e apague a pasta. As configurações ficam em `%APPDATA%\MinhaBarra`.

## Atalhos

- `Ctrl+Alt+B` esconde ou mostra a barra
- `Ctrl+Alt+N` abre o notch

## Limitações

- Aparece só no monitor principal.
- Os ícones perto do relógio não ficam na barra. A setinha `^` abre a janelinha deles.
- Não mostra miniaturas das janelas nem o número de mensagens nos ícones.
- Testado só no Windows 11 26H2.

## Privacidade

As notas e configurações ficam só no seu PC. O programa não envia nada pela internet.

## Compilar

Com o [SDK do .NET 9](https://dotnet.microsoft.com/download):

```
dotnet publish codigo -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publicar
```

## Licença

[MIT](LICENSE)
