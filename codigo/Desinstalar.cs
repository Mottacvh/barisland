using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace BarIsland;

/// <summary>Remove o programa. Apaga só os arquivos que vieram com ele, nunca a pasta inteira.</summary>
public static class Desinstalar
{
    const string Lista = "arquivos.txt"; // criada na compilação, com o nome de cada arquivo do programa

    /// <summary>Atalhos da área de trabalho e do menu Iniciar que abrem este programa.</summary>
    public static int Atalhos(IEnumerable<string> pastas, string exe)
    {
        int n = 0;
        foreach (var p in pastas.Where(Directory.Exists))
            foreach (var arq in Directory.EnumerateFiles(p, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 3 }))
                try
                {
                    dynamic a = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(arq);
                    if (!string.Equals((string)a.TargetPath, exe, StringComparison.OrdinalIgnoreCase)) continue;
                    File.Delete(arq); n++;
                }
                catch (Exception) { } // atalho estragado ou protegido: deixa como está
        return n;
    }

    /// <summary>
    /// Deixa um ajudante esperando o programa fechar para apagar os arquivos, porque ele não consegue apagar a si mesmo.
    /// Devolve false se não souber quais arquivos são dele; nesse caso, não apaga nada.
    /// </summary>
    public static bool Apagar(string pasta, string exe, string[] dados)
    {
        pasta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pasta));
        string lista = Path.Combine(pasta, Lista);
        if (!File.Exists(lista) || !File.Exists(Path.Combine(pasta, exe))) return false;
        // Só nomes simples, sempre dentro da pasta do programa
        var nomes = File.ReadAllLines(lista).Select(x => x.Trim().Replace('/', '\\')).Where(x => x.Length > 0)
            .Where(x => !Path.IsPathRooted(x) && !x.Contains("..") && x.IndexOfAny(new[] { '%', '*', '?', '"', '&', '|', '<', '>', '^', ':' }) < 0).Distinct().ToList();
        if (!nomes.Contains(exe, StringComparer.OrdinalIgnoreCase)) return false;

        var s = new StringBuilder("@echo off\r\ncd /d \"%BARISLAND_PASTA%\" || exit /b\r\nset n=0\r\n:espera\r\n");
        s.Append($"del /f /q \"{exe}\" >nul 2>nul\r\nif not exist \"{exe}\" goto apaga\r\nset /a n+=1\r\nif %n% geq 40 exit /b\r\nping -n 2 127.0.0.1 >nul\r\ngoto espera\r\n:apaga\r\n");
        foreach (var x in nomes) s.Append($"del /f /q \"{x}\" >nul 2>nul\r\n");
        s.Append($"del /f /q \"{Lista}\" >nul 2>nul\r\n");
        // rd sem /s só remove pasta vazia: o que for da pessoa fica
        foreach (var d in nomes.Select(Path.GetDirectoryName).Where(d => d.Length > 0).Distinct().OrderByDescending(d => d.Length)) s.Append($"rd \"{d}\" >nul 2>nul\r\n");
        for (int i = 0; i < dados.Length; i++) s.Append($"del /f /q \"%BARISLAND_DADOS{i}%\\config.json\" \"%BARISLAND_DADOS{i}%\\config.json.tmp\" >nul 2>nul\r\nrd \"%BARISLAND_DADOS{i}%\" >nul 2>nul\r\n");
        s.Append("cd /d \"%TEMP%\"\r\nrd \"%BARISLAND_PASTA%\" >nul 2>nul\r\n(goto) 2>nul & del \"%~f0\"\r\n");
        string cmd = Path.Combine(Path.GetTempPath(), $"barisland-{Guid.NewGuid():N}.cmd");
        File.WriteAllText(cmd, s.ToString(), new UTF8Encoding(false));

        // Os caminhos vão como variáveis, para acentos e símbolos no nome da pasta não atrapalharem
        var p = new ProcessStartInfo("cmd.exe", $"/d /c \"\"{cmd}\"\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() };
        p.Environment["BARISLAND_PASTA"] = pasta;
        for (int i = 0; i < dados.Length; i++) p.Environment["BARISLAND_DADOS" + i] = dados[i];
        Process.Start(p);
        return true;
    }
}
