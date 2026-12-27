using System;
using System.IO;
using Microsoft.Win32;

namespace BarIsland;

/// <summary>Abrir o programa junto com o Windows.</summary>
public static class ComWindows
{
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    // Aqui o Windows anota o que a pessoa desligou no Gerenciador de Tarefas (primeiro byte ímpar = desligado)
    const string Aprovado = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    internal static string Nome = "BarIsland";

    static string Comando => $"\"{Environment.ProcessPath}\" --quieto";

    static bool Bloqueado
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Aprovado); return k?.GetValue(Nome) is byte[] { Length: > 0 } b && b[0] % 2 == 1; }
    }

    public static bool Ligado
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(Run); return k?.GetValue(Nome) != null && !Bloqueado; }
    }

    public static void Ligar(bool sim)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Run))
            if (sim) k.SetValue(Nome, Comando); else k.DeleteValue(Nome, false);
        using var a = Registry.CurrentUser.OpenSubKey(Aprovado, true);
        a?.DeleteValue(Nome, false);
    }

    /// <summary>Se a pessoa mudou o programa de pasta, corrige o caminho. Não liga nada que esteja desligado.</summary>
    public static void Consertar()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Run, true);
            if (k?.GetValue(Nome) is not string v || v == Comando) return;
            string antigo = v.StartsWith('"') ? v[1..].Split('"')[0] : v.Split(" --")[0];
            if (!File.Exists(antigo)) k.SetValue(Nome, Comando);
        }
        catch (Exception x) when (x is UnauthorizedAccessException or IOException or System.Security.SecurityException) { }
    }
}
