using System;
using Microsoft.Data.SqlClient;

namespace TCC.Models
{
    public class ValidarUsuario
    {
        public static bool ValidarUsuarios(string email, string senha, int tipoUsuario)
        {
            try
            {
                using var conexao = new SqlConnection(DatabaseConfig.ConnectionString);
                conexao.Open();

                var sql = "SELECT COUNT(*) FROM Usuario WHERE EMAIL = @EMAIL AND SENHA = @SENHA AND TIPO_USUARIO = @TIPO_USUARIO";
                using var cmd = new SqlCommand(sql, conexao);
                cmd.Parameters.AddWithValue("@EMAIL", email ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SENHA", senha ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TIPO_USUARIO", tipoUsuario);

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erro ao validar usuário: " + ex.Message);
                return false;
            }
        }
    }
}