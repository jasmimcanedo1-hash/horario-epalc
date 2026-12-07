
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
                new() { Numero = 1, Inicio = "09:00", Fim = "10:00" },
                new() { Numero = 2, Inicio = "10:15", Fim = "11:15" },
                new() { Numero = 3, Inicio = "11:15", Fim = "12:15" },
                new() { Numero = 4, Inicio = "13:10", Fim = "14:10" },
                new() { Numero = 5, Inicio = "14:10", Fim = "15:10" },
                new() { Numero = 6, Inicio = "15:10", Fim = "16:10" },
                new() { Numero = 7, Inicio = "16:10", Fim = "17:10" }
            };
        }

        /// <summary>Um bloco de 2 tempos pode atravessar o intervalo curto, mas não o almoço nem o fim do dia.</summary>
        public static bool PodeJuntarComSeguinte(int numero)
        {
            return numero >= 1 && numero < 7 && numero != 3;
        }
    }
}