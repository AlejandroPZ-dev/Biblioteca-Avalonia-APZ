using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Biblioteca.Models;
using Microsoft.Data.Sqlite;

namespace Biblioteca.Data
{
    public class GestorBd
    {
        private readonly string _ruta;

        public GestorBd(string ruta = "biblioteca.db")
        {
            _ruta = ruta;
            InicializarBd();
        }

        private SqliteConnection CrearConexion()
        {
            var con = new SqliteConnection($"Data Source={_ruta}");
            con.Open();
            return con;
        }

        private void InicializarBd()
        {
            using var con = CrearConexion();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Articulos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Tipo TEXT NOT NULL,
                    Titulo TEXT NOT NULL,
                    Autor TEXT,
                    Anio INTEGER NOT NULL,
                    FechaAdquisicion TEXT NOT NULL,
                    Isbn10 TEXT,
                    Prestado INTEGER,
                    FechaInicio TEXT,
                    FechaFin TEXT
                );
                CREATE TABLE IF NOT EXISTS Valoraciones (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ArticuloId INTEGER NOT NULL,
                    UsuarioId TEXT NOT NULL,
                    Nota REAL NOT NULL,
                    Comentario TEXT,
                    PalabrasClave TEXT,
                    FOREIGN KEY(ArticuloId) REFERENCES Articulos(Id)
                );";
            cmd.ExecuteNonQuery();
        }

        public List<Articulo> ObtenerTodos()
        {
            var lista = new List<Articulo>();
            using var con = CrearConexion();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT * FROM Articulos";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(LeerArticulo(r));

            foreach (var a in lista)
                a.Valoraciones = ObtenerValoraciones(a.Id);

            return lista;
        }

        public void GuardarArticulo(Articulo articulo)
        {
            using var con = CrearConexion();
            using var cmd = con.CreateCommand();

            if (articulo.Id == 0)
            {
                cmd.CommandText = @"INSERT INTO Articulos
                    (Tipo,Titulo,Autor,Anio,FechaAdquisicion,Isbn10,Prestado,FechaInicio,FechaFin)
                    VALUES ($tipo,$tit,$aut,$anio,$fad,$isbn,$pres,$fi,$ff);
                    SELECT last_insert_rowid();";
            }
            else
            {
                cmd.CommandText = @"UPDATE Articulos SET
                    Tipo=$tipo,Titulo=$tit,Autor=$aut,Anio=$anio,
                    FechaAdquisicion=$fad,Isbn10=$isbn,Prestado=$pres,
                    FechaInicio=$fi,FechaFin=$ff
                    WHERE Id=$id";
                cmd.Parameters.AddWithValue("$id", articulo.Id);
            }

            cmd.Parameters.AddWithValue("$tipo", articulo.Tipo);
            cmd.Parameters.AddWithValue("$tit",  articulo.Titulo);
            cmd.Parameters.AddWithValue("$aut",  articulo.Autor);
            cmd.Parameters.AddWithValue("$anio", articulo.Anio);
            cmd.Parameters.AddWithValue("$fad",  articulo.FechaAdquisicion.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$isbn", articulo is Libro lb ? (object)lb.Isbn10 : DBNull.Value);
            cmd.Parameters.AddWithValue("$pres", articulo is Libro lp ? (object)(lp.Prestado ? 1 : 0) : DBNull.Value);
            cmd.Parameters.AddWithValue("$fi",   articulo is Audiolibro ai ? (object)ai.FechaInicioDisponibilidad.ToString("yyyy-MM-dd") : DBNull.Value);
            cmd.Parameters.AddWithValue("$ff",   articulo is Audiolibro af ? (object)af.FechaFinDisponibilidad.ToString("yyyy-MM-dd") : DBNull.Value);

            if (articulo.Id == 0)
                articulo.Id = Convert.ToInt32(cmd.ExecuteScalar());
            else
                cmd.ExecuteNonQuery();
        }

        public void EliminarArticulo(int id)
        {
            using var con = CrearConexion();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM Valoraciones WHERE ArticuloId=$id; DELETE FROM Articulos WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            cmd.ExecuteNonQuery();
        }

        public List<Valoracion> ObtenerValoraciones(int articuloId)
        {
            var lista = new List<Valoracion>();
            using var con = CrearConexion();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT * FROM Valoraciones WHERE ArticuloId=$id";
            cmd.Parameters.AddWithValue("$id", articuloId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                lista.Add(new Valoracion
                {
                    Id            = r.GetInt32(0),
                    ArticuloId    = r.GetInt32(1),
                    UsuarioId     = r.GetString(2),
                    Nota          = r.GetDouble(3),
                    Comentario    = r.IsDBNull(4) ? "" : r.GetString(4),
                    PalabrasClave = r.IsDBNull(5) ? "" : r.GetString(5)
                });
            }
            return lista;
        }

        public void AnadirValoracion(Valoracion v)
        {
            using var con = CrearConexion();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"INSERT INTO Valoraciones
                (ArticuloId,UsuarioId,Nota,Comentario,PalabrasClave)
                VALUES ($aid,$uid,$nota,$com,$pal)";
            cmd.Parameters.AddWithValue("$aid",  v.ArticuloId);
            cmd.Parameters.AddWithValue("$uid",  v.UsuarioId);
            cmd.Parameters.AddWithValue("$nota", v.Nota);
            cmd.Parameters.AddWithValue("$com",  v.Comentario ?? "");
            cmd.Parameters.AddWithValue("$pal",  v.PalabrasClave ?? "");
            cmd.ExecuteNonQuery();
        }

        private static Articulo LeerArticulo(SqliteDataReader r)
        {
            // columnas: 0=Id,1=Tipo,2=Titulo,3=Autor,4=Anio,5=FechaAdquisicion,
            //           6=Isbn10,7=Prestado,8=FechaInicio,9=FechaFin
            Articulo art = r.GetString(1) == "Libro"
                ? new Libro
                {
                    Isbn10   = r.IsDBNull(6) ? "" : r.GetString(6),
                    Prestado = !r.IsDBNull(7) && r.GetInt32(7) == 1
                }
                : new Audiolibro
                {
                    FechaInicioDisponibilidad = r.IsDBNull(8) ? DateTime.Today : DateTime.Parse(r.GetString(8)),
                    FechaFinDisponibilidad    = r.IsDBNull(9) ? DateTime.Today : DateTime.Parse(r.GetString(9))
                };

            art.Id               = r.GetInt32(0);
            art.Titulo           = r.GetString(2);
            art.Autor            = r.IsDBNull(3) ? "" : r.GetString(3);
            art.Anio             = r.GetInt32(4);
            art.FechaAdquisicion = DateTime.Parse(r.GetString(5));
            return art;
        }
    }

    public static class CsvManejador
    {
        public static void ExportarCatalogo(IEnumerable<Articulo> articulos, string ruta)
        {
            using var sw = new StreamWriter(ruta, false, System.Text.Encoding.UTF8);
            sw.WriteLine("Tipo,Titulo,Autor,Anio,FechaAdquisicion,ISBN10,Prestado,FechaInicio,FechaFin,MediaValoracion");

            foreach (var a in articulos)
            {
                string isbn     = a is Libro lb  ? lb.Isbn10 : "";
                string prestado = a is Libro lp  ? lp.Prestado.ToString() : "";
                string fi       = a is Audiolibro ai ? ai.FechaInicioDisponibilidad.ToString("yyyy-MM-dd") : "";
                string ff       = a is Audiolibro af ? af.FechaFinDisponibilidad.ToString("yyyy-MM-dd") : "";
                sw.WriteLine($"{a.Tipo},{Esc(a.Titulo)},{Esc(a.Autor)},{a.Anio}," +
                             $"{a.FechaAdquisicion:yyyy-MM-dd},{isbn},{prestado},{fi},{ff},{a.ValoracionMedia:F1}");
            }
        }

        public static List<Articulo> ImportarCatalogo(string ruta)
        {
            var lista = new List<Articulo>();
            if (!File.Exists(ruta)) return lista;

            foreach (var linea in File.ReadAllLines(ruta).Skip(1))
            {
                var c = linea.Split(',');
                if (c.Length < 5) continue;
                try
                {
                    if (c[0] == "Libro")
                    {
                        lista.Add(new Libro
                        {
                            Titulo           = c[1].Trim('"'),
                            Autor            = c[2].Trim('"'),
                            Anio             = int.Parse(c[3]),
                            FechaAdquisicion = DateTime.Parse(c[4]),
                            Isbn10           = c.Length > 5 ? c[5] : "",
                            Prestado         = c.Length > 6 && c[6] == "True"
                        });
                    }
                    else if (c[0] == "Audiolibro")
                    {
                        lista.Add(new Audiolibro
                        {
                            Titulo                    = c[1].Trim('"'),
                            Autor                     = c[2].Trim('"'),
                            Anio                      = int.Parse(c[3]),
                            FechaAdquisicion          = DateTime.Parse(c[4]),
                            FechaInicioDisponibilidad = c.Length > 7 && c[7] != "" ? DateTime.Parse(c[7]) : DateTime.Today,
                            FechaFinDisponibilidad    = c.Length > 8 && c[8] != "" ? DateTime.Parse(c[8]) : DateTime.Today.AddYears(1)
                        });
                    }
                }
                catch { /* fila con formato incorrecto, se ignora */ }
            }
            return lista;
        }

        private static string Esc(string s) => s.Contains(',') ? $"\"{s}\"" : s;
    }
}
