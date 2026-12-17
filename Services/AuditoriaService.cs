using System;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Models;
using Microsoft.AspNetCore.Http;

namespace Clinica_odonto_compII.Services
{
    public class AuditoriaService
    {
        private readonly AppDbContext _db;
        public AuditoriaService(AppDbContext db) => _db = db;

        public void Registrar(HttpContext? http, string acao, string? detalhes = null, string? loginOverride = null, string? papelOverride = null)
        {
            try
            {
                var login = loginOverride ?? http?.Session.GetString("UsuarioLogin") ?? "sistema";
                var papel = papelOverride ?? http?.Session.GetString("Papel") ?? "sistema";

                _db.LogsAuditoria.Add(new LogAuditoria
                {
                    DataHora = DateTime.Now,
                    UsuarioLogin = login,
                    Papel = papel,
                    Acao = acao,
                    Detalhes = detalhes
                });
                _db.SaveChanges();
            }
            catch
            {
                // Nunca derruba a operação principal por falha de log
            }
        }
    }
}