
using System.ComponentModel.DataAnnotations;

namespace HorarioEPALC.Models
{
    public class Turma
    {
        public int Id { get; set; }

        [Required]
        public string Nome { get; set; } = "";

        public int CursoId { get; set; }

        public Curso? Curso { get; set; }

        public int Ano { get; set; }

        public ICollection<Aula> Aulas { get; set; }
            = new List<Aula>();
    }
}
