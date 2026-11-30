
namespace HorarioEPALC.Models
{
    public class Aula
    {
        public int Id { get; set; }

        public int TurmaId { get; set; }
        public Turma? Turma { get; set; }

        public int DisciplinaId { get; set; }
        public Disciplina? Disciplina { get; set; }

        public int ProfessorId { get; set; }
        public Professor? Professor { get; set; }

        public DayOfWeek Dia { get; set; }

        public int Periodo { get; set; }

        public DateTime Semana { get; set; }
    }
}
