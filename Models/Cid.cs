using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Cid
    {
        [Required(ErrorMessage = "Informe o CID")]
        public string CID { get; set; }

        public string GRUPO { get; set; }
        public string SUBGRUPO { get; set; }
        public string CLASSIFICACAO { get; set; }

        [Required(ErrorMessage = "Informe a Descrição do CID")]
        public string DESCRICAO { get; set; }

        public Cid() { }

        public Cid(string cid, string grupo, string subgrupo, string classificacao, string descricao)
        {
            CID = cid;
            GRUPO = grupo;
            SUBGRUPO = subgrupo;
            CLASSIFICACAO = classificacao;
            DESCRICAO = descricao;
        }

        public static List<Cid> GetCid()
        {
            var listaCid = new List<Cid>();
            var sql = "SELECT * FROM Cid";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaCid.Add(new Cid(
                        Convert.ToString(dr["CID"]),
                        Convert.ToString(dr["GRUPO"]),
                        Convert.ToString(dr["SUBGRUPO"]),
                        Convert.ToString(dr["CLASSIFICACAO"]),
                        Convert.ToString(dr["DESCRICAO"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaCid;
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Cid (CID, GRUPO, SUBGRUPO, CLASSIFICACAO, DESCRICAO) " +
                       "VALUES (@CID, @GRUPO, @SUBGRUPO, @CLASSIFICACAO, @DESCRICAO)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@CID", CID ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@GRUPO", GRUPO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SUBGRUPO", SUBGRUPO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CLASSIFICACAO", CLASSIFICACAO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DESCRICAO", DESCRICAO ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}