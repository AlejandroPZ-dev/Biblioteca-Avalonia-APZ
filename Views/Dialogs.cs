using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Biblioteca.Models;

namespace Biblioteca.Views
{
    // Diálogo para añadir una valoración
    public class ValoracionDialog : Window
    {
        private readonly TextBox _txtUsuario;
        private readonly TextBox _txtNota;
        private readonly TextBox _txtComentario;
        private readonly TextBox _txtPalabrasClave;

        public ValoracionDialog()
        {
            Title = "Añadir valoración";
            Width = 380;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            _txtUsuario      = new TextBox { Watermark = "Usuario (obligatorio)" };
            _txtNota         = new TextBox { Watermark = "Nota 0-10 (obligatorio)" };
            _txtComentario   = new TextBox { Watermark = "Comentario (opcional)", AcceptsReturn = true, Height = 70 };
            _txtPalabrasClave= new TextBox { Watermark = "Palabras clave separadas por coma (opcional)" };

            var panel = new StackPanel { Spacing = 8, Margin = new Thickness(16) };
            panel.Children.Add(L("Usuario *"));       panel.Children.Add(_txtUsuario);
            panel.Children.Add(L("Nota (0-10) *"));   panel.Children.Add(_txtNota);
            panel.Children.Add(L("Comentario"));      panel.Children.Add(_txtComentario);
            panel.Children.Add(L("Palabras clave"));  panel.Children.Add(_txtPalabrasClave);

            var btnOk = new Button { Content = "⭐ Añadir", HorizontalAlignment = HorizontalAlignment.Stretch };
            btnOk.Click += BtnOk_Click;
            var btnCancelar = new Button { Content = "Cancelar", HorizontalAlignment = HorizontalAlignment.Stretch };
            btnCancelar.Click += (_, _) => Close(null);

            panel.Children.Add(btnOk);
            panel.Children.Add(btnCancelar);
            Content = panel;
        }

        private async void BtnOk_Click(object? s, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtUsuario.Text))
            {
                await new MensajeDialog("Error", "El usuario es obligatorio.").ShowDialog(this);
                return;
            }
            if (!double.TryParse(_txtNota.Text?.Replace(',', '.'),
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double nota)
                || nota < 0 || nota > 10)
            {
                await new MensajeDialog("Error", "La nota debe ser un número entre 0 y 10.").ShowDialog(this);
                return;
            }

            Close(new Valoracion
            {
                UsuarioId     = _txtUsuario.Text!,
                Nota          = nota,
                Comentario    = _txtComentario.Text ?? "",
                PalabrasClave = _txtPalabrasClave.Text ?? ""
            });
        }

        private static TextBlock L(string t) =>
            new() { Text = t, FontWeight = Avalonia.Media.FontWeight.SemiBold, FontSize = 12 };
    }

    // Diálogo que lista las valoraciones de un artículo
    public class ListaValoracionesDialog : Window
    {
        public ListaValoracionesDialog(List<Valoracion> valoraciones, string titulo)
        {
            Title = $"Valoraciones de: {titulo}";
            Width = 540; Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var grid = new DataGrid
            {
                ItemsSource = valoraciones,
                IsReadOnly = true,
                AutoGenerateColumns = false,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal
            };

            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "Usuario",
                Binding = new Binding("UsuarioId"),
                Width = new DataGridLength(130)
            });
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "Nota",
                Binding = new Binding("Nota") { StringFormat = "{0:F1}" },
                Width = new DataGridLength(60)
            });
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "Comentario",
                Binding = new Binding("Comentario"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "Palabras clave",
                Binding = new Binding("PalabrasClave"),
                Width = new DataGridLength(140)
            });

            var btnCerrar = new Button
            {
                Content = "Cerrar",
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 8, 0, 0)
            };
            btnCerrar.Click += (_, _) => Close();

            var panel = new DockPanel { Margin = new Thickness(12) };
            DockPanel.SetDock(btnCerrar, Dock.Bottom);
            panel.Children.Add(btnCerrar);
            panel.Children.Add(grid);
            Content = panel;
        }
    }

    // Diálogo de confirmación
    public class ConfirmarDialog : Window
    {
        public ConfirmarDialog(string pregunta)
        {
            Title = "Confirmar";
            Width = 320;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var panel = new StackPanel { Spacing = 16, Margin = new Thickness(20) };
            panel.Children.Add(new TextBlock
            {
                Text = pregunta,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });

            var botones = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            var btnSi = new Button
            {
                Content = "Sí",
                Background = Avalonia.Media.Brushes.Crimson,
                Foreground = Avalonia.Media.Brushes.White,
                Width = 70
            };
            btnSi.Click += (_, _) => Close(true);
            var btnNo = new Button { Content = "No", Width = 70 };
            btnNo.Click += (_, _) => Close(false);
            botones.Children.Add(btnSi);
            botones.Children.Add(btnNo);
            panel.Children.Add(botones);
            Content = panel;
        }
    }

    // Diálogo de mensaje informativo
    public class MensajeDialog : Window
    {
        public MensajeDialog(string titulo, string mensaje)
        {
            Title = titulo;
            Width = 360;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var panel = new StackPanel { Spacing = 16, Margin = new Thickness(20) };
            panel.Children.Add(new TextBlock
            {
                Text = mensaje,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
            var btn = new Button
            {
                Content = "Aceptar",
                HorizontalAlignment = HorizontalAlignment.Right,
                Width = 90
            };
            btn.Click += (_, _) => Close();
            panel.Children.Add(btn);
            Content = panel;
        }
    }
}
