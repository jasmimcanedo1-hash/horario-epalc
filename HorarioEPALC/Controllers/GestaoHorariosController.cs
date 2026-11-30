
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    public class GestaoHorariosController : Controller
    {
        private readonly AppDbContext _context;

        public GestaoHorariosController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewBag.Aulas = _context.Aulas
    .Include(a => a.Turma)
    .Include(a => a.Disciplina)
    .Include(a => a.Professor)
    .OrderBy(a => a.Dia)
    .ThenBy(a => a.Periodo)
    .ToList();
    
            ViewBag.Turmas = _context.Turmas
                .OrderBy(t => t.Nome).ToList();

            ViewBag.Disciplinas = _context.Disciplinas
                .OrderBy(d => d.Nome).ToList();

            ViewBag.Professores = _context.Professores
                .OrderBy(p => p.Nome).ToList();

            ViewBag.Periodos = PeriodoHorario.Todos();

            return View("~/Views/GestaoHorarios/Index.cshtml");
        }

        [HttpPost]
        public IActionResult Criar(
            int turmaId,
            DateTime semana,
            DayOfWeek dia,
            int periodo,
            int disciplinaId,
            int professorId)
        {
            var disciplina = _context.Disciplinas
                .FirstOrDefault(d => d.Id == disciplinaId);

            if (disciplina == null ||
                disciplina.TurmaId != turmaId ||
                disciplina.ProfessorId != professorId ||
                !_context.Turmas.Any(t => t.Id == turmaId))
            {
                return RedirectToAction("Index");
            }

            var aula = new Aula
            {
                TurmaId = turmaId,
                DisciplinaId = disciplinaId,
                ProfessorId = professorId,
                Dia = dia,
                Periodo = periodo,
                Semana = semana.Date
            };

            _context.Aulas.Add(aula);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }
    }
}
