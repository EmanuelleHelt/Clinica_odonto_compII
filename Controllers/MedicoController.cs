using System;
using Microsoft.AspNetCore.Mvc;
using TCC.Models;

namespace TCC.Controllers
{
    public class MedicoController : Controller
    {
        public IActionResult InterfaceMedicoPaciente(int id = 0)
        {
            ViewBag.Paciente = Paciente.GetPaciente();
            ViewBag.Medico = Medico.GetMedico();
            ViewBag.Receituario = TCC.Models.Receituario.GetReceituario();
            ViewBag.Atestado = TCC.Models.Atestado.GetAtestado();
            ViewBag.PedidoExame = PedidodeExame.GetPedidodeExame();
            ViewBag.Cid = Cid.GetCid();

            var consulta = new Consulta();
            consulta.GetConsulta(id);
            ViewBag.Consulta = consulta;

            return View();
        }

        [HttpPost]
        public IActionResult SalvarConsultas()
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
            return RedirectToAction("InterfaceMedico1");
        }

        public IActionResult AdicionarRemedio()
        {
            return View();
        }

        public IActionResult VerReceituario(int id = 0)
        {
            ViewBag.Consultorio = Consultorio.GetConsultorio();

            var receituario = new TCC.Models.Receituario();
            receituario.GetReceituario(id);
            ViewBag.Receituario = receituario;

            return View();
        }

        public IActionResult Receituario()
        {
            ViewBag.Paciente = Paciente.GetPaciente();
            ViewBag.Medicamento = Medicamento.GetMedicamento();
            ViewBag.Medico = Medico.GetMedico();
            ViewBag.Cid = Cid.GetCid();
            ViewBag.Receituario = TCC.Models.Receituario.GetReceituario();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarReceituario()
        {
            var cadastro = new TCC.Models.Receituario
            {
                ID_PACIENTE = ParseInt(Request.Form["id_paciente"]),
                NOME_PACIENTE = Request.Form["nome_paciente"].ToString(),
                NOME_MEDICO = Request.Form["nome_medico"].ToString(),
                NOME_DOSE_MEDICAMENTO = Request.Form["nome_dose_medicamento"].ToString(),
                QUANTIDADE = Request.Form["quantidade"].ToString(),
                TEMPO_MEDICAMENTO = Request.Form["tempo_medicamento"].ToString(),
                CID = Request.Form["cid"].ToString(),
                DATA_CRIACAO_RECEITUARIO = ParseDate(Request.Form["data_criacao_receituario"]),
                CPF_MEDICO = Request.Form["cpf_medico"].ToString(),
                CRM = Request.Form["crm"].ToString(),
                CPF = Request.Form["cpf"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("Receituario");
        }

        [HttpPost]
        public IActionResult SalvarMedicamento()
        {
            var cadastro = new Medicamento
            {
                NOME_DOSE_MEDICAMENTO = Request.Form["nome_dose_medicamento"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("Receituario");
        }

        public IActionResult VerAtestado(int id = 0)
        {
            ViewBag.Consultorio = Consultorio.GetConsultorio();

            var atestado = new TCC.Models.Atestado();
            atestado.GetAtestado(id);
            ViewBag.Atestado = atestado;

            return View();
        }

        public IActionResult Atestado()
        {
            ViewBag.Consulta = Consulta.GetConsulta();
            ViewBag.Paciente = Paciente.GetPaciente();
            ViewBag.Medicamento = Medicamento.GetMedicamento();
            ViewBag.Medico = Medico.GetMedico();
            ViewBag.Receituario = TCC.Models.Receituario.GetReceituario();
            ViewBag.Atestado = TCC.Models.Atestado.GetAtestado();
            ViewBag.PedidoExame = PedidodeExame.GetPedidodeExame();
            ViewBag.Consultorio = Consultorio.GetConsultorio();
            ViewBag.Cid = Cid.GetCid();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarAtestado()
        {
            var cadastro = new TCC.Models.Atestado
            {
                ID_PACIENTE = ParseInt(Request.Form["id_paciente"]),
                NOME_PACIENTE = Request.Form["nome_paciente"].ToString(),
                NOME_MEDICO = Request.Form["nome_medico"].ToString(),
                MOTIVO_ATESTADO = Request.Form["motivo_atestado"].ToString(),
                DIAS_ATESTADO = Request.Form["dias_atestado"].ToString(),
                CID = Request.Form["cid"].ToString(),
                DATA_CRIACAO_ATESTADO = ParseDate(Request.Form["data_criacao_atestado"]),
                CPF_MEDICO = Request.Form["cpf_medico"].ToString(),
                CRM = Request.Form["crm"].ToString(),
                CPF = Request.Form["cpf"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("InterfaceMedicoPaciente");
        }

        public IActionResult VerPedidoExame(int id = 0)
        {
            ViewBag.PedidoExame = PedidodeExame.GetPedidodeExame();
            ViewBag.Consultorio = Consultorio.GetConsultorio();
            return View();
        }

        public IActionResult PedidoExame()
        {
            ViewBag.Consulta = Consulta.GetConsulta();
            ViewBag.Paciente = Paciente.GetPaciente();
            ViewBag.Medicamento = Medicamento.GetMedicamento();
            ViewBag.Medico = Medico.GetMedico();
            ViewBag.Receituario = TCC.Models.Receituario.GetReceituario();
            ViewBag.Atestado = TCC.Models.Atestado.GetAtestado();
            ViewBag.PedidoExame = PedidodeExame.GetPedidodeExame();
            ViewBag.Consultorio = Consultorio.GetConsultorio();
            ViewBag.Cid = Cid.GetCid();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarPedidoExame()
        {
            var cadastro = new PedidodeExame
            {
                ID_PACIENTE = ParseInt(Request.Form["id_paciente"]),
                NOME_PACIENTE = Request.Form["nome_paciente"].ToString(),
                NOME_MEDICO = Request.Form["nome_medico"].ToString(),
                TIPO_EXAME = Request.Form["tipo_exame"].ToString(),
                MOTIVO_SOLICITACAO = Request.Form["motivo_solicitacao"].ToString(),
                LOCALIZACAO_EXAME = Request.Form["localizacao_exame"].ToString(),
                CID = Request.Form["cid"].ToString(),
                DATA_CRIACAO_PEDIDO = ParseDate(Request.Form["data_criacao_pedido"]),
                CPF_MEDICO = Request.Form["cpf_medico"].ToString(),
                CRM = Request.Form["crm"].ToString(),
                CPF = Request.Form["cpf"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("InterfaceMedicoPaciente");
        }

        public IActionResult InterfaceMedico1()
        {
            ViewBag.Consulta = Consulta.GetConsulta();
            return View();
        }

        public IActionResult AlterarPaciente(int id = 0)
        {
            var paciente = new Paciente();
            paciente.GetPaciente(id);
            ViewBag.Paciente = paciente;
            return View();
        }

        [HttpPost]
        public IActionResult AdulterarPaciente()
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
            return RedirectToAction("InterfaceMedico1");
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