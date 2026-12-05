
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    public class HorariosController : Controller
    {
        private readonly AppDbContext _context;

        public HorariosController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Turmas(int id)
        {
            var curso = _context.Cursos.Find(id);

            if (curso == null)
            {
                return NotFound();
            }

            ViewBag.NomeCurso = curso.Nome;

            var turmas = _context.Turmas
                .Where(t => t.CursoId == id)
                .ToList();

            return View(turmas);
        }

        /// <summary>Horário de uma turma (público: os alunos não precisam de conta).</summary>
        public IActionResult Ver(int id, DateTime? semana)
        {
            var turma = _context.Turmas.Include(t => t.Curso).FirstOrDefault(t => t.Id == id);
            if (turma == null)
            {
                return NotFound();
            }

            DateTime segunda;
            if (semana.HasValue)
            {
                segunda = Calendario.SegundaDe(semana.Value);
            }
            else
            {
                segunda = Calendario.SegundaDe(DateTime.Today);
                // se não houver horário nesta semana, mostra o mais recente que exista
                if (!_context.Aulas.Any(a => a.TurmaId == id && a.Semana == segunda))
                {
                    var ultima = _context.Aulas.Where(a => a.TurmaId == id).OrderByDescending(a => a.Semana).Select(a => a.Semana).FirstOrDefault();
                    if (ultima != default)
                    {
                        segunda = ultima;
                    }
                }
            }

            var modelo = new HorarioTurmaViewModel
            {
                Turma = turma,
                Semana = segunda,
                Periodos = PeriodoHorario.Todos(),
                Aulas = _context.Aulas
                    .Include(a => a.Disciplina)
                    .Include(a => a.Professor)
                    .Where(a => a.TurmaId == id && a.Semana == segunda)
                    .ToList()
            };

            return View(modelo);
        }
    }
}
