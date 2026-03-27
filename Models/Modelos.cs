using System;
using System.Collections.Generic;
using System.Linq;

namespace Biblioteca.Models
{
    // Valoración de un artículo
    public class Valoracion
    {
        public int Id { get; set; }
        public int ArticuloId { get; set; }
        public string UsuarioId { get; set; } = "";
        public double Nota { get; set; }
        public string Comentario { get; set; } = "";
        public string PalabrasClave { get; set; } = "";
    }

    // Clase base abstracta para todos los artículos
    public abstract class Articulo
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = "";
        public string Autor { get; set; } = "";   // común a libro y audiolibro
        public int Anio { get; set; }
        public DateTime FechaAdquisicion { get; set; }
        public List<Valoracion> Valoraciones { get; set; } = new();

        // Media de valoraciones calculada automáticamente
        public double ValoracionMedia =>
            Valoraciones.Count > 0 ? Valoraciones.Average(v => v.Nota) : 0;

        public abstract string Tipo { get; }
    }

    // Interfaz para artículos prestables.
    // DiasMaximoPrestamo es un atributo compartido por todos los prestables.
    public interface IPrestable
    {
        bool Prestado { get; set; }
        static int DiasMaximoPrestamo => 31;
    }

    // Marcador para artículos que admiten valoraciones
    public interface IValorable { }

    // Libro: prestable y valorable. Solo existe 1 ejemplar.
    public class Libro : Articulo, IPrestable, IValorable
    {
        public string Isbn10 { get; set; } = "";
        public bool Prestado { get; set; } = false;
        public override string Tipo => "Libro";
    }

    // Audiolibro: valorable, no prestable. Descargable según fechas de disponibilidad.
    public class Audiolibro : Articulo, IValorable
    {
        public DateTime FechaInicioDisponibilidad { get; set; }
        public DateTime FechaFinDisponibilidad { get; set; }
        public override string Tipo => "Audiolibro";

        public bool Disponible =>
            DateTime.Today >= FechaInicioDisponibilidad &&
            DateTime.Today <= FechaFinDisponibilidad;
    }
}
