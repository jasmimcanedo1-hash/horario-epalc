namespace HorarioEPALC.Servicos
{
    /// <summary>
    /// Disciplinas de cada curso com as horas totais dos 3 anos (planos de escolas profissionais portuguesas).
    /// Tempos semanais = horas / 105 (tempos de 60 min, cerca de 35 semanas por ano), no mínimo 1.
    /// As disciplinas marcadas "(est.)" são estimativas e devem ser confirmadas com o plano da escola.
    /// </summary>
    public static class PlanosCurriculares
    {
        public record Plano(string Curso, string Sigla, (string Nome, int Horas)[] Disciplinas);

        private static readonly (string, int)[] Comuns =
        {
            ("Português", 320), ("Inglês", 220), ("Área de Integração", 220), ("TIC", 100), ("Educação Física", 140)
        };

        private static (string Nome, int Horas)[] Juntar(params (string, int)[][] partes)
        {
            return partes.SelectMany(x => x).Select(x => (x.Item1, x.Item2)).ToArray();
        }

        public static readonly Plano[] Todos =
        {
            new("Programador/a de Informática", "PI", Juntar(Comuns, new (string, int)[]
            {
                ("Matemática", 300), ("Física e Química", 200), ("Arquitetura de Computadores", 75), ("Sistemas Operativos", 225),
                ("Bases de Dados", 150), ("Introdução à Programação", 375), ("Programação Avançada", 275)
            })),
            new("Técnico/a de Informática de Gestão", "TIG", Juntar(Comuns, new (string, int)[]
            {
                ("Matemática", 300), ("Economia", 200), ("Sistemas de Informação", 240), ("Linguagens de Programação", 390),
                ("Organização de Empresas e Aplicações de Gestão", 195), ("Aplicações Informáticas e Sistemas de Exploração", 175)
            })),
            new("Técnico de Sistemas Eólicos e Fotovoltaicos", "TSEF", Juntar(Comuns, new (string, int)[]
            {
                ("Matemática", 300), ("Física e Química", 200), ("Eletricidade e Eletrónica (est.)", 330), ("Instalações Elétricas (est.)", 330),
                ("Energias Eólica e Fotovoltaica (est.)", 330), ("Desenho Técnico CAD (est.)", 105), ("Segurança e Saúde no Trabalho (est.)", 105)
            })),
            new("Técnico/a de Termalismo", "TT", Juntar(Comuns, new (string, int)[]
            {
                ("Cidadania e Desenvolvimento", 80), ("Matemática", 200), ("Física e Química", 200), ("Biologia", 100),
                ("Técnicas Termais 1 (est.)", 420), ("Técnicas Termais 2 (est.)", 340), ("Técnicas Termais 3 (est.)", 340)
            })),
            new("Cabeleireiro/a", "CAB", Juntar(Comuns, new (string, int)[]
            {
                ("Matemática", 200), ("Biologia", 150), ("Física e Química", 150), ("Atendimento e Comunicação", 225),
                ("Cuidados e Estética do Cabelo", 200), ("Técnicas Específicas", 600), ("Penteados", 250)
            }))
        };

        public static int TemposSemanais(int horas)
        {
            return Math.Max(1, (int)Math.Round(horas / 105.0, MidpointRounding.AwayFromZero));
        }
    }
}
