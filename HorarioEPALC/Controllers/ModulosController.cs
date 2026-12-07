using HorarioEPALC.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HorarioEPALC.Controllers
{
    [Authorize(Roles = "Direcao")]
    public class ModulosController : Controller
    {
        private readonly AppDbContext _context;

        public ModulosController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var modulos = _context.Modulos
                .Include(m => m.Curso)
                .OrderBy(m => m.Curso!.Nome)
                .ThenByDescending(m => m.Obrigatorio)
                .ThenBy(m => m.Id)
                .ToList();

            return View(modulos);
        }
    }
}
