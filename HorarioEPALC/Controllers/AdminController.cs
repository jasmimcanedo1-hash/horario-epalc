
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using HorarioEPALC.Servicos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    [Authorize(Roles = "Direcao")]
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

        /// <summary>Cria as turmas (10.º, 11.º e 12.º) e as disciplinas de cada um dos cursos da escola. Não duplica o que já existe.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CarregarPlanos()
        {
            int turmasNovas = 0, disciplinasNovas = 0, modulosNovos = 0;

            foreach (var plano in PlanosCurriculares.Todos)
            {
                var curso = _context.Cursos.FirstOrDefault(c => c.Nome == plano.Curso);
                if (curso == null)
                {
                    curso = new Curso { Nome = plano.Curso };
                    _context.Cursos.Add(curso);
                    _context.SaveChanges();
                }

                if (PlanosCurriculares.ModulosPorCurso.TryGetValue(plano.Curso, out var modulos) &&
                    !_context.Modulos.Any(m => m.CursoId == curso.Id))
                {
                    foreach (var m in modulos)
                    {
                        _context.Modulos.Add(new Modulo { Codigo = m.Codigo, Nome = m.Nome, Horas = m.Horas, Obrigatorio = m.Obrigatorio, CursoId = curso.Id });
                        modulosNovos++;
                    }

                    _context.SaveChanges();
                }

                foreach (var ano in new[] { 10, 11, 12 })
                {
                    var nomeTurma = plano.Sigla + ano;
                    var turma = _context.Turmas.FirstOrDefault(t => t.CursoId == curso.Id && t.Nome == nomeTurma);
                    if (turma == null)
                    {
                        turma = new Turma { Nome = nomeTurma, CursoId = curso.Id, Ano = ano };
                        _context.Turmas.Add(turma);
                        _context.SaveChanges();
                        turmasNovas++;
                    }

                    var existentes = _context.Disciplinas.Where(d => d.TurmaId == turma.Id).Select(d => d.Nome).ToHashSet();
                    foreach (var (nome, horas) in plano.Disciplinas)
                    {
                        if (existentes.Contains(nome))
                        {
                            continue;
                        }

                        var tempos = PlanosCurriculares.TemposSemanais(horas);
                        _context.Disciplinas.Add(new Disciplina
                        {
                            Nome = nome,
                            TurmaId = turma.Id,
                            AulasSemanais = tempos,
                            EmBlocos = tempos >= 2,
                            ProfessorId = null
                        });
                        disciplinasNovas++;
                    }

                    _context.SaveChanges();
                }
            }

            TempData["Mensagem"] = $"Planos carregados: {turmasNovas} turmas, {disciplinasNovas} disciplinas e {modulosNovos} módulos novos.";
            return RedirectToAction("Turmas");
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
