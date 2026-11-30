
namespace HorarioEPALC.Models
{
    public class PeriodoHorario
    {
        public int Numero { get; set; }
        public string Inicio { get; set; } = "";
        public string Fim { get; set; } = "";

        public static List<PeriodoHorario> Todos()
        {
            return new List<PeriodoHorario>
            {
                new() { Numero = 1, Inicio = "09:00", Fim = "10:15" },
                new() { Numero = 2, Inicio = "10:15", Fim = "11:15" },
                new() { Numero = 3, Inicio = "11:15", Fim = "12:30" },
                new() { Numero = 4, Inicio = "13:00", Fim = "13:10" },
                new() { Numero = 5, Inicio = "13:10", Fim = "14:10" },
                new() { Numero = 6, Inicio = "14:10", Fim = "15:10" },
                new() { Numero = 7, Inicio = "15:10", Fim = "16:10" }
            };
        }
    }
}
