using System;
using System.Diagnostics;

namespace MinhaBarra;

public static class Inicio
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--guarda") { Vigiar(int.Parse(args[1])); return; }
        // As janelas são pequenas: desenhar pelo processador gasta bem menos memória que abrir a placa de vídeo
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }

    // Vigia: se o programa for encerrado à força, devolve a barra do Windows. Não carrega a interface.
    static void Vigiar(int pid)
    {
        try { Process.GetProcessById(pid).WaitForExit(); } catch (ArgumentException) { }
        var c = Config.Carregar();
        if (c.Dock.OcultarAntes != null) Barra.Devolver(c);
    }
}
