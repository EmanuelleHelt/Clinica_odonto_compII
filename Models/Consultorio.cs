using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Consultorio
    {
        [Required(ErrorMessage = "Informe o Nome do Consultório")]
        public string NOME_CONSULTORIO { get; set; }

        [Required(ErrorMessage = "Informe o Telefone")]
        public string TELEFONE { get; set; }

        public string EMAIL { get; set; }

        [Required(ErrorMessage = "Informe o CPF/CNPJ do Consultório")]
        public string CPF_CNPJ { get; set; }

        [Required(ErrorMessage = "Informe o CEP do Consultório")]
        public string CEP { get; set; }

        [Required(ErrorMessage = "Informe o Número da Rua do Consultório")]
        public int NUMERO { get; set; }

        public string COMPLEMENTO { get; set; }
        public string CNES { get; set; }

        public Consultorio() { }

        public Consultorio(string nome_consultorio, string telefone, string email, string cpf_cnpj, string cep, int numero, string complemento, string cnes)
        {
            NOME_CONSULTORIO = nome_consultorio;
            TELEFONE = telefone;
            EMAIL = email;
            CPF_CNPJ = cpf_cnpj;
            CEP = cep;
            NUMERO = numero;
            COMPLEMENTO = complemento;
            CNES = cnes;
        }

        public static List<Consultorio> GetConsultorio()
        {
            var listaConsultorio = new List<Consultorio>();
            var sql = "SELECT * FROM Consultorio";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaConsultorio.Add(new Consultorio(
                        Convert.ToString(dr["NOME_CONSULTORIO"]),
                        Convert.ToString(dr["TELEFONE"]),
                        Convert.ToString(dr["EMAIL"]),
                        Convert.ToString(dr["CPF_CNPJ"]),
                        Convert.ToString(dr["CEP"]),
                        dr["NUMERO"] == DBNull.Value ? 0 : Convert.ToInt32(dr["NUMERO"]),
                        Convert.ToString(dr["COMPLEMENTO"]),
                        Convert.ToString(dr["CNES"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaConsultorio;
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Consultorio (NOME_CONSULTORIO, CEP, TELEFONE, EMAIL, CPF_CNPJ)" +
                       " VALUES (@NOME_CONSULTORIO, @CEP, @TELEFONE, @EMAIL, @CPF_CNPJ)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@NOME_CONSULTORIO", NOME_CONSULTORIO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CEP", CEP ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TELEFONE", TELEFONE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@EMAIL", EMAIL ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CPF_CNPJ", CPF_CNPJ ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}