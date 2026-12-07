namespace HorarioEPALC.Models
{
    public class HorarioTurmaViewModel
    {
        public Turma Turma { get; set; } = new Turma();
        public DateTime Semana { get; set; }
        public List<Aula> Aulas { get; set; } = new();
        public List<PeriodoHorario> Periodos { get; set; } = new();
    }

    public class DisciplinaFormulario
    {
        public int Id { get; set; }
        public string Curso { get; set; } = "";
        public string Turma { get; set; } = "";
        public string Nome { get; set; } = "";
        public int Aulas { get; set; }
        public bool EmBlocos { get; set; }
        public bool Escolhida { get; set; }
        public bool JaMinha { get; set; }
    }

    public class FormularioViewModel
    {
        public string NomeProfessor { get; set; } = "";
        public DateTime Semana { get; set; }
        public List<PeriodoHorario> Periodos { get; set; } = new();
        public List<DisciplinaFormulario> Disciplinas { get; set; } = new();

        /// <summary>Chaves "dia-período" (dia 0 = segunda, período 1..7) em que o professor está INdisponível.</summary>
        public HashSet<string> Indisponiveis { get; set; } = new();

        public bool JaRespondeu { get; set; }
    }

    public class GeradorViewModel
    {
        public DateTime Semana { get; set; }
        public int Turmas { get; set; }
        public int Disciplinas { get; set; }
        public int ProfessoresComResposta { get; set; }
        public int AulasExistentes { get; set; }
        public List<string> Erros { get; set; } = new();
        public List<string> Avisos { get; set; } = new();
    }

    public class ContasViewModel
    {
        public List<Utilizador> Utilizadores { get; set; } = new();
        public List<Professor> ProfessoresSemConta { get; set; } = new();
    }
}
