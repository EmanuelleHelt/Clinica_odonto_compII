using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Paciente
    {
        public int ID_PACIENTE { get; set; }

        [Required(ErrorMessage = "Informe o Nome do(a) Paciente")]
        public string NOME_PACIENTE { get; set; }

        [Required(ErrorMessage = "Informe o CPF do(a) Paciente")]
        public string CPF { get; set; }

        [Required(ErrorMessage = "Informe o Registro Geral do(a) Paciente")]
        public string RG { get; set; }

        [Required(ErrorMessage = "Informe o Telefone/Celular do(a) Paciente")]
        public string TELEFONE { get; set; }

        [Required(ErrorMessage = "Informe o E-mail do(a) Paciente")]
        public string EMAIL { get; set; }

        [Required(ErrorMessage = "Informe a Data de Nascimento do(a) Paciente")]
        public DateTime DATA_NASCIMENTO { get; set; }

        [Required(ErrorMessage = "Informe o Sexo Biológico do(a) Paciente")]
        public string SEXO_BIOLOGICO { get; set; }

        [Required(ErrorMessage = "Informe a Idade do(a) Paciente")]
        public int IDADE { get; set; }

        public string SANGUE { get; set; }

        [Required(ErrorMessage = "Informe a Nacionalidade do(a) Paciente")]
        public string NACIONALIDADE { get; set; }

        [Required(ErrorMessage = "Informe o Surgimento do Cadastro do(a) Paciente")]
        public DateTime SURGIMENTO { get; set; }

        public DateTime EDICAO { get; set; }

        [Required(ErrorMessage = "Informe o CEP do(a) Paciente")]
        public string CEP { get; set; }

        [Required(ErrorMessage = "Informe o Número da Rua do(a) Paciente")]
        public int NUMERO { get; set; }

        public string COMPLEMENTO { get; set; }
        public string PESO { get; set; }
        public string ALTURA { get; set; }

        public Paciente() { }

        public Paciente(int id_paciente, string nome_paciente, string cpf, string rg, string telefone, string email, DateTime data_nascimento, string sexo_biologico, int idade, string sangue, string nacionalidade, DateTime surgimento, DateTime edicao, string cep, int numero, string complemento, string peso, string altura)
        {
            ID_PACIENTE = id_paciente;
            NOME_PACIENTE = nome_paciente;
            CPF = cpf;
            RG = rg;
            TELEFONE = telefone;
            EMAIL = email;
            DATA_NASCIMENTO = data_nascimento;
            SEXO_BIOLOGICO = sexo_biologico;
            IDADE = idade;
            SANGUE = sangue;
            NACIONALIDADE = nacionalidade;
            SURGIMENTO = surgimento;
            EDICAO = edicao;
            CEP = cep;
            NUMERO = numero;
            COMPLEMENTO = complemento;
            PESO = peso;
            ALTURA = altura;
        }

        public static List<Paciente> GetPaciente()
        {
            var listaPaciente = new List<Paciente>();
            var sql = "SELECT * FROM Paciente";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaPaciente.Add(new Paciente(
                        Convert.ToInt32(dr["ID_PACIENTE"]),
                        Convert.ToString(dr["NOME_PACIENTE"]),
                        Convert.ToString(dr["CPF"]),
                        Convert.ToString(dr["RG"]),
                        Convert.ToString(dr["TELEFONE"]),
                        Convert.ToString(dr["EMAIL"]),
                        Convert.ToDateTime(dr["DATA_NASCIMENTO"]),
                        Convert.ToString(dr["SEXO_BIOLOGICO"]),
                        Convert.ToInt32(dr["IDADE"]),
                        Convert.ToString(dr["SANGUE"]),
                        Convert.ToString(dr["NACIONALIDADE"]),
                        Convert.ToDateTime(dr["SURGIMENTO"]),
                        Convert.ToDateTime(dr["EDICAO"]),
                        Convert.ToString(dr["CEP"]),
                        Convert.ToInt32(dr["NUMERO"]),
                        Convert.ToString(dr["COMPLEMENTO"]),
                        Convert.ToString(dr["PESO"]),
                        Convert.ToString(dr["ALTURA"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaPaciente;
        }

        public void Salvar()
        {
            var iSQL = ID_PACIENTE == 0
                ? "INSERT INTO Paciente (NOME_PACIENTE, CPF, RG, TELEFONE, EMAIL, DATA_NASCIMENTO, SEXO_BIOLOGICO, IDADE, SANGUE, NACIONALIDADE, EDICAO, SURGIMENTO, CEP, NUMERO, COMPLEMENTO, PESO, ALTURA)" +
                  " VALUES (@NOME_PACIENTE, @CPF, @RG, @TELEFONE, @EMAIL, @DATA_NASCIMENTO, @SEXO_BIOLOGICO, @IDADE, @SANGUE, @NACIONALIDADE, @EDICAO, @SURGIMENTO, @CEP, @NUMERO, @COMPLEMENTO, @PESO, @ALTURA)"
                : "UPDATE Paciente SET NOME_PACIENTE=@NOME_PACIENTE, CPF=@CPF, RG=@RG, TELEFONE=@TELEFONE, EMAIL=@EMAIL, DATA_NASCIMENTO=@DATA_NASCIMENTO, SEXO_BIOLOGICO=@SEXO_BIOLOGICO, IDADE=@IDADE, SANGUE=@SANGUE, NACIONALIDADE=@NACIONALIDADE, EDICAO=@EDICAO, SURGIMENTO=@SURGIMENTO, CEP=@CEP, NUMERO=@NUMERO, COMPLEMENTO=@COMPLEMENTO, PESO=@PESO, ALTURA=@ALTURA WHERE ID_PACIENTE=@ID_PACIENTE";

            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                if (ID_PACIENTE != 0)
                    cmd.Parameters.AddWithValue("@ID_PACIENTE", ID_PACIENTE);

                cmd.Parameters.AddWithValue("@NOME_PACIENTE", NOME_PACIENTE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CPF", CPF ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@RG", RG ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TELEFONE", TELEFONE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@EMAIL", EMAIL ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DATA_NASCIMENTO", DATA_NASCIMENTO);
                cmd.Parameters.AddWithValue("@SEXO_BIOLOGICO", SEXO_BIOLOGICO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@IDADE", IDADE);
                cmd.Parameters.AddWithValue("@SANGUE", SANGUE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NACIONALIDADE", NACIONALIDADE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@EDICAO", EDICAO);
                cmd.Parameters.AddWithValue("@SURGIMENTO", SURGIMENTO);
                cmd.Parameters.AddWithValue("@CEP", CEP ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@NUMERO", NUMERO);
                cmd.Parameters.AddWithValue("@COMPLEMENTO", COMPLEMENTO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@PESO", PESO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ALTURA", ALTURA ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }

        public void Excluir()
        {
            var iSQL = "DELETE FROM Paciente WHERE ID_PACIENTE=@ID_PACIENTE";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@ID_PACIENTE", ID_PACIENTE);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }

        public static Paciente GetPacienteById(int id)
        {
            var sql = "SELECT * FROM Paciente WHERE ID_PACIENTE=@ID_PACIENTE";
            using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
            cn.Open();
            using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@ID_PACIENTE", id);
            using var dr = cmd.ExecuteReader();
            if (dr.Read())
            {
                return new Paciente(
                    Convert.ToInt32(dr["ID_PACIENTE"]),
                    Convert.ToString(dr["NOME_PACIENTE"]),
                    Convert.ToString(dr["CPF"]),
                    Convert.ToString(dr["RG"]),
                    Convert.ToString(dr["TELEFONE"]),
                    Convert.ToString(dr["EMAIL"]),
                    Convert.ToDateTime(dr["DATA_NASCIMENTO"]),
                    Convert.ToString(dr["SEXO_BIOLOGICO"]),
                    Convert.ToInt32(dr["IDADE"]),
                    Convert.ToString(dr["SANGUE"]),
                    Convert.ToString(dr["NACIONALIDADE"]),
                    Convert.ToDateTime(dr["SURGIMENTO"]),
                    Convert.ToDateTime(dr["EDICAO"]),
                    Convert.ToString(dr["CEP"]),
                    Convert.ToInt32(dr["NUMERO"]),
                    Convert.ToString(dr["COMPLEMENTO"]),
                    Convert.ToString(dr["PESO"]),
                    Convert.ToString(dr["ALTURA"])
                );
            }
            return null;
        }

        public void GetPaciente(int id)
        {
            var sql = "SELECT * FROM Paciente WHERE ID_PACIENTE=@ID_PACIENTE";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@ID_PACIENTE", id);
                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    ID_PACIENTE = id;
                    NOME_PACIENTE = Convert.ToString(dr["NOME_PACIENTE"]);
                    CPF = Convert.ToString(dr["CPF"]);
                    RG = Convert.ToString(dr["RG"]);
                    TELEFONE = Convert.ToString(dr["TELEFONE"]);
                    EMAIL = Convert.ToString(dr["EMAIL"]);
                    DATA_NASCIMENTO = Convert.ToDateTime(dr["DATA_NASCIMENTO"]);
                    SEXO_BIOLOGICO = Convert.ToString(dr["SEXO_BIOLOGICO"]);
                    IDADE = Convert.ToInt32(dr["IDADE"]);
                    SANGUE = Convert.ToString(dr["SANGUE"]);
                    NACIONALIDADE = Convert.ToString(dr["NACIONALIDADE"]);
                    EDICAO = Convert.ToDateTime(dr["EDICAO"]);
                    SURGIMENTO = Convert.ToDateTime(dr["SURGIMENTO"]);
                    CEP = Convert.ToString(dr["CEP"]);
                    NUMERO = Convert.ToInt32(dr["NUMERO"]);
                    COMPLEMENTO = Convert.ToString(dr["COMPLEMENTO"]);
                    PESO = Convert.ToString(dr["PESO"]);
                    ALTURA = Convert.ToString(dr["ALTURA"]);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}