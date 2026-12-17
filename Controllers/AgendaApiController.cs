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

        public AgendaApiController(AgendaService agenda)
        {
            _agenda = agenda;
        }

        [HttpGet("horarios")]
        public IActionResult Horarios(string data, int medicoId)
        {
            if (!DateTime.TryParse(data, out var dia))
                return BadRequest(new { erro = "Data inválida." });

            var ocupados = _agenda.ObterHorariosOcupados(dia, medicoId);
            var livres = _agenda.ObterHorariosLivres(dia, medicoId);

            return Ok(new { ocupados, livres });
        }
    }
}