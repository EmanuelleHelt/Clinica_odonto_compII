using System;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Mvc;

namespace Clinica_odonto_compII.Controllers
{
    [ApiController]
    [Route("api/agenda")]
    public class AgendaApiController : ControllerBase
    {
        private readonly AgendaService _agenda;
        public AgendaApiController(AgendaService agenda) => _agenda = agenda;

        [HttpGet("horarios")]
        public IActionResult ObterHorarios(DateTime? data, int medicoId)
        {
            if (data == null || medicoId <= 0)
                return Ok(new { ocupados = Array.Empty<string>(), livres = AgendaService.HorariosPadrao });

            var ocupados = _agenda.ObterHorariosOcupados(data.Value, medicoId);
            var livres = _agenda.ObterHorariosLivres(data.Value, medicoId);
            return Ok(new { ocupados, livres });
        }
    }
}