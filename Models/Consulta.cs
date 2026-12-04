using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Consulta
    {
        [Required(ErrorMessage = "Informe a Data da Consulta")]
        public DateTime DATA_CONSULTA { get; set; }

        [Required(ErrorMessage = "Informe a Descrição do Problema")]
        public string DESCRICAO { get; set; }

        public bool STATUS_CONSULTA { get; set; }
        public int ID_CONSULTA { get; set; }

        [Required(ErrorMessage = "Informe o Nome do(a) Paciente")]
        public string NOME_PACIENTE { get; set; }

        [Required(ErrorMessage = "Informe o Nome do(a) Médico(a)")]
        public string NOME_MEDICO { get; set; }

        public string CPF_MEDICO { get; set; }
        public string CRM { get; set; }
        public string CPF { get; set; }
        public int ID_PACIENTE { get; set; }
        public string PRONTUARIO { get; set; }

        public Consulta() { }

        public Consulta(DateTime data_consulta, string descricao, bool status_consulta, int id_consulta, string nome_paciente, string nome_medico, string cpf_medico, string crm, string cpf, int id_paciente, string prontuario)
        {
            DATA_CONSULTA = data_consulta;
            DESCRICAO = descricao;
            STATUS_CONSULTA = status_consulta;
            ID_CONSULTA = id_consulta;
            NOME_PACIENTE = nome_paciente;
            NOME_MEDICO = nome_medico;
            CPF_MEDICO = cpf_medico;
            CRM = crm;
            CPF = cpf;
            ID_PACIENTE = id_paciente;
            PRONTUARIO = prontuario;
        }

        public static List<Consulta> GetConsulta()
        {
            var listaConsulta = new List<Consulta>();
            var sql = "SELECT * FROM Consulta";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaConsulta.Add(new Consulta(
                        dr["DATA_CONSULTA"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(dr["DATA_CONSULTA"]),
                        Convert.ToString(dr["DESCRICAO"]),
                        dr["STATUS_CONSULTA"] != DBNull.Value && Convert.ToBoolean(dr["STATUS_CONSULTA"]),
                        Convert.ToInt32(dr["ID_CONSULTA"]),
                        Convert.ToString(dr["NOME_PACIENTE"]),
                        Convert.ToString(dr["NOME_MEDICO"]),
                        Convert.ToString(dr["CPF_MEDICO"]),
                        Convert.ToString(dr["CRM"]),
                        Convert.ToString(dr["CPF"]),
                        Convert.ToInt32(dr["ID_PACIENTE"]),
                        Convert.ToString(dr["PRONTUARIO"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaConsulta;
        }

        public void Salvar()
        {
            var iSQL = ID_CONSULTA == 0
                ? "INSERT INTO Consulta (NOME_PACIENTE, NOME_MEDICO, DATA_CONSULTA, DESCRICAO, STATUS_CONSULTA, CPF_MEDICO, CRM, CPF, ID_PACIENTE, PRONTUARIO) " +
                  "VALUES (@NOME_PACIENTE, @NOME_MEDICO, @DATA_CONSULTA, @DESCRICAO, @STATUS_CONSULTA, @CPF_MEDICO, @CRM, @CPF, @ID_PACIENTE, @PRONTUARIO)"
                : "UPDATE Consulta SET NOME_PACIENTE=@NOME_PACIENTE, NOME_MEDICO=@NOME_MEDICO, DATA_CONSULTA=@DATA_CONSULTA, DESCRICAO=@DESCRICAO, " +
                  "STATUS_CONSULTA=@STATUS_CONSULTA, CPF_MEDICO=@CPF_MEDICO, CRM=@CRM, CPF=@CPF, ID_PACIENTE=@ID_PACIENTE, PRONTUARIO=@PRONTUARIO " +
                  "WHERE ID_CONSULTA=@ID_CONSULTA";

            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                if (ID_CONSULTA != 0)
                    cmd.Parameters.AddWithValue("@ID_CONSULTA", ID_CONSULTA);

                cmd.Parameters.AddWithValue("@NOME_PACIENTE", NOME_PACIENTE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NOME_MEDICO", NOME_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DATA_CONSULTA", DATA_CONSULTA);
                cmd.Parameters.AddWithValue("@DESCRICAO", DESCRICAO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@STATUS_CONSULTA", STATUS_CONSULTA);
                cmd.Parameters.AddWithValue("@CPF_MEDICO", CPF_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CRM", CRM ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CPF", CPF ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ID_PACIENTE", ID_PACIENTE);
                cmd.Parameters.AddWithValue("@PRONTUARIO", PRONTUARIO ?? (object)DBNull.Value);

                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }

        public void Excluir()
        {
            var iSQL = "DELETE FROM Consulta WHERE ID_CONSULTA=@ID_CONSULTA";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@ID_CONSULTA", ID_CONSULTA);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }

        public void GetConsulta(int id)
        {
            var sql = "SELECT * FROM Consulta WHERE ID_CONSULTA=@ID_CONSULTA";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@ID_CONSULTA", id);
                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    ID_CONSULTA = Convert.ToInt32(dr["ID_CONSULTA"]);
                    DATA_CONSULTA = dr["DATA_CONSULTA"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(dr["DATA_CONSULTA"]);
                    DESCRICAO = Convert.ToString(dr["DESCRICAO"]);
                    STATUS_CONSULTA = dr["STATUS_CONSULTA"] != DBNull.Value && Convert.ToBoolean(dr["STATUS_CONSULTA"]);
                    NOME_PACIENTE = Convert.ToString(dr["NOME_PACIENTE"]);
                    NOME_MEDICO = Convert.ToString(dr["NOME_MEDICO"]);
                    CPF_MEDICO = Convert.ToString(dr["CPF_MEDICO"]);
                    CRM = Convert.ToString(dr["CRM"]);
                    CPF = Convert.ToString(dr["CPF"]);
                    ID_PACIENTE = Convert.ToInt32(dr["ID_PACIENTE"]);
                    PRONTUARIO = Convert.ToString(dr["PRONTUARIO"]);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}