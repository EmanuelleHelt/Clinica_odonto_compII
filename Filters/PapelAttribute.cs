using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinica_odonto_compII.Filters
{
    public class PapelAttribute : ActionFilterAttribute
    {
        private readonly string[] _papeis;
        public PapelAttribute(params string[] papeis) => _papeis = papeis;

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var papel = context.HttpContext.Session.GetString("Papel");
            if (string.IsNullOrEmpty(papel) || !_papeis.Contains(papel))
            {
                context.Result = new RedirectToActionResult("Login", "Login", null);
                return;
            }
            base.OnActionExecuting(context);
        }
    }
}