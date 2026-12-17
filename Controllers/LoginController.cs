using System;
using System.Linq;
using Clinica_odonto_compII.Data;
using Clinica_odonto_compII.Models;
using Clinica_odonto_compII.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clinica_odonto_compII.Controllers
{
    public class LoginController : Controller
    {
        private readonly AppDbContext _db;
        public LoginController(AppDbContext db) => _db = db;

        [HttpGet]
        public IActionResult Login()
        {
            ViewBag.Convenios = _db.Convenios.Where(c => c.Ativo).ToList();
            return View();
        }

        [HttpPost]
        public IActionResult Login(string usuario, string senha)
        {
            var loginNorm = (usuario ?? "").Trim().ToLower();
            var user = _db.Usuarios
                .Include(u => u.Medico)
                .Include(u => u.Recepcionista)
                .Include(u => u.Paciente)
                .FirstOrDefault(u =>
                    u.Login.ToLower() == loginNorm ||
                    (u.Email != null && u.Email.ToLower() == loginNorm));

            if (user == null || !SenhaService.Verificar(senha ?? "", user.Senha))
            {
                TempData["Erro"] = "Credenciais inválidas. O sistema não reconhece esse acesso.";
                return RedirectToAction("Login");
            }

            if (!user.Ativo)
            {
                TempData["Erro"] = "Usuário inativo. Contate a Administração.";
                return RedirectToAction("Login");
            }

            if (user.Papel == "paciente" && user.Paciente != null && !user.Paciente.Ativo)
            {
                TempData["Erro"] = "Cadastro de paciente inativo. Procure a recepção.";
                return RedirectToAction("Login");
            }

            SalvarSessao(user);

            return user.Papel switch
            {
                "admin" => RedirectToAction("Index", "Admin"),
                "medico" => RedirectToAction("Index", "Medico"),
                "secretaria" => RedirectToAction("Index", "Secretaria"),
                "paciente" => RedirectToAction("Index", "Paciente"),
                _ => RedirectToAction("Login")
            };
        }

        [HttpPost]
        public IActionResult RegistrarPaciente(
            string nome, string login, string senha, string cpf, string rg,
            string telefone, string? email, DateTime dataNascimento, string sexoBiologico,
            string nacionalidade, int? convenioId)
        {
            var loginNorm = (login ?? "").Trim().ToLower();
            if (_db.Usuarios.Any(u => u.Login == loginNorm))
            {
                TempData["Erro"] = "Esse nome de usuário já existe. Escolha outro.";
                return RedirectToAction("Login");
            }
            if (_db.Pacientes.Any(p => p.Cpf == cpf))
            {
                TempData["Erro"] = "Já existe um paciente cadastrado com este CPF.";
                return RedirectToAction("Login");
            }

            var u = new Usuario { Login = loginNorm, Email = email, Senha = senha, Papel = "paciente", Ativo = true };
            _db.Usuarios.Add(u);
            _db.SaveChanges();

            var p = new Paciente
            {
                UsuarioId = u.Id,
                Nome = nome,
                Cpf = cpf,
                Rg = rg,
                Telefone = telefone,
                Email = email,
                DataNascimento = dataNascimento,
                SexoBiologico = sexoBiologico,
                Idade = AgendaService.CalcularIdade(dataNascimento),
                Nacionalidade = string.IsNullOrWhiteSpace(nacionalidade) ? "Brasileira" : nacionalidade,
                ConvenioId = convenioId,
                StatusAtendimento = "Cadastrado via Portal do Paciente",
                Ativo = true
            };
            _db.Pacientes.Add(p);
            _db.SaveChanges();

            u.Paciente = p;
            SalvarSessao(u);
            TempData["Sucesso"] = $"Bem-vindo(a), {p.Nome}! Sua conta foi criada.";
            return RedirectToAction("Index", "Paciente");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        private void SalvarSessao(Usuario user)
        {
            var nomeExibicao = user.Papel switch
            {
                "medico" => user.Medico?.Nome ?? user.Login,
                "secretaria" => user.Recepcionista?.Nome ?? "Recepção",
                "paciente" => user.Paciente?.Nome ?? user.Login,
                _ => "Administração"
            };

            HttpContext.Session.SetInt32("UsuarioId", user.Id);
            HttpContext.Session.SetString("UsuarioLogin", user.Login);
            HttpContext.Session.SetString("UsuarioNome", nomeExibicao);
            HttpContext.Session.SetString("Papel", user.Papel);

            if (user.Medico != null) HttpContext.Session.SetInt32("MedicoId", user.Medico.Id);
            if (user.Paciente != null) HttpContext.Session.SetInt32("PacienteId", user.Paciente.Id);
        }
    }
}