![BarIsland](imagens/capa.png)

# BarIsland

[Português](README.md) | **English**

A customizable taskbar for Windows 11, with a notch or a dynamic island at the top of the screen. The app itself is in Brazilian Portuguese only, for now.

![Taskbar](imagens/barra.png)

![Settings](imagens/painel.png)

## Features

**Taskbar**
- Bottom, top, left or right, and you can drag it with the mouse
- Size, rounded corners (even one by one), spacing, border and transparency
- Solid color, gradient, rainbow, time of day or album cover colors
- Ready-made styles, plus your own, which you can export and import
- Pinned apps, auto-hide, window previews and extra buttons

**Effects**
- Icons that grow one by one or in a wave
- On click: jump, pulse, spin or confetti
- Shadow, neon, light sweep and rainbow border

![Effects](imagens/efeitos.png)

**Notch or dynamic island**
- Music controls, clock, stopwatch, timer, notes, reminders and system usage
- The island grows by itself when the song or the volume changes, or when you plug in the charger

![Dynamic island](imagens/ilha.png)

## Install

1. Download `BarIsland.zip` from [Releases](../../releases/latest).
2. Extract the whole file and run `BarIsland.exe` inside the `BarIsland` folder. Keep it in that folder.
3. In the settings window, turn on **Usar a barra nova** (use the new bar).
4. To start it with Windows, click **Sim, abrir junto com o Windows**.

Requires 64-bit Windows 11. Nothing else to install. Windows may show a "Windows protected your PC" warning, because the app has no paid digital signature.

## Go back to the Windows taskbar

Right-click an empty part of the bar and choose **Voltar para a barra do Windows**. If the app is force-closed, the original taskbar comes back by itself.

## Uninstall

In the settings window, use **Geral > Desinstalar o BarIsland**. It restores the Windows taskbar, deletes only its own files and asks whether to keep your notes and settings.

## Limitations

- Main monitor only.
- Tray icons are not on the bar. The `^` arrow opens them.
- No unread badges on icons.
- Tested only on Windows 11 26H2.

## Privacy

Notes and settings stay on your PC. The app sends nothing over the internet.

## Build

With the [.NET 9 SDK](https://dotnet.microsoft.com/download):

```
dotnet publish codigo -c Release -r win-x64 --self-contained true -o publicar/BarIsland
```

## License

[MIT](LICENSE)
