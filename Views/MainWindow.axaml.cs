using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Biblioteca.Models;
using Biblioteca.ViewModels;

namespace Biblioteca.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _vm;

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainViewModel();
            ActualizarGrid();
        }

        // ── Grid y filtros ─────────────────────────────────────────

        private void ActualizarGrid()
        {
            GridArticulos.ItemsSource = _vm.Articulos;
            TxtEstado.Text = _vm.MensajeEstado;
        }

        private void Buscar_Changed(object? s, TextChangedEventArgs e)
        {
            if (_vm == null) return;
            _vm.FiltroBusqueda = TxtBuscar.Text ?? "";
            ActualizarGrid();
        }

        private void Tipo_Changed(object? s, SelectionChangedEventArgs e)
        {
            if (_vm == null) return;
            _vm.FiltroTipo = (CmbTipo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todos";
            ActualizarGrid();
        }

        private void Limpiar_Click(object? s, RoutedEventArgs e)
        {
            TxtBuscar.Text = "";
            CmbTipo.SelectedIndex = 0;
            _vm.FiltroBusqueda = "";
            _vm.FiltroTipo = "Todos";
            ActualizarGrid();
        }

        private void Grid_SelectionChanged(object? s, SelectionChangedEventArgs e)
        {
            _vm.Seleccionado = GridArticulos.SelectedItem as Articulo;
            MostrarDetalle(_vm.Seleccionado);
        }

        private void MostrarDetalle(Articulo? a)
        {
            if (a == null) { TxtDetalle.Text = "Selecciona un artículo"; return; }

            string info = $"Tipo: {a.Tipo}\nTítulo: {a.Titulo}\nAutor: {a.Autor}\nAño: {a.Anio}\n" +
                          $"Adquisición: {a.FechaAdquisicion:dd/MM/yyyy}\n" +
                          $"Valoración media: {a.ValoracionMedia:F1} ({a.Valoraciones.Count} val.)";

            if (a is Libro l)
                info += $"\nISBN-10: {l.Isbn10}\nPrestado: {(l.Prestado ? "Sí" : "No")}";
            else if (a is Audiolibro al)
                info += $"\nDisponible: {(al.Disponible ? "Sí" : "No")}\n" +
                        $"Desde: {al.FechaInicioDisponibilidad:dd/MM/yyyy}\nHasta: {al.FechaFinDisponibilidad:dd/MM/yyyy}";

            TxtDetalle.Text = info;
        }

        // ── CRUD ───────────────────────────────────────────────────

        private async void NuevoLibro_Click(object? s, RoutedEventArgs e)
        {
            var dlg = new EditarArticuloDialog(null, "Libro");
            var resultado = await dlg.ShowDialog<Articulo?>(this);
            if (resultado == null) return;
            var (ok, error) = _vm.GuardarArticulo(resultado);
            if (!ok) await MostrarError(error);
            ActualizarGrid();
        }

        private async void NuevoAudio_Click(object? s, RoutedEventArgs e)
        {
            var dlg = new EditarArticuloDialog(null, "Audiolibro");
            var resultado = await dlg.ShowDialog<Articulo?>(this);
            if (resultado == null) return;
            var (ok, error) = _vm.GuardarArticulo(resultado);
            if (!ok) await MostrarError(error);
            ActualizarGrid();
        }

        private async void Editar_Click(object? s, RoutedEventArgs e)
        {
            if (_vm.Seleccionado == null) { await MostrarError("Selecciona un artículo primero."); return; }
            var dlg = new EditarArticuloDialog(_vm.Seleccionado, _vm.Seleccionado.Tipo);
            var resultado = await dlg.ShowDialog<Articulo?>(this);
            if (resultado == null) return;
            var (ok, error) = _vm.GuardarArticulo(resultado);
            if (!ok) await MostrarError(error);
            ActualizarGrid();
        }

        private async void Eliminar_Click(object? s, RoutedEventArgs e)
        {
            if (_vm.Seleccionado == null) { await MostrarError("Selecciona un artículo primero."); return; }
            var confirmar = new ConfirmarDialog($"¿Eliminar '{_vm.Seleccionado.Titulo}'?");
            bool ok = await confirmar.ShowDialog<bool>(this);
            if (!ok) return;
            _vm.EliminarSeleccionado();
            TxtDetalle.Text = "Selecciona un artículo";
            ActualizarGrid();
        }

        // ── Valoraciones ───────────────────────────────────────────

        private async void AnadirValoracion_Click(object? s, RoutedEventArgs e)
        {
            if (_vm.Seleccionado == null) { await MostrarError("Selecciona un artículo primero."); return; }
            var dlg = new ValoracionDialog();
            var v = await dlg.ShowDialog<Valoracion?>(this);
            if (v == null) return;
            var (ok, error) = _vm.AnadirValoracion(_vm.Seleccionado.Id, v.UsuarioId, v.Nota, v.Comentario, v.PalabrasClave);
            if (!ok) await MostrarError(error);
            else MostrarDetalle(_vm.Articulos.FirstOrDefault(a => a.Id == _vm.Seleccionado.Id));
            ActualizarGrid();
        }

        private async void VerValoraciones_Click(object? s, RoutedEventArgs e)
        {
            if (_vm.Seleccionado == null) { await MostrarError("Selecciona un artículo primero."); return; }
            var vals = _vm.ObtenerValoraciones(_vm.Seleccionado.Id);
            var dlg = new ListaValoracionesDialog(vals, _vm.Seleccionado.Titulo);
            await dlg.ShowDialog(this);
        }

        // ── Préstamos ──────────────────────────────────────────────

        private async void Prestamo_Click(object? s, RoutedEventArgs e)
        {
            if (_vm.Seleccionado is not Libro libro)
            {
                await MostrarError("Solo los libros son prestables."); return;
            }
            bool prestar = !libro.Prestado;
            string accion = prestar ? "Prestar" : "Devolver";
            var confirmar = new ConfirmarDialog($"¿{accion} '{libro.Titulo}'?");
            bool ok = await confirmar.ShowDialog<bool>(this);
            if (!ok) return;
            var (exito, error) = _vm.CambiarEstadoPrestamo(libro, prestar);
            if (!exito) await MostrarError(error);
            MostrarDetalle(_vm.Articulos.FirstOrDefault(a => a.Id == libro.Id));
            ActualizarGrid();
        }

        // ── CSV ────────────────────────────────────────────────────

        private async void ExportarCsv_Click(object? s, RoutedEventArgs e)
        {
            var archivo = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Exportar catálogo CSV",
                SuggestedFileName = "catalogo.csv",
                FileTypeChoices = new[] { new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } } }
            });
            if (archivo == null) return;
            _vm.ExportarCsv(archivo.Path.LocalPath);
            TxtEstado.Text = _vm.MensajeEstado;
        }

        private async void ImportarCsv_Click(object? s, RoutedEventArgs e)
        {
            var archivos = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Importar catálogo CSV",
                AllowMultiple = false,
                FileTypeFilter = new[] { new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } } }
            });
            if (archivos == null || archivos.Count == 0) return;
            _vm.ImportarCsv(archivos[0].Path.LocalPath);
            ActualizarGrid();
        }

        // ── Utilidad ───────────────────────────────────────────────

        private System.Threading.Tasks.Task MostrarError(string msg) =>
            new MensajeDialog("Atención", msg).ShowDialog(this);
    }
}
