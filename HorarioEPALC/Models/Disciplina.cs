
using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    public class Disciplina
    {
        public int Id { get; set; }

        [Required]
        public string Nome { get; set; } = "";

        public int AulasSemanais { get; set; }

        /// <summary>Professor atribuído. Fica vazio até a direção/gerador escolher um dos professores interessados.</summary>
        public int? ProfessorId { get; set; }

        public Professor? Professor { get; set; }

        /// <summary>Se verdadeiro, as aulas são dadas em blocos de 2 tempos seguidos.</summary>
        public bool EmBlocos { get; set; }

        public int TurmaId { get; set; }

        public Turma? Turma { get; set; }

        public ICollection<Aula> Aulas { get; set; }
            = new List<Aula>();
    }
}
