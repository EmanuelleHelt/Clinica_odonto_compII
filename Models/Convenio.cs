using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Convenio
    {
        [Required(ErrorMessage = "Informe o Nome do Convênio")]
        public string NOME_CONVENIO { get; set; }

        public string NOME_FANTASIA { get; set; }

        [Required(ErrorMessage = "Informe o Registro ANS do Convênio")]
        public string REGISTRO_ANS { get; set; }

        [Required(ErrorMessage = "Informe o Status do Convênio")]
        public string STATUS { get; set; }

        public Convenio() { }

        public Convenio(string nome_convenio, string nome_fantasia, string registro_ans, string status)
        {
            NOME_CONVENIO = nome_convenio;
            NOME_FANTASIA = nome_fantasia;
            REGISTRO_ANS = registro_ans;
            STATUS = status;
        }

        public static List<Convenio> GetConvenio()
        {
            var listaConvenio = new List<Convenio>();
            var sql = "SELECT * FROM Convenio";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaConvenio.Add(new Convenio(
                        Convert.ToString(dr["NOME_CONVENIO"]),
                        Convert.ToString(dr["NOME_FANTASIA"]),
                        Convert.ToString(dr["REGISTRO_ANS"]),
                        Convert.ToString(dr["STATUS"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaConvenio;
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Convenio (NOME_CONVENIO, NOME_FANTASIA, REGISTRO_ANS, STATUS)" +
                       " VALUES (@NOME_CONVENIO, @NOME_FANTASIA, @REGISTRO_ANS, @STATUS)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@NOME_CONVENIO", NOME_CONVENIO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NOME_FANTASIA", NOME_FANTASIA ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@REGISTRO_ANS", REGISTRO_ANS ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@STATUS", STATUS ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}