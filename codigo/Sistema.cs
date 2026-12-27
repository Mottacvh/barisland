using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MinhaBarra;

/// <summary>Volume geral do Windows.</summary>
public static class Volume
{
    static IAudioEndpointVolume aberto;
    static DateTime abriu;

    // Reaproveita a conexão por 10 s; depois abre de novo, caso a saída de som tenha mudado (fone, HDMI...)
    static IAudioEndpointVolume Abrir()
    {
        if (aberto != null && (DateTime.Now - abriu).TotalSeconds < 10) return aberto;
        Soltar();
        abriu = DateTime.Now;
        return aberto = Conectar();
    }

    static void Soltar()
    {
        if (aberto != null) Marshal.ReleaseComObject(aberto);
        aberto = null;
    }

    static IAudioEndpointVolume Conectar()
    {
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        Marshal.ThrowExceptionForHR(en.GetDefaultAudioEndpoint(0, 1, out var dev));
        var id = typeof(IAudioEndpointVolume).GUID;
        int hr = dev.Activate(ref id, 23, IntPtr.Zero, out var o);
        Marshal.ReleaseComObject(dev); Marshal.ReleaseComObject(en);
        Marshal.ThrowExceptionForHR(hr);
        return (IAudioEndpointVolume)o;
    }

    /// <summary>Volume de 0 a 100 e se está mudo; null se não houver saída de som.</summary>
    public static (double nivel, bool mudo)? Ler()
    {
        try
        {
            var v = Abrir();
            v.GetMasterVolumeLevelScalar(out float n);
            v.GetMute(out bool m);
            return (n * 100, m);
        }
        catch (Exception) { Soltar(); return null; }
    }

    public static void Definir(double nivel)
    {
        try { var g = Guid.Empty; Abrir().SetMasterVolumeLevelScalar((float)Math.Clamp(nivel / 100, 0, 1), ref g); } catch (Exception) { }
    }

    public static void Mudo(bool m)
    {
        try { var g = Guid.Empty; Abrir().SetMute(m, ref g); } catch (Exception) { }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int f, int m, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { [PreserveSig] int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        void A(IntPtr p); void B(IntPtr p); void C(out int n); void D(float f, ref Guid g);
        void SetMasterVolumeLevelScalar(float f, ref Guid g);
        void E(out float f);
        void GetMasterVolumeLevelScalar(out float f);
        void F(int c, float f, ref Guid g); void G(int c, float f, ref Guid g); void H(int c, out float f); void I(int c, out float f);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
}

public class Programa
{
    ImageSource icone;
    public string Nome { get; init; }
    public string Alvo { get; init; }
    public ImageSource Icone => icone ??= Programas.Icone(Alvo);
}

/// <summary>Lista de programas instalados e seus ícones.</summary>
public static class Programas
{
    public static List<Programa> Listar()
    {
        var l = new List<Programa>();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        foreach (dynamic i in shell.NameSpace("shell:AppsFolder").Items())
            l.Add(new Programa { Nome = i.Name, Alvo = @"shell:AppsFolder\" + i.Path });
        return l.OrderBy(p => p.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    static readonly Dictionary<string, ImageSource> guardados = new();
    static readonly Dictionary<string, string> nomes = new();

    public static ImageSource Icone(string alvo)
    {
        if (guardados.TryGetValue(alvo, out var i)) return i;
        i = LerIcone(alvo);
        if (i != null) guardados[alvo] = i;
        return i;
    }

    /// <summary>Nome do aplicativo (e não o título da janela).</summary>
    public static string Nome(string alvo, string reserva)
    {
        if (nomes.TryGetValue(alvo, out var n)) return n;
        try
        {
            if (alvo.StartsWith("shell:"))
            {
                var id = typeof(IShellItem).GUID;
                SHCreateItemFromParsingName(alvo, IntPtr.Zero, ref id, out IShellItem s);
                s.GetDisplayName(0, out n);
            }
            else n = System.Diagnostics.FileVersionInfo.GetVersionInfo(alvo).FileDescription;
        }
        catch (Exception) { }
        if (string.IsNullOrWhiteSpace(n)) n = alvo.StartsWith("shell:") ? reserva : Path.GetFileNameWithoutExtension(alvo);
        return nomes[alvo] = n;
    }

    static ImageSource LerIcone(string alvo)
    {
        if (!alvo.StartsWith("shell:") && !File.Exists(alvo) && !Directory.Exists(alvo)) return null;
        IntPtr bmp = IntPtr.Zero;
        try
        {
            var id = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(alvo, IntPtr.Zero, ref id, out IShellItemImageFactory f);
            if (f.GetImage(new TAM { x = 96, y = 96 }, 4, out bmp) != 0) return null; // 4 = só ícone
            var src = Imaging.CreateBitmapSourceFromHBitmap(bmp, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            // Relê os pixels como transparentes, senão o fundo do ícone sai preto
            int passo = src.PixelWidth * 4;
            var px = new byte[passo * src.PixelHeight];
            src.CopyPixels(px, passo, 0);
            var r = BitmapSource.Create(src.PixelWidth, src.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, px, passo);
            r.Freeze();
            return r;
        }
        catch (Exception) { return null; }
        finally { if (bmp != IntPtr.Zero) DeleteObject(bmp); }
    }

    /// <summary>Cor que mais chama atenção na imagem (média com mais peso para cores vivas).</summary>
    public static Color CorPrincipal(BitmapSource img)
    {
        var p = new FormatConvertedBitmap(new TransformedBitmap(img, new ScaleTransform(32.0 / img.PixelWidth, 32.0 / img.PixelHeight)), PixelFormats.Bgra32, null, 0);
        int passo = p.PixelWidth * 4;
        var px = new byte[passo * p.PixelHeight];
        p.CopyPixels(px, passo, 0);
        double r = 0, g = 0, b = 0, t = 0;
        for (int i = 0; i < px.Length; i += 4)
        {
            int max = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])), min = Math.Min(px[i], Math.Min(px[i + 1], px[i + 2]));
            double peso = 1 + (max - min) * (max - min) / 200.0;
            b += px[i] * peso; g += px[i + 1] * peso; r += px[i + 2] * peso; t += peso;
        }
        return Color.FromRgb((byte)(r / t), (byte)(g / t), (byte)(b / t));
    }

    [StructLayout(LayoutKind.Sequential)] struct TAM { public int x, y; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(TAM t, int f, out IntPtr b); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string n, IntPtr c, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory f);
    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem { void A(); void B(); void GetDisplayName(uint tipo, [MarshalAs(UnmanagedType.LPWStr)] out string nome); }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string n, IntPtr c, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItem s);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
}
