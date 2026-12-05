namespace HorarioEPALC.Models
{
    /// <summary>Disciplina (de uma turma) que um professor indicou no formulário que quer lecionar.</summary>
    public class InteresseDisciplina
    {
        public int Id { get; set; }

        public int ProfessorId { get; set; }
        public Professor? Professor { get; set; }

        public int DisciplinaId { get; set; }
        public Disciplina? Disciplina { get; set; }
    }
}
