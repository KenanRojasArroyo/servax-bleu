using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;

namespace Servax_bleu_unificacion.Controllers
{
    public class ReporteMortalidadItem
    {
        public string NombreCorral { get; set; }
        public DateTime Mes { get; set; }
        public decimal TotalAlimentoKg { get; set; }
        public int TotalMortalidad { get; set; }
    }

    public class ReporteCarnadaItem
    {
        public string NombreBarco { get; set; }
        public string NombreCorral { get; set; }
        public DateTime Mes { get; set; }
        public decimal TotalToneladas { get; set; }
        public int TotalViajes { get; set; }
    }

    /// <summary>
    /// Task flow Fase 2: "Generar reporte de mortalidad".
    /// También cubre el RF del cliente: "reportes exportables (alimentación vs. mortalidad)".
    /// </summary>
    public class ReporteController : Controller
    {
        private Conexion cn = new Conexion();

        // GET: Reporte/Mortalidad
        public ActionResult Mortalidad(int? idCorral, DateTime? desde, DateTime? hasta)
        {
            var datos = ObtenerDatosMortalidad(idCorral, desde, hasta);

            using (SqlConnection con = cn.ObtenerConexion())
            {
                con.Open();
                ViewBag.Corrales = ObtenerCorrales(con);
            }

            ViewBag.IdCorralFiltro = idCorral;
            ViewBag.Desde = desde;
            ViewBag.Hasta = hasta;
            return View(datos);
        }

        // GET: Reporte/MortalidadCsv — exportación (RF: reportes exportables)
        public ActionResult MortalidadCsv(int? idCorral, DateTime? desde, DateTime? hasta)
        {
            var datos = ObtenerDatosMortalidad(idCorral, desde, hasta);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Corral,Mes,TotalAlimentoKg,TotalMortalidad");
            foreach (var item in datos)
            {
                sb.AppendLine($"{item.NombreCorral},{item.Mes:yyyy-MM},{item.TotalAlimentoKg},{item.TotalMortalidad}");
            }

            return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "reporte_mortalidad.csv");
        }

        private List<ReporteMortalidadItem> ObtenerDatosMortalidad(int? idCorral, DateTime? desde, DateTime? hasta)
        {
            var datos = new List<ReporteMortalidadItem>();

            using (SqlConnection con = cn.ObtenerConexion())
            {
                con.Open();
                string query = @"
                    SELECT c.Nombre AS NombreCorral,
                           DATEFROMPARTS(YEAR(ra.Fecha), MONTH(ra.Fecha), 1) AS Mes,
                           SUM(ra.CantidadKg) AS TotalAlimentoKg,
                           SUM(ra.Mortalidad) AS TotalMortalidad
                    FROM RegistroAlimentacion ra
                    INNER JOIN Corral c ON ra.IdCorral = c.IdCorral
                    WHERE (@idCorral IS NULL OR ra.IdCorral = @idCorral)
                      AND (@desde IS NULL OR ra.Fecha >= @desde)
                      AND (@hasta IS NULL OR ra.Fecha <= @hasta)
                    GROUP BY c.Nombre, YEAR(ra.Fecha), MONTH(ra.Fecha)
                    ORDER BY c.Nombre, Mes;";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@idCorral", (object)idCorral ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@desde", (object)desde ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@hasta", (object)hasta ?? DBNull.Value);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            datos.Add(new ReporteMortalidadItem
                            {
                                NombreCorral = dr["NombreCorral"] as string,
                                Mes = dr.GetDateTime(dr.GetOrdinal("Mes")),
                                TotalAlimentoKg = dr["TotalAlimentoKg"] != DBNull.Value ? dr.GetDecimal(dr.GetOrdinal("TotalAlimentoKg")) : 0,
                                TotalMortalidad = dr["TotalMortalidad"] != DBNull.Value ? dr.GetInt32(dr.GetOrdinal("TotalMortalidad")) : 0
                            });
                        }
                    }
                }
            }

            return datos;
        }

        // GET: Reporte/Carnada
        public ActionResult Carnada(int? idCorral, DateTime? desde, DateTime? hasta)
        {
            var datos = ObtenerDatosCarnada(idCorral, desde, hasta);

            using (SqlConnection con = cn.ObtenerConexion())
            {
                con.Open();
                ViewBag.Corrales = ObtenerCorrales(con);
            }

            ViewBag.IdCorralFiltro = idCorral;
            ViewBag.Desde = desde;
            ViewBag.Hasta = hasta;
            return View(datos);
        }

        // GET: Reporte/CarnadaCsv — exportación (RF: reportes exportables)
        public ActionResult CarnadaCsv(int? idCorral, DateTime? desde, DateTime? hasta)
        {
            var datos = ObtenerDatosCarnada(idCorral, desde, hasta);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Barco,Corral,Mes,TotalToneladas,TotalViajes");
            foreach (var item in datos)
            {
                sb.AppendLine($"{item.NombreBarco},{item.NombreCorral},{item.Mes:yyyy-MM},{item.TotalToneladas},{item.TotalViajes}");
            }

            return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "reporte_carnada.csv");
        }

        private List<ReporteCarnadaItem> ObtenerDatosCarnada(int? idCorral, DateTime? desde, DateTime? hasta)
        {
            var datos = new List<ReporteCarnadaItem>();

            using (SqlConnection con = cn.ObtenerConexion())
            {
                con.Open();
                string query = @"
                    SELECT b.Nombre AS NombreBarco, c.Nombre AS NombreCorral,
                           DATEFROMPARTS(YEAR(da.Fecha), MONTH(da.Fecha), 1) AS Mes,
                           SUM(da.CantidadToneladas) AS TotalToneladas,
                           COUNT(*) AS TotalViajes
                    FROM DistribucionAlimento da
                    INNER JOIN Barco b ON da.IdBarco = b.IdBarco
                    INNER JOIN Corral c ON da.IdCorral = c.IdCorral
                    WHERE (@idCorral IS NULL OR da.IdCorral = @idCorral)
                      AND (@desde IS NULL OR da.Fecha >= @desde)
                      AND (@hasta IS NULL OR da.Fecha <= @hasta)
                    GROUP BY b.Nombre, c.Nombre, YEAR(da.Fecha), MONTH(da.Fecha)
                    ORDER BY c.Nombre, Mes;";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@idCorral", (object)idCorral ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@desde", (object)desde ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@hasta", (object)hasta ?? DBNull.Value);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            datos.Add(new ReporteCarnadaItem
                            {
                                NombreBarco = dr["NombreBarco"] as string,
                                NombreCorral = dr["NombreCorral"] as string,
                                Mes = dr.GetDateTime(dr.GetOrdinal("Mes")),
                                TotalToneladas = dr["TotalToneladas"] != DBNull.Value ? Convert.ToDecimal(dr["TotalToneladas"]) : 0,
                                TotalViajes = dr["TotalViajes"] != DBNull.Value ? dr.GetInt32(dr.GetOrdinal("TotalViajes")) : 0
                            });
                        }
                    }
                }
            }

            return datos;
        }

        private List<SelectListItem> ObtenerCorrales(SqlConnection con)
        {
            var lista = new List<SelectListItem>();
            using (SqlCommand cmd = new SqlCommand("SELECT IdCorral, Nombre FROM Corral ORDER BY Nombre;", con))
            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                while (dr.Read()) lista.Add(new SelectListItem { Value = dr["IdCorral"].ToString(), Text = dr["Nombre"].ToString() });
            }
            return lista;
        }
    }
}
