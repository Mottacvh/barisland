using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MinhaBarra;

public class Janela
{
    public IntPtr H;
    public string Titulo, Aumid, Exe;
    public bool Pacote;
    /// <summary>O que abrir para iniciar outra janela deste programa.</summary>
    public string Alvo => Pacote ? @"shell:AppsFolder\" + Aumid : Exe;
}

/// <summary>Janelas abertas, do jeito que a barra de tarefas enxerga.</summary>
public static class Janelas
{
    const string Explorer = "Microsoft.Windows.Explorer";
    static readonly Dictionary<IntPtr, (uint pid, string aumid, string exe, bool pacote)> conhecidas = new();

    public static List<Janela> Listar()
    {
        var l = new List<Janela>();
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h)) return true;
            int ex = Barra.GetWindowLong(h, -20);
            bool app = (ex & 0x40000) != 0;
            if (!app && ((ex & 0x80) != 0 || (ex & 0x08000000) != 0 || GetWindow(h, 4) != IntPtr.Zero)) return true;
            DwmGetWindowAttribute(h, 14, out int oculta, 4);
            if (oculta != 0) return true;
            var sb = new StringBuilder(256);
            GetWindowText(h, sb, 256);
            if (sb.Length == 0) return true;
            var d = Dono(h);
            if (d.exe == null) return true;
            l.Add(new Janela { H = h, Titulo = sb.ToString(), Aumid = d.aumid, Exe = d.exe, Pacote = d.pacote });
            return true;
        }, IntPtr.Zero);
        return l;
    }

    static (uint pid, string aumid, string exe, bool pacote) Dono(IntPtr h)
    {
        GetWindowThreadProcessId(h, out uint pid);
        if (conhecidas.TryGetValue(h, out var c) && c.pid == pid) return c;
        string exe = null, aumid = null;
        bool pacote = false;
        var p = OpenProcess(0x1000, false, pid);
        if (p != IntPtr.Zero)
        {
            var sb = new StringBuilder(1024);
            int n = 1024;
            if (QueryFullProcessImageName(p, 0, sb, ref n)) exe = sb.ToString();
            uint t = 512;
            sb = new StringBuilder(512);
            if (GetApplicationUserModelId(p, ref t, sb) == 0) { aumid = sb.ToString(); pacote = true; }
            CloseHandle(p);
        }
        string daJanela = AumidDaJanela(h);
        string arq = exe == null ? "" : Path.GetFileName(exe).ToLowerInvariant();
        if (arq == "applicationframehost.exe")
        {
            if (daJanela == null) return (pid, null, exe, false); // ainda abrindo: tenta de novo depois
            aumid = daJanela; pacote = true;
        }
        else if (arq == "explorer.exe") { aumid = Explorer; pacote = true; }
        else aumid ??= daJanela;
        if (conhecidas.Count > 500) conhecidas.Clear();
        return conhecidas[h] = (pid, aumid, exe, pacote);
    }

    static string AumidDaJanela(IntPtr h)
    {
        try
        {
            var id = typeof(IPropertyStore).GUID;
            if (SHGetPropertyStoreForWindow(h, ref id, out var ps) != 0) return null;
            var k = new CHAVE { id = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
            if (ps.GetValue(ref k, out var v) != 0) return null;
            string s = v.tipo == 31 ? Marshal.PtrToStringUni(v.p) : null;
            PropVariantClear(ref v);
            return s;
        }
        catch (Exception) { return null; }
    }

    public static bool Pertence(Janela j, string alvo)
    {
        if (alvo.StartsWith(@"shell:AppsFolder\", StringComparison.OrdinalIgnoreCase))
        {
            string id = alvo[17..];
            if (id.StartsWith('{') && id.IndexOf('}') is > 0 and var f && Guid.TryParse(id[..(f + 1)], out var g)
                && SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out var pp) == 0)
            {
                string pasta = Marshal.PtrToStringUni(pp);
                Marshal.FreeCoTaskMem(pp);
                return string.Equals(j.Exe, pasta + id[(f + 1)..], StringComparison.OrdinalIgnoreCase);
            }
            return j.Aumid != null && (j.Aumid.Equals(id, StringComparison.OrdinalIgnoreCase) || j.Aumid.StartsWith(id + ".", StringComparison.OrdinalIgnoreCase));
        }
        return string.Equals(j.Exe, alvo, StringComparison.OrdinalIgnoreCase);
    }

    public static void Focar(IntPtr h)
    {
        if (IsIconic(h)) ShowWindow(h, 9);
        if (!SetForegroundWindow(h)) SwitchToThisWindow(h, true);
    }
    public static void Minimizar(IntPtr h) => ShowWindow(h, 6);
    public static void Fechar(IntPtr h) => PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);

    /// <summary>Aperta Win + tecla (0 = só a tecla Windows).</summary>
    public static void Win(byte k)
    {
        keybd_event(0x5B, 0, 0, IntPtr.Zero);
        if (k != 0) { keybd_event(k, 0, 0, IntPtr.Zero); keybd_event(k, 0, 2, IntPtr.Zero); }
        keybd_event(0x5B, 0, 2, IntPtr.Zero);
    }

    public static void Tecla(byte k) { keybd_event(k, 0, 0, IntPtr.Zero); keybd_event(k, 0, 2, IntPtr.Zero); }

    public static bool Clicando => ((GetAsyncKeyState(1) | GetAsyncKeyState(2)) & 0x8000) != 0;

    delegate bool Cada(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct CHAVE { public Guid id; public int pid; }
    [StructLayout(LayoutKind.Sequential)] struct VARIANTE { public ushort tipo, a, b, c; public IntPtr p, q; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out CHAVE k); [PreserveSig] int GetValue(ref CHAVE k, out VARIANTE v); }
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid id, out IPropertyStore s);
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid id, uint f, IntPtr t, out IntPtr p);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref VARIANTE v);
    [DllImport("user32.dll")] static extern bool EnumWindows(Cada c, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool a);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint p);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref uint n, StringBuilder s);
}
