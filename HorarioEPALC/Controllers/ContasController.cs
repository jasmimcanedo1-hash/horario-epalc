using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    /// <summary>A direção cria e gere as contas dos professores e da direção.</summary>
    [Authorize(Roles = "Direcao")]
    public class ContasController : Controller
    {
        private readonly AppDbContext _context;

        public ContasController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var modelo = new ContasViewModel
            {
                Utilizadores = _context.Utilizadores.Include(u => u.Professor).OrderBy(u => u.Perfil).ThenBy(u => u.Email).ToList(),
                ProfessoresSemConta = _context.Professores
                    .Where(p => !_context.Utilizadores.Any(u => u.ProfessorId == p.Id))
                    .OrderBy(p => p.Nome).ToList()
            };
            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Criar(string email, string perfil, int? professorId)
        {
            email = (email ?? "").Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                TempData["Erro"] = "Indica um email válido.";
                return RedirectToAction("Index");
            }

            if (_context.Utilizadores.Any(u => u.Email == email))
            {
                TempData["Erro"] = "Já existe uma conta com esse email.";
                return RedirectToAction("Index");
            }

            if (perfil != Utilizador.PerfilDirecao && perfil != Utilizador.PerfilProfessor)
            {
                TempData["Erro"] = "Perfil inválido.";
                return RedirectToAction("Index");
            }

            if (perfil == Utilizador.PerfilProfessor && (professorId == null || !_context.Professores.Any(p => p.Id == professorId)))
            {
                TempData["Erro"] = "Escolhe o professor a que a conta pertence.";
                return RedirectToAction("Index");
            }

            var utilizador = new Utilizador
            {
                Email = email,
                Perfil = perfil,
                ProfessorId = perfil == Utilizador.PerfilProfessor ? professorId : null
            };

            var password = Seguranca.GerarPassword();
            utilizador.PasswordHash = Seguranca.CriarHash(utilizador, password);

            _context.Utilizadores.Add(utilizador);
            _context.SaveChanges();

            TempData["Mensagem"] = $"Conta criada para {email}. Palavra-passe (só aparece agora): {password}";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Repor(int id)
        {
            var utilizador = _context.Utilizadores.Find(id);
            if (utilizador == null)
            {
                return RedirectToAction("Index");
            }

            var password = Seguranca.GerarPassword();
            utilizador.PasswordHash = Seguranca.CriarHash(utilizador, password);
            _context.SaveChanges();

            TempData["Mensagem"] = $"Nova palavra-passe de {utilizador.Email} (só aparece agora): {password}";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            var utilizador = _context.Utilizadores.Find(id);
            if (utilizador == null)
            {
                return RedirectToAction("Index");
            }

            var meuId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (meuId == utilizador.Id.ToString())
            {
                TempData["Erro"] = "Não podes eliminar a tua própria conta.";
                return RedirectToAction("Index");
            }

            if (utilizador.Perfil == Utilizador.PerfilDirecao &&
                _context.Utilizadores.Count(u => u.Perfil == Utilizador.PerfilDirecao) <= 1)
            {
                TempData["Erro"] = "Tem de existir pelo menos uma conta da direção.";
                return RedirectToAction("Index");
            }

            _context.Utilizadores.Remove(utilizador);
            _context.SaveChanges();
            TempData["Mensagem"] = "Conta eliminada.";
            return RedirectToAction("Index");
        }
    }
}
