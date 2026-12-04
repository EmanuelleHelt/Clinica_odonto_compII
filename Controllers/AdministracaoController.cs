using System;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TCC.Models;

namespace TCC.Controllers
{
    public class AdministracaoController : Controller
    {
        public IActionResult Administracao()
        {
            ViewBag.Consulta = Consulta.GetConsulta();
            ViewBag.Usuario = Usuario.GetUsuario();
            ViewBag.Convenio = Convenio.GetConvenio();
            ViewBag.Consultorio = Consultorio.GetConsultorio();

            var consultaContagem = ConsultaContagem.GetConsultaContagem();
            ViewBag.ConsultaContagem = consultaContagem;
            ViewBag.Cid = Cid.GetCid();

            foreach (var item in consultaContagem)
            {
                Debug.WriteLine(item.DATA_CONSULTA);
            }

            return View();
        }

        public IActionResult AdicionarCid()
        {
            ViewBag.Consultorio = Consultorio.GetConsultorio();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarCid()
        {
            var cadastro = new Cid
            {
                CID = Request.Form["cid"].ToString(),
                GRUPO = Request.Form["grupo"].ToString(),
                SUBGRUPO = Request.Form["subgrupo"].ToString(),
                CLASSIFICACAO = Request.Form["classificacao"].ToString(),
                DESCRICAO = Request.Form["descricao"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("Administracao");
        }

        public IActionResult AdicionarUsuario()
        {
            ViewBag.Usuario = Usuario.GetUsuario();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarUsuario()
        {
            var cadastro = new Usuario
            {
                EMAIL = Request.Form["email"].ToString(),
                SENHA = Request.Form["senha"].ToString(),
                TIPO_USUARIO = int.TryParse(Request.Form["tipo_usuario"], out var tipo) ? tipo : 1
            };

            cadastro.Salvar();
            return RedirectToAction("Administracao");
        }

        public IActionResult AdicionarConvenio()
        {
            ViewBag.Convenio = Convenio.GetConvenio();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarConvenio()
        {
            var cadastro = new Convenio
            {
                NOME_CONVENIO = Request.Form["nome_convenio"].ToString(),
                NOME_FANTASIA = Request.Form["nome_fantasia"].ToString(),
                REGISTRO_ANS = Request.Form["registro_ans"].ToString(),
                STATUS = Request.Form["status"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("Administracao");
        }

        public IActionResult AdicionarConsultorio()
        {
            ViewBag.Consultorio = Consultorio.GetConsultorio();
            return View();
        }

        [HttpPost]
        public IActionResult SalvarConsultorio()
        {
            var cadastro = new Consultorio
            {
                NOME_CONSULTORIO = Request.Form["nome_consultorio"].ToString(),
                CEP = Request.Form["cep"].ToString(),
                TELEFONE = Request.Form["telefone"].ToString(),
                EMAIL = Request.Form["email"].ToString(),
                CPF_CNPJ = Request.Form["cpf_cnpj"].ToString()
            };

            cadastro.Salvar();
            return RedirectToAction("Administracao");
        }
    }
}