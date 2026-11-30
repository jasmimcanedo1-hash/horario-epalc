
using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    public class Disciplina
    {
        public int Id { get; set; }

        [Required]
        public string Nome { get; set; } = "";

        public int AulasSemanais { get; set; }

        public int ProfessorId { get; set; }

        public Professor? Professor { get; set; }

        public int TurmaId { get; set; }

        public Turma? Turma { get; set; }

        public ICollection<Aula> Aulas { get; set; }
            = new List<Aula>();
    }
}
