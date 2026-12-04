using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Medicamento
    {
        [Required(ErrorMessage = "Informe o Nome e a Dose do Medicamento")]
        public string NOME_DOSE_MEDICAMENTO { get; set; }

        public Medicamento() { }

        public Medicamento(string nome_dose_medicamento)
        {
            NOME_DOSE_MEDICAMENTO = nome_dose_medicamento;
        }

        public static List<Medicamento> GetMedicamento()
        {
            var listaMedicamento = new List<Medicamento>();
            var sql = "SELECT * FROM Medicamento";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaMedicamento.Add(new Medicamento(
                        Convert.ToString(dr["NOME_DOSE_MEDICAMENTO"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaMedicamento;
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Medicamento (NOME_DOSE_MEDICAMENTO) VALUES (@NOME_DOSE_MEDICAMENTO)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@NOME_DOSE_MEDICAMENTO", NOME_DOSE_MEDICAMENTO ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}