using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class Usuario
    {
        public int ID_USUARIO { get; set; }

        [Display(Name = "Senha")]
        [Required(ErrorMessage = "Informe a Senha do Usuário")]
        public string SENHA { get; set; }

        [Display(Name = "E-mail")]
        [Required(ErrorMessage = "Informe o E-mail do Usuário")]
        public string EMAIL { get; set; }

        [Display(Name = "Tipo de Usuário")]
        [Required(ErrorMessage = "Informe o Tipo de Usuário")]
        public int TIPO_USUARIO { get; set; }

        public Usuario() { }

        public Usuario(int id_usuario, string senha, string email, int tipo_usuario)
        {
            ID_USUARIO = id_usuario;
            SENHA = senha;
            EMAIL = email;
            TIPO_USUARIO = tipo_usuario;
        }

        public static List<Usuario> GetUsuario()
        {
            var listaUsuario = new List<Usuario>();
            var sql = "SELECT * FROM Usuario";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(sql, cn);
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    listaUsuario.Add(new Usuario(
                        Convert.ToInt32(dr["ID_USUARIO"]),
                        Convert.ToString(dr["SENHA"]),
                        Convert.ToString(dr["EMAIL"]),
                        Convert.ToInt32(dr["TIPO_USUARIO"])
                    ));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return listaUsuario;
        }

        public void Salvar()
        {
            var iSQL = "INSERT INTO Usuario (EMAIL, SENHA, TIPO_USUARIO) VALUES (@EMAIL, @SENHA, @TIPO_USUARIO)";
            try
            {
                using var cn = new SqlConnection(DatabaseConfig.ConnectionString);
                cn.Open();
                using var cmd = new SqlCommand(iSQL, cn);
                cmd.Parameters.AddWithValue("@EMAIL", EMAIL ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SENHA", SENHA ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TIPO_USUARIO", TIPO_USUARIO);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Falha: " + ex.Message);
            }
        }
    }
}