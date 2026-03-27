using System;
using System.Linq;

namespace Biblioteca.Utils
{
    public static class Utilidades
    {
        // Formatea título: primera letra mayúscula y sin espacios al inicio/fin
        public static string FormatearTitulo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            texto = texto.Trim();
            return char.ToUpper(texto[0]) + texto[1..];
        }

        // Validación matemática ISBN-10
        public static bool ValidarIsbn10(string isbn)
        {
            if (string.IsNullOrWhiteSpace(isbn)) return false;
            isbn = isbn.Replace("-", "").Replace(" ", "");
            if (isbn.Length != 10) return false;
            if (!isbn.All(char.IsDigit)) return false;

            int suma = 0;
            for (int i = 0; i < 10; i++)
                suma += (isbn[i] - '0') * (10 - i);

            return suma % 11 == 0;
        }

        // El año debe estar entre 1500 y el año actual
        public static bool ValidarAnio(int anio)
        {
            return anio >= 1500 && anio <= DateTime.Now.Year;
        }

        // La nota debe estar entre 0 y 10
        public static bool ValidarNota(double nota)
        {
            return nota >= 0 && nota <= 10;
        }
    }
}
