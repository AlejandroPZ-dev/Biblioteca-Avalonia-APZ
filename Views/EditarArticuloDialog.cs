using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Biblioteca.Models;

namespace Biblioteca.Views
{
    // Diálogo para crear o editar un artículo (libro o audiolibro)
    public class EditarArticuloDialog : Window
    {
        private readonly string _tipo;
        private readonly Articulo? _existente;

        private readonly TextBox _txtTitulo;
        private readonly TextBox _txtAutor;
        private readonly TextBox _txtAnio;
        private readonly DatePicker _dpAdquisicion;

        // Solo libro
        private readonly TextBox? _txtIsbn;

        // Solo audiolibro
        private readonly DatePicker? _dpInicioDisp;
        private readonly DatePicker? _dpFinDisp;

        public EditarArticuloDialog(Articulo? existente, string tipo)
        {
            _tipo      = tipo;
            _existente = existente;
            Title      = existente == null ? $"Nuevo {tipo}" : $"Editar {tipo}";
            Width      = 420;
            SizeToContent        = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            _txtTitulo    = new TextBox { Watermark = "Título" };
            _txtAutor     = new TextBox { Watermark = "Autor" };
            _txtAnio      = new TextBox { Watermark = $"Año (1500-{DateTime.Now.Year})" };
            _dpAdquisicion = new DatePicker { HorizontalAlignment = HorizontalAlignment.Stretch };

            var panel = new StackPanel { Spacing = 10, Margin = new Thickness(16) };
            panel.Children.Add(L("Título *"));             panel.Children.Add(_txtTitulo);
            panel.Children.Add(L("Autor"));                panel.Children.Add(_txtAutor);
            panel.Children.Add(L("Año *"));                panel.Children.Add(_txtAnio);
            panel.Children.Add(L("Fecha de adquisición *")); panel.Children.Add(_dpAdquisicion);

            if (tipo == "Libro")
            {
                _txtIsbn = new TextBox { Watermark = "ISBN-10 (10 dígitos)" };
                panel.Children.Add(L("ISBN-10 *"));
                panel.Children.Add(_txtIsbn);
            }
            else
            {
                _dpInicioDisp = new DatePicker { HorizontalAlignment = HorizontalAlignment.Stretch };
                _dpFinDisp    = new DatePicker { HorizontalAlignment = HorizontalAlignment.Stretch };
                panel.Children.Add(L("Inicio disponibilidad *")); panel.Children.Add(_dpInicioDisp);
                panel.Children.Add(L("Fin disponibilidad *"));    panel.Children.Add(_dpFinDisp);
            }

            var btnGuardar = new Button
            {
                Content = "💾 Guardar",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = Avalonia.Media.Brushes.SteelBlue,
                Foreground = Avalonia.Media.Brushes.White
            };
            btnGuardar.Click += Guardar_Click;

            var btnCancelar = new Button
            {
                Content = "Cancelar",
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            btnCancelar.Click += (_, _) => Close(null);

            panel.Children.Add(btnGuardar);
            panel.Children.Add(btnCancelar);
            Content = panel;

            // Rellenar si es edición
            if (existente != null) RellenarFormulario(existente);
        }

        private void RellenarFormulario(Articulo a)
        {
            _txtTitulo.Text = a.Titulo;
            _txtAnio.Text   = a.Anio.ToString();
            _dpAdquisicion.SelectedDate = new DateTimeOffset(a.FechaAdquisicion);

            _txtAutor.Text = a.Autor;
            if (a is Libro l)
            {
                if (_txtIsbn != null) _txtIsbn.Text = l.Isbn10;
            }
            else if (a is Audiolibro al)
            {
                if (_dpInicioDisp != null) _dpInicioDisp.SelectedDate = new DateTimeOffset(al.FechaInicioDisponibilidad);
                if (_dpFinDisp    != null) _dpFinDisp.SelectedDate    = new DateTimeOffset(al.FechaFinDisponibilidad);
            }
        }

        private async void Guardar_Click(object? s, RoutedEventArgs e)
        {
            if (!int.TryParse(_txtAnio.Text, out int anio))
            {
                await new MensajeDialog("Error", "El año debe ser un número.").ShowDialog(this);
                return;
            }

            if (_dpAdquisicion.SelectedDate == null)
            {
                await new MensajeDialog("Error", "Selecciona la fecha de adquisición.").ShowDialog(this);
                return;
            }

            Articulo resultado;

            if (_tipo == "Libro")
            {
                resultado = new Libro
                {
                    Id              = _existente?.Id ?? 0,
                    Titulo          = _txtTitulo.Text ?? "",
                    Autor           = _txtAutor.Text ?? "",
                    Anio            = anio,
                    FechaAdquisicion = _dpAdquisicion.SelectedDate.Value.DateTime,
                    Isbn10          = _txtIsbn?.Text ?? "",
                    Prestado        = _existente is Libro le && le.Prestado
                };
            }
            else
            {
                if (_dpInicioDisp?.SelectedDate == null || _dpFinDisp?.SelectedDate == null)
                {
                    await new MensajeDialog("Error", "Selecciona las fechas de disponibilidad.").ShowDialog(this);
                    return;
                }

                resultado = new Audiolibro
                {
                    Id                       = _existente?.Id ?? 0,
                    Titulo                   = _txtTitulo.Text ?? "",
                    Autor                    = _txtAutor.Text ?? "",
                    Anio                     = anio,
                    FechaAdquisicion         = _dpAdquisicion.SelectedDate.Value.DateTime,
                    FechaInicioDisponibilidad = _dpInicioDisp.SelectedDate.Value.DateTime,
                    FechaFinDisponibilidad    = _dpFinDisp.SelectedDate.Value.DateTime
                };
            }

            Close(resultado);
        }

        private static TextBlock L(string t) =>
            new() { Text = t, FontWeight = Avalonia.Media.FontWeight.SemiBold, FontSize = 12 };
    }
}
