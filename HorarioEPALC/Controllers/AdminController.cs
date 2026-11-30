
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Turmas()
        {
            ViewBag.Cursos = _context.Cursos.ToList();

            var turmas = _context.Turmas
                .Include(t => t.Curso)
                .ToList();

            return View(turmas);
        }

        [HttpPost]
        public IActionResult CriarTurma(string nome, int cursoId, int ano)
        {
            if (string.IsNullOrWhiteSpace(nome) ||
                !_context.Cursos.Any(c => c.Id == cursoId) ||
                ano < 10 || ano > 12)
            {
                return RedirectToAction("Turmas");
            }

            var turma = new Turma
            {
                Nome = nome,
                CursoId = cursoId,
                Ano = ano
            };

            _context.Turmas.Add(turma);
            _context.SaveChanges();

            return RedirectToAction("Turmas");
        }

        [HttpPost]
        public IActionResult EliminarTurma(int id)
        {
            var turma = _context.Turmas.Find(id);

            if (turma != null)
            {
                _context.Turmas.Remove(turma);
                _context.SaveChanges();
            }

            return RedirectToAction("Turmas");
        }
    }
}
