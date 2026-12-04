using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class ConsultaContagem
    {
        public int ID_CONSULTA { get; set; }
        public DateTime DATA_CONSULTA { get; set; }

        public ConsultaContagem() { }

        public ConsultaContagem(int id_consulta, DateTime data_consulta)
        {
            ID_CONSULTA = id_consulta;
            DATA_CONSULTA = data_consulta;
        }

        public static List<ConsultaContagem> GetConsultaContagem()
        {
            var listaConsultaContagem = new List<ConsultaContagem>();
            var sql = "SELECT DATA_CONSULTA, COUNT(ID_CONSULTA) AS ID_CONSULTA FROM Consulta WHERE DATA_CONSULTA IS NOT NULL GROUP BY DATA_CONSULTA";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaConsultaContagem.Add(new ConsultaContagem(
                        Convert.ToInt32(dr["ID_CONSULTA"]),
                        Convert.ToDateTime(dr["DATA_CONSULTA"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaConsultaContagem;
        }
    }
}