using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    /// <summary>Formulário em que cada professor indica as disciplinas que quer dar e os tempos em que está disponível.</summary>
    [Authorize(Roles = "Professor,Direcao")]
    public class FormularioController : Controller
    {
        private readonly AppDbContext _context;

        public FormularioController(AppDbContext context)
        {
            _context = context;
        }

        private int? ProfessorAtual()
        {
            var valor = User.FindFirst("ProfessorId")?.Value;
            if (int.TryParse(valor, out var id))
            {
                return id;
            }

            return null;
        }

        public IActionResult Index(DateTime? semana)
        {
            var professorId = ProfessorAtual();
            if (professorId == null)
            {
                return View("SemFicha");
            }

            var professor = _context.Professores.Find(professorId.Value);
            if (professor == null)
            {
                return View("SemFicha");
            }

            var segunda = Calendario.SegundaDe(semana ?? Calendario.ProximaSegunda());

            var interesses = _context.Interesses
                .Where(i => i.ProfessorId == professor.Id)
                .Select(i => i.DisciplinaId)
                .ToList();

            var disciplinas = _context.Disciplinas
                .Include(d => d.Turma)
                .ThenInclude(t => t!.Curso)
                .Where(d => d.ProfessorId == null || d.ProfessorId == professor.Id)
                .OrderBy(d => d.Turma!.Curso!.Nome)
                .ThenBy(d => d.Turma!.Nome)
                .ThenBy(d => d.Nome)
                .ToList();

            var registos = _context.Disponibilidades
                .Where(d => d.ProfessorId == professor.Id && d.Semana == segunda)
                .ToList();

            var modelo = new FormularioViewModel
            {
                NomeProfessor = professor.Nome,
                Semana = segunda,
                Periodos = PeriodoHorario.Todos(),
                JaRespondeu = registos.Count > 0
            };

            foreach (var r in registos.Where(r => !r.Disponivel))
            {
                int dia = ((int)r.Dia + 6) % 7;
                modelo.Indisponiveis.Add(dia + "-" + r.Periodo);
            }

            foreach (var d in disciplinas)
            {
                modelo.Disciplinas.Add(new DisciplinaFormulario
                {
                    Id = d.Id,
                    Curso = d.Turma?.Curso?.Nome ?? "",
                    Turma = d.Turma?.Nome ?? "",
                    Nome = d.Nome,
                    Aulas = d.AulasSemanais,
                    EmBlocos = d.EmBlocos,
                    JaMinha = d.ProfessorId == professor.Id,
                    Escolhida = interesses.Contains(d.Id)
                });
            }

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Guardar(DateTime semana, int[]? disciplinas, string[]? disponivel)
        {
            var professorId = ProfessorAtual();
            if (professorId == null || _context.Professores.Find(professorId.Value) == null)
            {
                return RedirectToAction("Index");
            }

            var segunda = Calendario.SegundaDe(semana);
            var marcadas = new HashSet<string>(disponivel ?? Array.Empty<string>());

            // Disponibilidade da semana: substitui o que já existia
            var antigas = _context.Disponibilidades
                .Where(d => d.ProfessorId == professorId.Value && d.Semana == segunda)
                .ToList();
            _context.Disponibilidades.RemoveRange(antigas);

            int periodos = PeriodoHorario.Todos().Count;
            for (int dia = 0; dia < 5; dia++)
            {
                for (int periodo = 1; periodo <= periodos; periodo++)
                {
                    _context.Disponibilidades.Add(new Disponibilidade
                    {
                        ProfessorId = professorId.Value,
                        Dia = (DayOfWeek)(dia + 1),
                        Periodo = periodo,
                        Semana = segunda,
                        Disponivel = marcadas.Contains(dia + "-" + periodo)
                    });
                }
            }

            // Disciplinas pretendidas: só as que ainda não têm professor
            var livres = _context.Disciplinas
                .Where(d => d.ProfessorId == null)
                .Select(d => d.Id)
                .ToList();

            var escolhidas = new HashSet<int>((disciplinas ?? Array.Empty<int>()).Where(id => livres.Contains(id)));

            var interessesAntigos = _context.Interesses
                .Where(i => i.ProfessorId == professorId.Value)
                .ToList();
            _context.Interesses.RemoveRange(interessesAntigos);

            foreach (var id in escolhidas)
            {
                _context.Interesses.Add(new InteresseDisciplina
                {
                    ProfessorId = professorId.Value,
                    DisciplinaId = id
                });
            }

            _context.SaveChanges();

            TempData["Mensagem"] = "Obrigado! A sua disponibilidade e as disciplinas escolhidas foram guardadas.";
            return RedirectToAction("Index", new { semana = segunda.ToString("yyyy-MM-dd") });
        }
    }
}
