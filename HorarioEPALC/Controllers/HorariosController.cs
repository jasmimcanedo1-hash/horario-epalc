
using HorarioEPALC.Data;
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

        public IActionResult Ver(int id)
        {
            return View(id);
        }
    }
}
