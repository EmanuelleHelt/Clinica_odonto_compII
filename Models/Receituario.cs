using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Receituario
    {
        public int ID_RECEITUARIO { get; set; }
        public string NOME_PACIENTE { get; set; }
        public string NOME_MEDICO { get; set; }
        public string NOME_DOSE_MEDICAMENTO { get; set; }
        public string QUANTIDADE { get; set; }
        public string TEMPO_MEDICAMENTO { get; set; }
        public string CID { get; set; }
        public DateTime DATA_CRIACAO_RECEITUARIO { get; set; }
        public string CPF_MEDICO { get; set; }
        public string CRM { get; set; }
        public string CPF { get; set; }
        public int ID_PACIENTE { get; set; }
        public int NUMERO_MEDICAMENTO { get; set; }

        public Receituario() { }

        public Receituario(int id_receituario, string nome_paciente, string nome_medico, string nome_dose_medicamento, string quantidade, string tempo_medicamento, string cid, DateTime data_criacao_receituario, string cpf_medico, string crm, string cpf, int id_paciente, int numero_medicamento)
        {
            ID_RECEITUARIO = id_receituario;
            NOME_PACIENTE = nome_paciente;
            NOME_MEDICO = nome_medico;
            NOME_DOSE_MEDICAMENTO = nome_dose_medicamento;
            QUANTIDADE = quantidade;
            TEMPO_MEDICAMENTO = tempo_medicamento;
            CID = cid;
            DATA_CRIACAO_RECEITUARIO = data_criacao_receituario;
            CPF_MEDICO = cpf_medico;
            CRM = crm;
            CPF = cpf;
            ID_PACIENTE = id_paciente;
            NUMERO_MEDICAMENTO = numero_medicamento;
        }

        public static List<Receituario> GetReceituario()
        {
            var listaReceituario = new List<Receituario>();
            var sql = "SELECT * FROM Receituario";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaReceituario.Add(new Receituario(
                        Convert.ToInt32(dr["ID_RECEITUARIO"]),
                        Convert.ToString(dr["NOME_PACIENTE"]),
                        Convert.ToString(dr["NOME_MEDICO"]),
                        Convert.ToString(dr["NOME_DOSE_MEDICAMENTO"]),
                        Convert.ToString(dr["QUANTIDADE"]),
                        Convert.ToString(dr["TEMPO_MEDICAMENTO"]),
                        Convert.ToString(dr["CID"]),
                        Convert.ToDateTime(dr["DATA_CRIACAO_RECEITUARIO"]),
                        Convert.ToString(dr["CPF_MEDICO"]),
                        Convert.ToString(dr["CRM"]),
                        Convert.ToString(dr["CPF"]),
                        Convert.ToInt32(dr["ID_PACIENTE"]),
                        Convert.ToInt32(dr["NUMERO_MEDICAMENTO"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaReceituario;
        }

        public void GetReceituario(int id)
        {
            var sql = "SELECT * FROM Receituario WHERE ID_RECEITUARIO=@ID_RECEITUARIO";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@ID_RECEITUARIO", id);
                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    ID_RECEITUARIO = Convert.ToInt32(dr["ID_RECEITUARIO"]);
                    NOME_PACIENTE = Convert.ToString(dr["NOME_PACIENTE"]);
                    NOME_MEDICO = Convert.ToString(dr["NOME_MEDICO"]);
                    NOME_DOSE_MEDICAMENTO = Convert.ToString(dr["NOME_DOSE_MEDICAMENTO"]);
                    QUANTIDADE = Convert.ToString(dr["QUANTIDADE"]);
                    TEMPO_MEDICAMENTO = Convert.ToString(dr["TEMPO_MEDICAMENTO"]);
                    CID = Convert.ToString(dr["CID"]);
                    DATA_CRIACAO_RECEITUARIO = Convert.ToDateTime(dr["DATA_CRIACAO_RECEITUARIO"]);
                    CPF_MEDICO = Convert.ToString(dr["CPF_MEDICO"]);
                    CRM = Convert.ToString(dr["CRM"]);
                    CPF = Convert.ToString(dr["CPF"]);
                    ID_PACIENTE = Convert.ToInt32(dr["ID_PACIENTE"]);
                    NUMERO_MEDICAMENTO = Convert.ToInt32(dr["NUMERO_MEDICAMENTO"]);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Receituario (NOME_PACIENTE, NOME_MEDICO, NOME_DOSE_MEDICAMENTO, QUANTIDADE, TEMPO_MEDICAMENTO, CID, DATA_CRIACAO_RECEITUARIO, CPF_MEDICO, CRM, CPF, ID_PACIENTE, NUMERO_MEDICAMENTO) " +
                       "VALUES (@NOME_PACIENTE, @NOME_MEDICO, @NOME_DOSE_MEDICAMENTO, @QUANTIDADE, @TEMPO_MEDICAMENTO, @CID, @DATA_CRIACAO_RECEITUARIO, @CPF_MEDICO, @CRM, @CPF, @ID_PACIENTE, @NUMERO_MEDICAMENTO)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@NOME_PACIENTE", NOME_PACIENTE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NOME_MEDICO", NOME_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NOME_DOSE_MEDICAMENTO", NOME_DOSE_MEDICAMENTO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@QUANTIDADE", QUANTIDADE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TEMPO_MEDICAMENTO", TEMPO_MEDICAMENTO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CID", CID ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DATA_CRIACAO_RECEITUARIO", DATA_CRIACAO_RECEITUARIO);
                cmd.Parameters.AddWithValue("@CPF_MEDICO", CPF_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CRM", CRM ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CPF", CPF ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ID_PACIENTE", ID_PACIENTE);
                cmd.Parameters.AddWithValue("@NUMERO_MEDICAMENTO", NUMERO_MEDICAMENTO);

                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}