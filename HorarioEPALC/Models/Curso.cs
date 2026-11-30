
using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    public class Curso
    {
        public int Id { get; set; }

        [Required]
        public string Nome { get; set; } = "";

        public string? Descricao { get; set; }

        public ICollection<Turma> Turmas { get; set; }
            = new List<Turma>();
    }
}
