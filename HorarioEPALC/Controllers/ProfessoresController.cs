
using HorarioEPALC.Data;
using HorarioEPALC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HorarioEPALC.Controllers
{
    [Authorize(Roles = "Direcao")]
    public class ProfessoresController : Controller
    {
        private readonly AppDbContext _context;

        public ProfessoresController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var professores = _context.Professores.ToList();
            return View(professores);
        }

        [HttpPost]
        public IActionResult Criar(string nome, string email)
        {
            if (!string.IsNullOrWhiteSpace(nome))
            {
                _context.Professores.Add(new Professor
                {
                    Nome = nome,
                    Email = email
                });

                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }
    }
}
