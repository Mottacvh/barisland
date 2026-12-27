using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BarIsland;

public partial class Escolher : Window
{
    readonly List<Programa> todos = Programas.Listar();
    readonly Action<string, string> escolhido;

    public Escolher(Action<string, string> aoEscolher)
    {
        escolhido = aoEscolher;
        InitializeComponent();
        App.Legivel(this);
        SourceInitialized += (_, _) => Painel.BarraEscura(this);
        Lista.ItemsSource = todos;
        Loaded += (_, _) => Busca.Focus();
        Busca.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            if (Lista.SelectedItem == null) Lista.SelectedIndex = 0;
            Usar();
        };
    }

    void Filtrar(object s, TextChangedEventArgs e) =>
        Lista.ItemsSource = todos.Where(p => p.Nome.Contains(Busca.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();

    void Pegar(object s, MouseButtonEventArgs e) => Usar();
    void Tecla(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Usar(); }

    void Usar()
    {
        if (Lista.SelectedItem is not Programa p) return;
        escolhido(p.Nome, p.Alvo);
        Close();
    }

    void Arquivo(object s, RoutedEventArgs e)
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Escolha um arquivo ou programa", DereferenceLinks = false };
        if (d.ShowDialog(this) != true) return;
        escolhido(Path.GetFileNameWithoutExtension(d.FileName), d.FileName);
        Close();
    }
}
