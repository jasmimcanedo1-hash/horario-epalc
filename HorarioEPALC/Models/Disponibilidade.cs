
namespace HorarioEPALC.Models
{
    public class Disponibilidade
    {
        public int Id { get; set; }

        public int ProfessorId { get; set; }

        public Professor? Professor { get; set; }

        public DayOfWeek Dia { get; set; }

        public int Periodo { get; set; }

        public DateTime Semana { get; set; }

        public bool Disponivel { get; set; }
    }
}
