using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    /// <summary>Gera automaticamente o horário de todas as turmas a partir das respostas dos professores.</summary>
    [Authorize(Roles = "Direcao")]
    public class GeradorController : Controller
    {
        private readonly AppDbContext _context;

        public GeradorController(AppDbContext context)
        {
            _context = context;
        }

        private ProblemaGerador Preparar(DateTime segunda)
        {
            var turmas = _context.Turmas.OrderBy(t => t.Nome).ToList();
            var disciplinas = _context.Disciplinas.OrderBy(d => d.Id).ToList();
            var professores = _context.Professores.OrderBy(p => p.Id).ToList();
            var interesses = _context.Interesses.ToList();
            var disponibilidades = _context.Disponibilidades.Where(d => d.Semana == segunda).ToList();
            return GeradorHorarios.Construir(turmas, disciplinas, professores, interesses, disponibilidades);
        }

        public IActionResult Index(DateTime? semana)
        {
            var segunda = Calendario.SegundaDe(semana ?? Calendario.ProximaSegunda());
            var problema = Preparar(segunda);

            var modelo = new GeradorViewModel
            {
                Semana = segunda,
                Turmas = _context.Turmas.Count(),
                Disciplinas = _context.Disciplinas.Count(),
                ProfessoresComResposta = _context.Disponibilidades.Where(d => d.Semana == segunda).Select(d => d.ProfessorId).Distinct().Count(),
                AulasExistentes = _context.Aulas.Count(a => a.Semana == segunda),
                Erros = problema.Erros.ToList(),
                Avisos = problema.Avisos.ToList()
            };

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Gerar(DateTime semana, bool substituir)
        {
            var segunda = Calendario.SegundaDe(semana);

            if (!substituir && _context.Aulas.Any(a => a.Semana == segunda))
            {
                TempData["Erro"] = "Já existe horário para esta semana. Marca \"substituir\" para gerar de novo.";
                return RedirectToAction("Index", new { semana = segunda });
            }

            var problema = Preparar(segunda);
            if (problema.Erros.Count > 0)
            {
                TempData["Erro"] = string.Join("\n", problema.Erros);
                return RedirectToAction("Index", new { semana = segunda });
            }

            var resultado = GeradorHorarios.Resolver(problema);
            if (!resultado.Sucesso)
            {
                TempData["Erro"] = "Não foi possível criar um horário sem conflitos. Disciplinas mais difíceis: " +
                                   string.Join(", ", resultado.Dificeis) +
                                   ". Peça aos professores para darem mais disponibilidade e tente de novo.";
                return RedirectToAction("Index", new { semana = segunda });
            }

            var falhas = GeradorHorarios.Validar(problema, resultado.Aulas);
            if (falhas.Count > 0)
            {
                TempData["Erro"] = "A verificação final encontrou problemas:\n" + string.Join("\n", falhas.Take(10));
                return RedirectToAction("Index", new { semana = segunda });
            }

            var disciplinas = _context.Disciplinas.ToDictionary(d => d.Id);
            var antigas = _context.Aulas.Where(a => a.Semana == segunda).ToList();
            _context.Aulas.RemoveRange(antigas);

            int P = problema.Periodos;
            int total = 0;

            foreach (var aula in resultado.Aulas)
            {
                var atribuicao = problema.Atribuicoes[aula.Atribuicao];
                var professorId = problema.ProfessorIds[atribuicao.Prof];
                var turmaId = problema.TurmaIds[atribuicao.Turma];
                var disciplina = disciplinas[atribuicao.DisciplinaId];

                if (disciplina.ProfessorId == null)
                {
                    disciplina.ProfessorId = professorId;
                }

                int dia = aula.Slot / P;
                int periodoInicial = aula.Slot % P;

                for (int k = 0; k < aula.Tamanho; k++)
                {
                    _context.Aulas.Add(new Aula
                    {
                        TurmaId = turmaId,
                        DisciplinaId = disciplina.Id,
                        ProfessorId = professorId,
                        Dia = (DayOfWeek)(dia + 1),
                        Periodo = periodoInicial + k + 1,
                        Semana = segunda
                    });
                    total++;
                }
            }

            _context.SaveChanges();

            TempData["Mensagem"] = $"Horário gerado: {total} tempos de aula, sem conflitos ({resultado.Milissegundos} ms).";
            return RedirectToAction("Index", new { semana = segunda });
        }
    }
}
