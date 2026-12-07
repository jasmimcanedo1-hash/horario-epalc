
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    [Authorize(Roles = "Direcao")]
    public class DisciplinasController : Controller
    {
        private readonly AppDbContext _context;

        public DisciplinasController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewBag.Professores = _context.Professores.ToList();
            ViewBag.Turmas = _context.Turmas.ToList();

            var disciplinas = _context.Disciplinas
                .Include(d => d.Professor)
                .Include(d => d.Turma)
                .ToList();

            return View(disciplinas);
        }

        [HttpPost]
        public IActionResult Criar(
            string nome,
            int aulasSemanais,
            int professorId,
            int turmaId)
        {
            bool professorExiste = _context.Professores
                .Any(p => p.Id == professorId);

            bool turmaExiste = _context.Turmas
                .Any(t => t.Id == turmaId);

            if (string.IsNullOrWhiteSpace(nome) ||
                aulasSemanais < 1 ||
                !professorExiste ||
                !turmaExiste)
            {
                return RedirectToAction("Index");
            }

            var disciplina = new Disciplina
            {
                Nome = nome,
                AulasSemanais = aulasSemanais,
                ProfessorId = professorId,
                TurmaId = turmaId
            };

            _context.Disciplinas.Add(disciplina);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}
