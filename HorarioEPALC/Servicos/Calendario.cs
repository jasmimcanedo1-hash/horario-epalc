namespace HorarioEPALC.Servicos
{
    public static class Calendario
    {
        /// <summary>Segunda-feira da semana a que a data pertence (sem horas).</summary>
        public static DateTime SegundaDe(DateTime data)
        {
            var dia = data.Date;
            int atraso = ((int)dia.DayOfWeek + 6) % 7;
            return dia.AddDays(-atraso);
        }

        /// <summary>Segunda-feira seguinte a hoje (a semana que os professores estão a preparar).</summary>
        public static DateTime ProximaSegunda()
        {
            return SegundaDe(DateTime.Today).AddDays(7);
        }

        public static readonly string[] NomesDias = { "Segunda-feira", "Terça-feira", "Quarta-feira", "Quinta-feira", "Sexta-feira" };
        public static readonly string[] NomesDiasCurtos = { "Seg", "Ter", "Qua", "Qui", "Sex" };
    }
}
