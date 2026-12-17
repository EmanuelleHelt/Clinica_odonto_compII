using System;
using System.Collections.Generic;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Models;

namespace Clinica_odonto_compII.Services
{
    public class AgendaService
    {
        public static readonly string[] HorariosPadrao =
        {
            "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00"
        };

        private readonly AppDbContext _db;

        public AgendaService(AppDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Exige antecedência mínima de 2 horas a partir de agora.
        /// Se quiser bloquear o dia inteiro de hoje sem exceção, troque o return por:
        /// return data.Date > DateTime.Today;
        /// </summary>
        public static bool HorarioRespeitaAntecedencia(DateTime data, string horario)
        {
            if (!TimeSpan.TryParse(horario, out var hora))
                return false;

            var dataHoraSlot = data.Date.Add(hora);
            return dataHoraSlot >= DateTime.Now.AddHours(2);
        }

        public List<string> ObterHorariosOcupados(DateTime data, int medicoId)
        {
            var dia = data.Date;

            var jaAgendados = _db.Consultas
                .Where(c => c.MedicoId == medicoId
                         && c.Data == dia
                         && c.StatusValidacao != "Recusada")
                .Select(c => c.Horario)
                .ToList();

            var bloqueadosPorHorario = HorariosPadrao
                .Where(h => !HorarioRespeitaAntecedencia(dia, h))
                .ToList();

            return jaAgendados
                .Union(bloqueadosPorHorario)
                .Distinct()
                .OrderBy(h => h)
                .ToList();
        }

        public List<string> ObterHorariosLivres(DateTime data, int medicoId)
        {
            var ocupados = ObterHorariosOcupados(data, medicoId);
            return HorariosPadrao.Where(h => !ocupados.Contains(h)).ToList();
        }

        public (bool Sucesso, string Mensagem, Consulta? Consulta) Agendar(
            int pacienteId,
            int medicoId,
            DateTime data,
            string horario,
            string procedimento,
            int? salaId = null,
            bool ehRetorno = false,
            int? consultaOrigemId = null,
            string origem = "Recepcao")
        {
            var dia = data.Date;
            var horaLimpa = (horario ?? "").Trim();

            if (string.IsNullOrWhiteSpace(horaLimpa))
                return (false, "Selecione um horário válido.", null);

            if (!HorarioRespeitaAntecedencia(dia, horaLimpa))
                return (false, "Agendamentos exigem antecedência mínima de 2 horas.", null);

            bool conflito = _db.Consultas.Any(c =>
                c.MedicoId == medicoId &&
                c.Data == dia &&
                c.Horario == horaLimpa &&
                c.StatusValidacao != "Recusada");

            if (conflito)
                return (false, "Conflito de horário: o dentista já possui atendimento ou solicitação pendente nesse horário.", null);

            bool solicitadoPorPaciente = origem is "PortalPaciente" or "AssistenteVirtual";
            var statusInicial = solicitadoPorPaciente ? "Pendente" : "Confirmada";

            var consulta = new Consulta
            {
                PacienteId = pacienteId,
                MedicoId = medicoId,
                SalaId = salaId ?? _db.Salas.Select(s => (int?)s.Id).FirstOrDefault(),
                Data = dia,
                Horario = horaLimpa,
                Procedimento = string.IsNullOrWhiteSpace(procedimento) ? "Avaliação Odontológica" : procedimento.Trim(),
                EhRetorno = ehRetorno,
                ConsultaOrigemId = consultaOrigemId,
                OrigemAgendamento = origem,
                StatusValidacao = statusInicial
            };

            _db.Consultas.Add(consulta);
            _db.SaveChanges();

            var msg = solicitadoPorPaciente
                ? "Solicitação enviada! Sua consulta ficará pendente até a validação da Secretaria."
                : "Consulta agendada com sucesso!";

            return (true, msg, consulta);
        }

        public static int CalcularIdade(DateTime dataNascimento)
        {
            var hoje = DateTime.Today;
            int idade = hoje.Year - dataNascimento.Year;
            if (dataNascimento.Date > hoje.AddYears(-idade)) idade--;
            return Math.Max(0, idade);
        }
    }
}