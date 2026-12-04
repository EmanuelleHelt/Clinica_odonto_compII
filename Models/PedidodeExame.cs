using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class PedidodeExame
    {
        public int ID_PEDIDO_DE_EXAME { get; set; }
        public string NOME_PACIENTE { get; set; }
        public string NOME_MEDICO { get; set; }
        public string TIPO_EXAME { get; set; }
        public string MOTIVO_SOLICITACAO { get; set; }
        public string LOCALIZACAO_EXAME { get; set; }
        public string CID { get; set; }
        public DateTime DATA_CRIACAO_PEDIDO { get; set; }
        public string CPF_MEDICO { get; set; }
        public string CRM { get; set; }
        public string CPF { get; set; }
        public int ID_PACIENTE { get; set; }

        public PedidodeExame() { }

        public PedidodeExame(int id_pedido_de_exame, string nome_paciente, string nome_medico, string tipo_exame, string motivo_solicitacao, string localizacao_exame, string cid, DateTime data_criacao_pedido, string cpf_medico, string crm, string cpf, int id_paciente)
        {
            ID_PEDIDO_DE_EXAME = id_pedido_de_exame;
            NOME_PACIENTE = nome_paciente;
            NOME_MEDICO = nome_medico;
            TIPO_EXAME = tipo_exame;
            MOTIVO_SOLICITACAO = motivo_solicitacao;
            LOCALIZACAO_EXAME = localizacao_exame;
            CID = cid;
            DATA_CRIACAO_PEDIDO = data_criacao_pedido;
            CPF_MEDICO = cpf_medico;
            CRM = crm;
            CPF = cpf;
            ID_PACIENTE = id_paciente;
        }

        public static List<PedidodeExame> GetPedidodeExame()
        {
            var listaPedidodeExame = new List<PedidodeExame>();
            var sql = "SELECT * FROM Pedido_de_Exame";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaPedidodeExame.Add(new PedidodeExame(
                        Convert.ToInt32(dr["ID_PEDIDO_DE_EXAME"]),
                        Convert.ToString(dr["NOME_PACIENTE"]),
                        Convert.ToString(dr["NOME_MEDICO"]),
                        Convert.ToString(dr["TIPO_EXAME"]),
                        Convert.ToString(dr["MOTIVO_SOLICITACAO"]),
                        Convert.ToString(dr["LOCALIZACAO_EXAME"]),
                        Convert.ToString(dr["CID"]),
                        Convert.ToDateTime(dr["DATA_CRIACAO_PEDIDO"]),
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
            return listaPedidodeExame;
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Pedido_de_Exame (NOME_MEDICO, NOME_PACIENTE, TIPO_EXAME, MOTIVO_SOLICITACAO, LOCALIZACAO_EXAME, CID, DATA_CRIACAO_PEDIDO, CPF_MEDICO, CRM, CPF, ID_PACIENTE)" +
                       " VALUES (@NOME_MEDICO, @NOME_PACIENTE, @TIPO_EXAME, @MOTIVO_SOLICITACAO, @LOCALIZACAO_EXAME, @CID, @DATA_CRIACAO_PEDIDO, @CPF_MEDICO, @CRM, @CPF, @ID_PACIENTE)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@NOME_PACIENTE", NOME_PACIENTE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NOME_MEDICO", NOME_MEDICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TIPO_EXAME", TIPO_EXAME ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@MOTIVO_SOLICITACAO", MOTIVO_SOLICITACAO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@LOCALIZACAO_EXAME", LOCALIZACAO_EXAME ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CID", CID ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DATA_CRIACAO_PEDIDO", DATA_CRIACAO_PEDIDO);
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