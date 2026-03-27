using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Utils;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Biblioteca.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly GestorBd _bd;

        // Lista completa y lista filtrada mostrada en pantalla
        private List<Articulo> _todos = new();

        [ObservableProperty]
        private ObservableCollection<Articulo> _articulos = new();

        [ObservableProperty]
        private Articulo? _seleccionado;

        // Filtros de búsqueda
        [ObservableProperty]
        private string _filtroBusqueda = "";

        [ObservableProperty]
        private string _filtroTipo = "Todos";

        [ObservableProperty]
        private string _mensajeEstado = "Listo.";

        public MainViewModel()
        {
            _bd = new GestorBd();
            CargarArticulos();
        }

        public void CargarArticulos()
        {
            _todos = _bd.ObtenerTodos();
            AplicarFiltros();
        }

        private void AplicarFiltros()
        {
            var resultado = BuscarItems(
                titulos: string.IsNullOrWhiteSpace(FiltroBusqueda) ? Array.Empty<string>() : new[] { FiltroBusqueda },
                tipo: FiltroTipo == "Todos" ? null : FiltroTipo
            );
            Articulos = new ObservableCollection<Articulo>(resultado);
        }

        // Búsqueda genérica: cero, uno o varios títulos + filtros opcionales
        public List<Articulo> BuscarItems(
            string[]? titulos = null,
            string? tipo = null,
            int? anio = null,
            bool? disponible = null)
        {
            var resultado = _todos.AsEnumerable();

            if (titulos != null && titulos.Length > 0)
                resultado = resultado.Where(a =>
                    titulos.Any(t => a.Titulo.Contains(t, StringComparison.OrdinalIgnoreCase)));

            if (!string.IsNullOrEmpty(tipo))
                resultado = resultado.Where(a => a.Tipo == tipo);

            if (anio.HasValue)
                resultado = resultado.Where(a => a.Anio == anio.Value);

            if (disponible.HasValue && disponible.Value)
                resultado = resultado.Where(a =>
                    a is Audiolibro aud && aud.Disponible ||
                    a is Libro lib && !lib.Prestado);

            return resultado.ToList();
        }

        partial void OnFiltroBusquedaChanged(string value) => AplicarFiltros();
        partial void OnFiltroTipoChanged(string value) => AplicarFiltros();

        // ── CRUD ───────────────────────────────────────────────────

        public (bool ok, string error) GuardarArticulo(Articulo articulo)
        {
            // Validaciones comunes
            if (string.IsNullOrWhiteSpace(articulo.Titulo))
                return (false, "El título no puede estar vacío.");

            articulo.Titulo = Utilidades.FormatearTitulo(articulo.Titulo);

            if (!Utilidades.ValidarAnio(articulo.Anio))
                return (false, $"El año debe estar entre 1500 y {DateTime.Now.Year}.");

            if (articulo is Libro libro)
            {
                if (!Utilidades.ValidarIsbn10(libro.Isbn10))
                    return (false, "ISBN-10 inválido. Debe tener 10 dígitos y superar la validación matemática.");
            }

            _bd.GuardarArticulo(articulo);
            CargarArticulos();
            MensajeEstado = $"Artículo '{articulo.Titulo}' guardado.";
            return (true, "");
        }

        public void EliminarSeleccionado()
        {
            if (Seleccionado == null) return;
            _bd.EliminarArticulo(Seleccionado.Id);
            CargarArticulos();
            MensajeEstado = "Artículo eliminado.";
        }

        // ── Valoraciones ───────────────────────────────────────────

        public (bool ok, string error) AnadirValoracion(
            int articuloId,
            string usuarioId,
            double nota,
            string comentario = "",
            string palabrasClave = "")
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
                return (false, "El identificador de usuario es obligatorio.");

            if (!Utilidades.ValidarNota(nota))
                return (false, "La nota debe estar entre 0 y 10.");

            _bd.AnadirValoracion(new Valoracion
            {
                ArticuloId = articuloId,
                UsuarioId = usuarioId,
                Nota = nota,
                Comentario = comentario,
                PalabrasClave = palabrasClave
            });

            CargarArticulos();
            MensajeEstado = "Valoración añadida.";
            return (true, "");
        }

        public List<Valoracion> ObtenerValoraciones(int articuloId) =>
            _bd.ObtenerValoraciones(articuloId);

        // ── Préstamos ──────────────────────────────────────────────

        public (bool ok, string error) CambiarEstadoPrestamo(Libro libro, bool prestar)
        {
            if (prestar && libro.Prestado)
                return (false, "El libro ya está prestado.");
            if (!prestar && !libro.Prestado)
                return (false, "El libro no está prestado.");

            libro.Prestado = prestar;
            _bd.GuardarArticulo(libro);
            CargarArticulos();
            MensajeEstado = prestar ? "Libro marcado como prestado." : "Préstamo devuelto.";
            return (true, "");
        }

        // ── CSV ────────────────────────────────────────────────────

        public void ExportarCsv(string ruta)
        {
            CsvManejador.ExportarCatalogo(_todos, ruta);
            MensajeEstado = $"Catálogo exportado a {ruta}";
        }

        public void ImportarCsv(string ruta)
        {
            var importados = CsvManejador.ImportarCatalogo(ruta);
            foreach (var a in importados)
                _bd.GuardarArticulo(a);
            CargarArticulos();
            MensajeEstado = $"Importados {importados.Count} artículos desde CSV.";
        }
    }
}
