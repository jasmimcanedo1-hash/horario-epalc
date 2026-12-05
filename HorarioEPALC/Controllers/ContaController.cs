using System.Collections.Concurrent;
using System.Security.Claims;
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    public class ContaController : Controller
    {
        private const int MaximoFalhas = 5;
        private static readonly TimeSpan Bloqueio = TimeSpan.FromMinutes(10);

        // Limita tentativas de login falhadas por email (em memória, reinicia com a aplicação).
        private static readonly ConcurrentDictionary<string, (int Falhas, DateTime Desde)> Falhas = new();

        private readonly AppDbContext _context;

        public ContaController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Entrar(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Entrar(string email, string password, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            var chave = (email ?? "").Trim().ToLowerInvariant();

            if (Falhas.TryGetValue(chave, out var estado) &&
                estado.Falhas >= MaximoFalhas &&
                DateTime.UtcNow - estado.Desde < Bloqueio)
            {
                ViewBag.Erro = "Demasiadas tentativas falhadas. Aguarde 10 minutos e tente de novo.";
                return View();
            }

            var utilizador = string.IsNullOrEmpty(chave)
                ? null
                : _context.Utilizadores.FirstOrDefault(u => u.Email.ToLower() == chave);

            if (utilizador == null || !Seguranca.Verificar(utilizador, password ?? ""))
            {
                Falhas.AddOrUpdate(
                    chave,
                    _ => (1, DateTime.UtcNow),
                    (_, antigo) => (antigo.Falhas + 1, antigo.Falhas == 0 ? DateTime.UtcNow : antigo.Desde));

                ViewBag.Erro = "Email ou palavra-passe incorretos.";
                return View();
            }

            Falhas.TryRemove(chave, out _);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, utilizador.Id.ToString()),
                new Claim(ClaimTypes.Name, utilizador.Email),
                new Claim(ClaimTypes.Role, utilizador.Perfil)
            };

            if (utilizador.ProfessorId.HasValue)
            {
                claims.Add(new Claim("ProfessorId", utilizador.ProfessorId.Value.ToString()));
            }

            var identidade = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identidade));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return utilizador.Perfil == Utilizador.PerfilDirecao
                ? RedirectToAction("Index", "Gerador")
                : RedirectToAction("Index", "Formulario");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sair()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        public IActionResult SemPermissao()
        {
            return View();
        }

        [Authorize]
        [HttpGet]
        public IActionResult AlterarPassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AlterarPassword(string atual, string nova, string confirmar)
        {
            var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var utilizador = int.TryParse(id, out var numero) ? _context.Utilizadores.Find(numero) : null;

            if (utilizador == null || !Seguranca.Verificar(utilizador, atual ?? ""))
            {
                ViewBag.Erro = "A palavra-passe atual está incorreta.";
                return View();
            }

            if (string.IsNullOrEmpty(nova) || nova.Length < 8)
            {
                ViewBag.Erro = "A nova palavra-passe deve ter pelo menos 8 caracteres.";
                return View();
            }

            if (nova != confirmar)
            {
                ViewBag.Erro = "A confirmação não coincide com a nova palavra-passe.";
                return View();
            }

            utilizador.PasswordHash = Seguranca.CriarHash(utilizador, nova);
            _context.SaveChanges();

            ViewBag.Sucesso = "Palavra-passe alterada.";
            return View();
        }
    }
}
