using System;
using Microsoft.AspNetCore.Mvc;
using TCC.Models;

namespace TCC.Controllers
{
    public class SecretariaController : Controller
    {
        public IActionResult SecretariaRecepcao()
        {
            ViewBag.Paciente = Paciente.GetPaciente();
            ViewBag.Consulta = Consulta.GetConsulta();
            return View();
        }

        public IActionResult AdicionarConsulta()
        {
            ViewBag.Consulta = Consulta.GetConsulta();
            ViewBag.Medico = Medico.GetMedico();
            ViewBag.Paciente = Paciente.GetPaciente();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarConsulta()
        {
            var cadastro = new Consulta
            {
                ID_CONSULTA = ParseInt(Request.Form["id_consulta"]),
                DATA_CONSULTA = ParseDate(Request.Form["data_consulta"]),
                DESCRICAO = Request.Form["descricao"].ToString(),
                STATUS_CONSULTA = ParseBool(Request.Form["status_consulta"]),
                NOME_PACIENTE = Request.Form["nome_paciente"].ToString(),
                NOME_MEDICO = Request.Form["nome_medico"].ToString(),
                CPF_MEDICO = Request.Form["cpf_medico"].ToString(),
                CRM = Request.Form["crm"].ToString(),
                CPF = Request.Form["cpf"].ToString(),
                ID_PACIENTE = ParseInt(Request.Form["id_paciente"]),
                PRONTUARIO = Request.Form["prontuario"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("SecretariaRecepcao");
        }

        public IActionResult AdicionarPaciente()
        {
            ViewBag.Paciente = Paciente.GetPaciente();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarPaciente()
        {
            var cadastro = new Paciente
            {
                ID_PACIENTE = ParseInt(Request.Form["id_paciente"]),
                NOME_PACIENTE = Request.Form["nome_paciente"].ToString(),
                CPF = Request.Form["cpf"].ToString(),
                RG = Request.Form["rg"].ToString(),
                TELEFONE = Request.Form["telefone"].ToString(),
                EMAIL = Request.Form["email"].ToString(),
                DATA_NASCIMENTO = ParseDate(Request.Form["data_nascimento"]),
                SEXO_BIOLOGICO = Request.Form["sexo_biologico"].ToString(),
                IDADE = ParseInt(Request.Form["idade"]),
                SANGUE = Request.Form["sangue"].ToString(),
                NACIONALIDADE = Request.Form["nacionalidade"].ToString(),
                EDICAO = ParseDate(Request.Form["edicao"]),
                SURGIMENTO = ParseDate(Request.Form["surgimento"]),
                CEP = Request.Form["cep"].ToString(),
                NUMERO = ParseInt(Request.Form["numero"]),
                COMPLEMENTO = Request.Form["complemento"].ToString(),
                PESO = Request.Form["peso"].ToString(),
                ALTURA = Request.Form["altura"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("SecretariaRecepcao");
        }

        [HttpGet]
        public IActionResult ExcluirPacientes(int id)
        {
            var paciente = new Paciente();
            paciente.GetPaciente(id);
            ViewBag.Paciente = paciente;
            return View();
        }

        [HttpPost]
        public IActionResult ExcluirPacientes()
        {
            var cadastro = new Paciente
            {
                ID_PACIENTE = ParseInt(Request.Form["id_paciente"])
            };

            cadastro.Excluir();
            return RedirectToAction("SecretariaRecepcao");
        }

        [HttpGet]
        public IActionResult ExcluirConsultas(int id)
        {
            var consulta = new Consulta();
            consulta.GetConsulta(id);
            ViewBag.Consulta = consulta;
            return View();
        }

        [HttpPost]
        public IActionResult ExcluirConsultas()
        {
            var cadastro = new Consulta
            {
                ID_CONSULTA = ParseInt(Request.Form["id_consulta"])
            };

            cadastro.Excluir();
            return RedirectToAction("SecretariaRecepcao");
        }

        public IActionResult AlterarPacientes(int id)
        {
            var paciente = new Paciente();
            paciente.GetPaciente(id);
            ViewBag.Paciente = paciente;
            return View();
        }

        public IActionResult AlterarConsultas(int id)
        {
            var consulta = new Consulta();
            consulta.GetConsulta(id);
            ViewBag.Consulta = consulta;
            return View();
        }

        private static int ParseInt(string valor) =>
            int.TryParse(valor, out var n) ? n : 0;

        private static DateTime ParseDate(string valor) =>
            DateTime.TryParse(valor, out var dt) ? dt : DateTime.Now;

        private static bool ParseBool(string valor) =>
            valor == "1" || valor?.Equals("on", StringComparison.OrdinalIgnoreCase) == true
            || (bool.TryParse(valor, out var b) && b);
    }
}