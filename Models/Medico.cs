using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Medico
    {
        public int ID_MEDICO { get; set; }

        [Required(ErrorMessage = "Informe o Nome do(a) Médico(a)")]
        public string NOME_MEDICO { get; set; }

        public int ID_USUARIO { get; set; }

        [Required(ErrorMessage = "Informe o CRM do(a) Médico(a)")]
        public string CRM { get; set; }

        [Required(ErrorMessage = "Informe o CPF do(a) Médico(a)")]
        public string CPF_MEDICO { get; set; }

        public string ESPECIALIDADE { get; set; }

        public Medico() { }

        public Medico(int id_medico, string nome_medico, int id_usuario, string crm, string cpf_medico, string especialidade)
        {
            ID_MEDICO = id_medico;
            NOME_MEDICO = nome_medico;
            ID_USUARIO = id_usuario;
            CRM = crm;
            CPF_MEDICO = cpf_medico;
            ESPECIALIDADE = especialidade;
        }

        public static List<Medico> GetMedico()
        {
            var listaMedico = new List<Medico>();
            var sql = "SELECT * FROM Medico";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaMedico.Add(new Medico(
                        Convert.ToInt32(dr["ID_MEDICO"]),
                        Convert.ToString(dr["NOME_MEDICO"]),
                        Convert.ToInt32(dr["ID_USUARIO"]),
                        Convert.ToString(dr["CRM"]),
                        Convert.ToString(dr["CPF_MEDICO"]),
                        Convert.ToString(dr["ESPECIALIDADE"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaMedico;
        }
    }
}