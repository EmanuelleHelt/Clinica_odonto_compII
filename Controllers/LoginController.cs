using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TCC.Models;

namespace TCC.Controllers
{
    public class LoginController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public IActionResult Login(Usuario login)
        {
            if (!ModelState.IsValid)
            {
                return View(login);
            }

            var achou = ValidarUsuario.ValidarUsuarios(login.EMAIL, login.SENHA, login.TIPO_USUARIO);

            if (achou)
            {
                HttpContext.Session.SetString("UsuarioEmail", login.EMAIL);
                HttpContext.Session.SetInt32("TipoUsuario", login.TIPO_USUARIO);

                return login.TIPO_USUARIO switch
                {
                    1 => Redirect("~/Secretaria/SecretariaRecepcao"),
                    2 => Redirect("~/Medico/InterfaceMedico1"),
                    3 => Redirect("~/Administracao/Administracao"),
                    _ => ErroLogin(login, "Tipo de Usuário inválido!")
                };
            }

            return ErroLogin(login, "Login inválido!");
        }

        private IActionResult ErroLogin(Usuario login, string mensagem)
        {
            ViewBag.Erro = mensagem;
            return View(login);
        }
    }
}