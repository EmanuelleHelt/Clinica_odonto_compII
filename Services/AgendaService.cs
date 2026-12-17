using System;
using System.Collections.Generic;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Models;

namespace Clinica_odonto_compII.Services
{
    public class AgendaService
    {
        private readonly AppDbContext _db;

        public static readonly string[] HorariosPadrao =
        {
            "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00"
        };

        public AgendaService(AppDbContext db) => _db = db;

        public List<string> ObterHorariosOcupados(DateTime data, int medicoId)
        {
            var dia = data.Date;
            return _db.Consultas
                .Where(c => c.Data == dia && c.MedicoId == medicoId)
                .Select(c => c.Horario)
                .ToList();
        }

        public List<string> ObterHorariosLivres(DateTime data, int medicoId)
        {
            var ocupados = ObterHorariosOcupados(data, medicoId);
            return HorariosPadrao.Where(h => !ocupados.Contains(h)).ToList();
        }

        public (bool Sucesso, string Mensagem, Consulta? Consulta) Agendar(
            int pacienteId, int medicoId, DateTime data, string horario,
            string procedimento, int? salaId = null, bool ehRetorno = false,
            int? consultaOrigemId = null, string origem = "Recepcao")
        {
            var dia = data.Date;
            if (dia < DateTime.Today)
                return (false, "Não é possível agendar consultas em datas passadas.", null);

            bool conflito = _db.Consultas.Any(c => c.Data == dia && c.Horario == horario && c.MedicoId == medicoId);
            if (conflito)
                return (false, "Este profissional já possui uma consulta marcada neste dia e horário.", null);

            var medico = _db.Medicos.Find(medicoId);
            var consulta = new Consulta
            {
                PacienteId = pacienteId,
                MedicoId = medicoId,
                SalaId = salaId ?? _db.Salas.Select(s => (int?)s.Id).FirstOrDefault(),
                Data = dia,
                Horario = horario,
                Procedimento = string.IsNullOrWhiteSpace(procedimento) ? "Consulta Odontológica" : procedimento.Trim(),
                Prontuario = medico?.ProntuarioBase, // RNF012: Prontuário base do médico
                EhRetorno = ehRetorno,
                ConsultaOrigemId = consultaOrigemId,
                OrigemAgendamento = origem
            };

            _db.Consultas.Add(consulta);
            _db.SaveChanges();
            return (true, "Consulta agendada com sucesso!", consulta);
        }

        public static int CalcularIdade(DateTime nascimento)
        {
            var hoje = DateTime.Today;
            var idade = hoje.Year - nascimento.Year;
            if (nascimento.Date > hoje.AddYears(-idade)) idade--;
            return Math.Max(0, idade);
        }
    }
}