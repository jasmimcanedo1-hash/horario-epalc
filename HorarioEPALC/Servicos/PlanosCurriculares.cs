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
                ("Matemática", 200), ("Física e Química", 200), ("Biologia", 100),
                ("Técnicas de Hidroterapia", 560), ("Técnicas e Terapias de Apoio à Atividade Termal", 240), ("Saúde e Termalismo", 380)
            })),
            new("Cabeleireiro/a", "CAB", Juntar(Comuns, new (string, int)[]
            {
                ("Matemática", 200), ("Biologia", 150), ("Física e Química", 150), ("Atendimento e Comunicação", 225),
                ("Cuidados e Estética do Cabelo", 200), ("Técnicas Específicas", 600), ("Penteados", 250)
            }))
        };


        public record ModuloPlano(string Codigo, string Nome, int Horas, bool Obrigatorio);

        /// <summary>
        /// Módulos (UFCD) com número oficial e horas, do referencial de formação do curso (ANQEP, dupla certificação).
        /// Só existem para os cursos em que o referencial foi encontrado; nos outros a escola importa os seus.
        /// </summary>
        public static readonly Dictionary<string, ModuloPlano[]> ModulosPorCurso = new()
        {
            ["Programador/a de Informática"] = new ModuloPlano[]
            {
            new ModuloPlano("0769", "Arquitetura interna do computador", 25, true),
            new ModuloPlano("0770", "Dispositivos e periféricos", 25, true),
            new ModuloPlano("0771", "Conexões de rede", 25, true),
            new ModuloPlano("0797", "Sistemas operativos – tipologias", 25, true),
            new ModuloPlano("0798", "Utilitários", 25, true),
            new ModuloPlano("0799", "Sistemas de rede local", 50, true),
            new ModuloPlano("0800", "Serviços adicionais de rede", 50, true),
            new ModuloPlano("0801", "Administração de redes locais", 50, true),
            new ModuloPlano("0802", "Processamento computacional", 25, true),
            new ModuloPlano("7846", "Informática – noções básicas", 50, true),
            new ModuloPlano("0804", "Algoritmos", 25, true),
            new ModuloPlano("0805", "Estruturas de dados", 25, true),
            new ModuloPlano("0806", "Princípios metodológicos de programação", 25, true),
            new ModuloPlano("0809", "Programação em C/C++ – fundamentos", 50, true),
            new ModuloPlano("0810", "Programação em C/C++ – avançada", 50, true),
            new ModuloPlano("0811", "Análise de sistemas", 50, true),
            new ModuloPlano("10788", "Fundamentos da linguagem SQL", 25, true),
            new ModuloPlano("3933", "Administração de bases de dados para programadores", 50, true),
            new ModuloPlano("0816", "Programação de sistemas distribuídos – JAVA", 50, true),
            new ModuloPlano("10791", "Desenvolvimento de aplicações web em JAVA", 50, true),
            new ModuloPlano("3935", "Programação em C#", 50, true),
            new ModuloPlano("10792", "Programação ASP.Net Core MVC", 50, true),
            new ModuloPlano("10793", "Fundamentos de Python", 50, true),
            new ModuloPlano("10794", "Programação avançada com Python", 50, true),
            new ModuloPlano("10795", "Segurança no desenvolvimento de software", 25, true),
            new ModuloPlano("10790", "Projeto de programação", 25, true),
            new ModuloPlano("0807", "Programação COBOL – fundamentos", 50, false),
            new ModuloPlano("0808", "Programação COBOL – ficheiros e interatividade", 50, false),
            new ModuloPlano("0814", "Programação em linguagem SQL avançada", 50, false),
            new ModuloPlano("0815", "Metodologias de programação em sistemas distribuídos", 50, false),
            new ModuloPlano("3934", "Programação em Visual Basic NET", 50, false),
            new ModuloPlano("5425", "Projeto de tecnologias e programação de sistemas de informação", 50, false),
            new ModuloPlano("7852", "Perfil e potencial do empreendedor – diagnóstico/desenvolvimento", 25, false),
            new ModuloPlano("7853", "Ideias e oportunidades de negócio", 50, false),
            new ModuloPlano("7854", "Plano de negócio – criação de micronegócios", 25, false),
            new ModuloPlano("10789", "Metodologias de desenvolvimento de software", 25, false),
            new ModuloPlano("10871", "Introdução à administração de sistemas", 50, false),
            new ModuloPlano("10872", "Administração de sistemas", 50, false),
            new ModuloPlano("10873", "Arquitetura de sistemas em cloud", 50, false),
            new ModuloPlano("10874", "Arquiteturas híbridas e gestão de serviços", 50, false),
            new ModuloPlano("10875", "CloudOps e cloud automation", 50, false),
            new ModuloPlano("10876", "Enterprise process mining", 50, false),
            new ModuloPlano("10877", "Enterprise process automation", 50, false),
            new ModuloPlano("7855", "Plano de negócio – criação de pequenos e médios negócios", 50, false),
            new ModuloPlano("8598", "Desenvolvimento pessoal e técnicas de procura de emprego", 25, false),
            new ModuloPlano("8599", "Comunicação assertiva e técnicas de procura de emprego", 25, false),
            new ModuloPlano("8600", "Competências empreendedoras e técnicas de procura de emprego", 25, false),
            new ModuloPlano("10672", "Introdução à utilização e proteção dos dados pessoais", 25, false),
            new ModuloPlano("10746", "Segurança e Saúde no Trabalho – situações epidémicas/pandémicas", 25, false),
            new ModuloPlano("10759", "Teletrabalho", 25, false),
            }
        };

        public static int TemposSemanais(int horas)
        {
            return Math.Max(1, (int)Math.Round(horas / 105.0, MidpointRounding.AwayFromZero));
        }
    }
}
