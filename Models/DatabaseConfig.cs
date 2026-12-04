namespace TCC.Models
{
    public static class DatabaseConfig
    {
        public static string ConnectionString { get; set; } =
            @"Data Source=.\CITADEL;Initial Catalog=consultorio;Integrated Security=True;Connect Timeout=30;Encrypt=False;TrustServerCertificate=True;";
    }
}