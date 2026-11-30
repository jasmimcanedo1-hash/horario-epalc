
using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    public class Professor
    {
        public int Id { get; set; }

        [Required]
        public string Nome { get; set; } = "";

        public string? Email { get; set; }

        public ICollection<Disciplina> Disciplinas { get; set; }
            = new List<Disciplina>();

        public ICollection<Disponibilidade> Disponibilidades { get; set; }
            = new List<Disponibilidade>();
        
        public ICollection<Aula> Aulas { get; set; }
            = new List<Aula>();
    }

}
