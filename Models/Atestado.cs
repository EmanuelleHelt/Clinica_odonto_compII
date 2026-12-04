using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Atestado
    {
        public int ID_ATESTADO { get; set; }

        [Required(ErrorMessage = "Informe o Nome do Paciente")]
        public string NOME_PACIENTE { get; set; }

        [Required(ErrorMessage = "Informe o Nome do Médico")]
        public string NOME_MEDICO { get; set; }

        [Required(ErrorMessage = "Informe o Motivo do Atestado")]
        public string MOTIVO_ATESTADO { get; set; }

        [Required(ErrorMessage = "Informe os Dias do Atestado")]
        public string DIAS_ATESTADO { get; set; }

        public string CID { get; set; }

        [Required(ErrorMessage = "Informe a Data de Criação do Atestado")]
        public DateTime DATA_CRIACAO_ATESTADO { get; set; }

        public string CPF_MEDICO { get; set; }
        public string CRM { get; set; }
        public string CPF { get; set; }
        public int ID_PACIENTE { get; set; }

        public Atestado() { }

        public Atestado(int id_atestado, string nome_paciente, string nome_medico, string motivo_atestado, string dias_atestado, string cid, DateTime data_criacao_atestado, string cpf_medico, string crm, string cpf, int id_paciente)
        {
            ID_ATESTADO = id_atestado;
            NOME_PACIENTE = nome_paciente;
            NOME_MEDICO = nome_medico;
            MOTIVO_ATESTADO = motivo_atestado;
            DIAS_ATESTADO = dias_atestado;
            CID = cid;
            DATA_CRIACAO_ATESTADO = data_criacao_atestado;
            CPF_MEDICO = cpf_medico;
            CRM = crm;
            CPF = cpf;
            ID_PACIENTE = id_paciente;
        }

        public static List<Atestado> GetAtestado()
        {
            var listaAtestado = new List<Atestado>();
            var sql = "SELECT * FROM Atestado";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaAtestado.Add(new Atestado(
                        Convert.ToInt32(dr["ID_ATESTADO"]),
                        Convert.ToString(dr["NOME_PACIENTE"]),
                        Convert.ToString(dr["NOME_MEDICO"]),
                        Convert.ToString(dr["MOTIVO_ATESTADO"]),
                        Convert.ToString(dr["DIAS_ATESTADO"]),
                        Convert.ToString(dr["CID"]),
                        Convert.ToDateTime(dr["DATA_CRIACAO_ATESTADO"]),
                        Convert.ToString(dr["CPF_MEDICO"]),
                        Convert.ToString(dr["CRM"]),
                        Convert.ToString(dr["CPF"]),
                        Convert.ToInt32(dr["ID_PACIENTE"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaAtestado;
        }

        public void GetAtestado(int id)
        {
            var sql = "SELECT * FROM Atestado WHERE ID_ATESTADO=@ID_ATESTADO";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@ID_ATESTADO", id);
                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    ID_ATESTADO = Convert.ToInt32(dr["ID_ATESTADO"]);
                    NOME_PACIENTE = Convert.ToString(dr["NOME_PACIENTE"]);
                    NOME_MEDICO = Convert.ToString(dr["NOME_MEDICO"]);
                    MOTIVO_ATESTADO = Convert.ToString(dr["MOTIVO_ATESTADO"]);
                    DIAS_ATESTADO = Convert.ToString(dr["DIAS_ATESTADO"]);
                    CID = Convert.ToString(dr["CID"]);
                    DATA_CRIACAO_ATESTADO = Convert.ToDateTime(dr["DATA_CRIACAO_ATESTADO"]);
                    CPF_MEDICO = Convert.ToString(dr["CPF_MEDICO"]);
                    CRM = Convert.ToString(dr["CRM"]);
                    CPF = Convert.ToString(dr["CPF"]);
                    ID_PACIENTE = Convert.ToInt32(dr["ID_PACIENTE"]);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Atestado (NOME_PACIENTE, NOME_MEDICO, MOTIVO_ATESTADO, DIAS_ATESTADO, CID, DATA_CRIACAO_ATESTADO, CPF_MEDICO, CRM, CPF, ID_PACIENTE) " +
                       "VALUES (@NOME_PACIENTE, @NOME_MEDICO, @MOTIVO_ATESTADO, @DIAS_ATESTADO, @CID, @DATA_CRIACAO_ATESTADO, @CPF_MEDICO, @CRM, @CPF, @ID_PACIENTE)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@NOME_PACIENTE", NOME_PACIENTE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NOME_MEDICO", NOME_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@MOTIVO_ATESTADO", MOTIVO_ATESTADO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DIAS_ATESTADO", DIAS_ATESTADO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CID", CID ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DATA_CRIACAO_ATESTADO", DATA_CRIACAO_ATESTADO);
                cmd.Parameters.AddWithValue("@CPF_MEDICO", CPF_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CRM", CRM ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CPF", CPF ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ID_PACIENTE", ID_PACIENTE);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}