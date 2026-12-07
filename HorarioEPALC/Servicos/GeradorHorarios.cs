using System.Diagnostics;
using HorarioEPALC.Models;

namespace HorarioEPALC.Servicos
{
    /// <summary>Uma disciplina de uma turma, já com o professor escolhido.</summary>
    public class AtribuicaoGerador
    {
        public int DisciplinaId { get; set; }
        public int Turma { get; set; }          // índice na lista de turmas
        public int Horas { get; set; }          // tempos por semana
        public bool Blocos { get; set; }        // aulas de 2 tempos seguidos
        public int Prof { get; set; }           // índice na lista de professores
        public string Etiqueta { get; set; } = "";
    }

    public class ProblemaGerador
    {
        public int Dias { get; set; } = 5;
        public int Periodos { get; set; } = 7;
        public int Slots => Dias * Periodos;

        public List<AtribuicaoGerador> Atribuicoes { get; } = new();
        public List<int> ProfessorIds { get; } = new();
        public List<string> NomesProfessores { get; } = new();
        public List<int> TurmaIds { get; } = new();
        public List<string> NomesTurmas { get; } = new();

        /// <summary>[professor * Slots + slot] = o professor marcou-se indisponível.</summary>
        public bool[] Indisponivel { get; set; } = Array.Empty<bool>();

        /// <summary>[índice do período] = um bloco de 2 tempos não pode começar aqui.</summary>
        public bool[] NaoJunta { get; set; } = Array.Empty<bool>();

        public List<string> Erros { get; } = new();
        public List<string> Avisos { get; } = new();
    }

    public class AulaGerada
    {
        public int Atribuicao { get; set; }
        public int Slot { get; set; }
        public int Tamanho { get; set; } = 1;
    }

    public class ResultadoGerador
    {
        public bool Sucesso { get; set; }
        public List<AulaGerada> Aulas { get; } = new();
        public List<string> Dificeis { get; } = new();
        public long Milissegundos { get; set; }
    }

    /// <summary>
    /// Gera o horário de todas as turmas para uma semana.
    /// Regras obrigatórias: um professor nunca dá duas aulas à mesma hora, uma turma nunca tem duas aulas à mesma hora,
    /// os tempos semanais de cada disciplina são cumpridos, as indisponibilidades dos professores são respeitadas e
    /// os blocos de 2 tempos nunca atravessam o almoço. Preferência: poucos buracos nos horários.
    /// </summary>
    public static class GeradorHorarios
    {
        public static ProblemaGerador Construir(
            IList<Turma> turmas,
            IList<Disciplina> disciplinas,
            IList<Professor> professores,
            IList<InteresseDisciplina> interesses,
            IList<Disponibilidade> disponibilidadesDaSemana)
        {
            var p = new ProblemaGerador();
            var periodos = PeriodoHorario.Todos();
            p.Periodos = periodos.Count;
            int S = p.Slots;

            p.NaoJunta = periodos.Select(x => !PeriodoHorario.PodeJuntarComSeguinte(x.Numero)).ToArray();

            var listaProf = professores.OrderBy(x => x.Id).ToList();
            var indiceProf = new Dictionary<int, int>();
            foreach (var prof in listaProf)
            {
                indiceProf[prof.Id] = p.ProfessorIds.Count;
                p.ProfessorIds.Add(prof.Id);
                p.NomesProfessores.Add(prof.Nome);
            }

            var listaTurmas = turmas.OrderBy(x => x.Id).ToList();
            var indiceTurma = new Dictionary<int, int>();
            foreach (var turma in listaTurmas)
            {
                indiceTurma[turma.Id] = p.TurmaIds.Count;
                p.TurmaIds.Add(turma.Id);
                p.NomesTurmas.Add(turma.Nome);
            }

            int nProf = p.ProfessorIds.Count;
            p.Indisponivel = new bool[Math.Max(nProf, 1) * S];

            var profComResposta = new HashSet<int>();
            foreach (var d in disponibilidadesDaSemana)
            {
                if (!indiceProf.TryGetValue(d.ProfessorId, out int pi))
                {
                    continue;
                }

                int dia = ((int)d.Dia + 6) % 7;          // segunda = 0
                int per = d.Periodo - 1;
                if (dia < 0 || dia >= p.Dias || per < 0 || per >= p.Periodos)
                {
                    continue;
                }

                profComResposta.Add(d.ProfessorId);
                if (!d.Disponivel)
                {
                    p.Indisponivel[pi * S + dia * p.Periodos + per] = true;
                }
            }

            var disponiveis = new int[Math.Max(nProf, 1)];
            for (int i = 0; i < nProf; i++)
            {
                for (int s = 0; s < S; s++)
                {
                    if (!p.Indisponivel[i * S + s])
                    {
                        disponiveis[i]++;
                    }
                }
            }

            var lista = disciplinas
                .Where(d => d.AulasSemanais > 0 && indiceTurma.ContainsKey(d.TurmaId))
                .OrderBy(d => d.Id)
                .ToList();

            string Etiqueta(Disciplina d) => listaTurmas[indiceTurma[d.TurmaId]].Nome + " · " + d.Nome;

            var carga = new int[Math.Max(nProf, 1)];
            var escolhido = new Dictionary<int, int>();   // DisciplinaId -> índice do professor
            var pendentes = new List<Disciplina>();

            foreach (var d in lista)
            {
                if (d.ProfessorId.HasValue)
                {
                    if (indiceProf.TryGetValue(d.ProfessorId.Value, out int pi))
                    {
                        escolhido[d.Id] = pi;
                        carga[pi] += d.AulasSemanais;
                    }
                    else
                    {
                        p.Erros.Add(Etiqueta(d) + ": o professor atribuído já não existe.");
                    }
                }
                else
                {
                    pendentes.Add(d);
                }
            }

            var candidatos = pendentes
                .Select(d => new
                {
                    Disciplina = d,
                    Professores = interesses
                        .Where(i => i.DisciplinaId == d.Id && indiceProf.ContainsKey(i.ProfessorId))
                        .Select(i => indiceProf[i.ProfessorId])
                        .Distinct()
                        .ToList()
                })
                .OrderBy(x => x.Professores.Count)
                .ThenByDescending(x => x.Disciplina.AulasSemanais)
                .ToList();

            foreach (var c in candidatos)
            {
                if (c.Professores.Count == 0)
                {
                    p.Erros.Add(Etiqueta(c.Disciplina) + ": nenhum professor escolheu esta disciplina.");
                    continue;
                }

                var horas = c.Disciplina.AulasSemanais;
                var comFolga = c.Professores.Where(i => carga[i] + horas <= disponiveis[i]).ToList();
                var piscina = comFolga.Count > 0 ? comFolga : c.Professores;
                int melhor = piscina
                    .OrderBy(i => carga[i])
                    .ThenByDescending(i => disponiveis[i])
                    .First();

                escolhido[c.Disciplina.Id] = melhor;
                carga[melhor] += horas;
            }

            // Verificações simples antes de procurar uma solução
            var horasTurma = new Dictionary<int, int>();
            foreach (var d in lista)
            {
                if (!escolhido.ContainsKey(d.Id))
                {
                    continue;
                }

                p.Atribuicoes.Add(new AtribuicaoGerador
                {
                    DisciplinaId = d.Id,
                    Turma = indiceTurma[d.TurmaId],
                    Horas = d.AulasSemanais,
                    Blocos = d.EmBlocos,
                    Prof = escolhido[d.Id],
                    Etiqueta = Etiqueta(d)
                });

                horasTurma[d.TurmaId] = (horasTurma.TryGetValue(d.TurmaId, out int h) ? h : 0) + d.AulasSemanais;
            }

            foreach (var par in horasTurma)
            {
                if (par.Value > S)
                {
                    p.Erros.Add("A turma " + listaTurmas[indiceTurma[par.Key]].Nome + " precisa de " + par.Value +
                                " tempos, mas a semana só tem " + S + ".");
                }
            }

            for (int i = 0; i < nProf; i++)
            {
                if (carga[i] > disponiveis[i])
                {
                    p.Erros.Add(p.NomesProfessores[i] + " tem " + carga[i] + " tempos atribuídos e só " +
                                disponiveis[i] + " tempos disponíveis.");
                }

                if (carga[i] > 0 && !profComResposta.Contains(p.ProfessorIds[i]))
                {
                    p.Avisos.Add(p.NomesProfessores[i] + " ainda não preencheu a disponibilidade desta semana (considerado sempre disponível).");
                }
            }

            return p;
        }

        private static List<int> Unidades(AtribuicaoGerador a)
        {
            var u = new List<int>();
            int h = a.Horas;
            if (a.Blocos)
            {
                while (h >= 2)
                {
                    u.Add(2);
                    h -= 2;
                }
            }

            while (h > 0)
            {
                u.Add(1);
                h--;
            }

            return u;
        }

        private sealed class Unidade
        {
            public int A;   // índice da atribuição
            public int S;   // tempo inicial (dia * Periodos + período)
            public int N;   // 1 ou 2 tempos seguidos
        }

        public static ResultadoGerador Resolver(ProblemaGerador p, int limiteMs = 9000, int semente = 7)
        {
            var cron = Stopwatch.StartNew();
            var rnd = new Random(semente);
            int D = p.Dias, P = p.Periodos, S = D * P;
            int nA = p.Atribuicoes.Count, nC = p.NomesTurmas.Count, nT = p.NomesProfessores.Count;

            var L = new List<Unidade>();
            for (int i = 0; i < nA; i++)
            {
                foreach (int n in Unidades(p.Atribuicoes[i]))
                {
                    L.Add(new Unidade { A = i, S = -1, N = n });
                }
            }

            var ocupProf = new int[Math.Max(nT, 1) * S];
            var ocupTurma = new int[Math.Max(nC, 1) * S];
            var tentativas = new int[Math.Max(nA, 1)];

            bool InicioValido(int n, int s)
            {
                return n == 1 || (s % P < P - 1 && !p.NaoJunta[s % P]);
            }

            int Conflitos(Unidade l, int s)
            {
                if (!InicioValido(l.N, s))
                {
                    return 50;
                }

                var x = p.Atribuicoes[l.A];
                int n = 0;
                for (int k = 0; k < l.N; k++)
                {
                    int q = s + k;
                    int igual = (l.S >= 0 && q >= l.S && q < l.S + l.N) ? 1 : 0;
                    if (p.Indisponivel[x.Prof * S + q])
                    {
                        n++;
                    }

                    n += ocupProf[x.Prof * S + q] - igual;
                    n += ocupTurma[x.Turma * S + q] - igual;
                }

                return n;
            }

            void Colocar(Unidade l, int s, int valor)
            {
                var x = p.Atribuicoes[l.A];
                for (int k = 0; k < l.N; k++)
                {
                    ocupProf[x.Prof * S + s + k] += valor;
                    ocupTurma[x.Turma * S + s + k] += valor;
                }
            }

            int Bits(int periodo, int n)
            {
                return ((1 << n) - 1) << periodo;
            }

            int Buracos(int mascara)
            {
                if (mascara == 0)
                {
                    return 0;
                }

                int lo = 0;
                while ((mascara & (1 << lo)) == 0)
                {
                    lo++;
                }

                int hi = P - 1;
                while ((mascara & (1 << hi)) == 0)
                {
                    hi--;
                }

                int n = 0;
                for (int q = lo; q <= hi; q++)
                {
                    if ((mascara & (1 << q)) == 0)
                    {
                        n++;
                    }
                }

                return n;
            }

            int NaoDisponiveis(int prof)
            {
                int u = 0;
                for (int s = 0; s < S; s++)
                {
                    if (p.Indisponivel[prof * S + s])
                    {
                        u++;
                    }
                }

                return u;
            }

            // Colocação inicial: blocos primeiro, e os professores com menos disponibilidade primeiro
            var ordem = Enumerable.Range(0, L.Count)
                .OrderByDescending(i => L[i].N)
                .ThenByDescending(i => NaoDisponiveis(p.Atribuicoes[L[i].A].Prof))
                .ToList();

            foreach (int i in ordem)
            {
                var l = L[i];
                double melhor = double.MaxValue;
                int melhorSlot = 0;
                for (int s = 0; s < S; s++)
                {
                    double c = Conflitos(l, s) * 100 + rnd.NextDouble();
                    if (c < melhor)
                    {
                        melhor = c;
                        melhorSlot = s;
                    }
                }

                l.S = melhorSlot;
                Colocar(l, melhorSlot, 1);
            }

            // Depois de não haver conflitos: reduz os buracos nos horários das turmas e dos professores
            // Custo de um dia de uma turma: buracos, começar logo no 1.º tempo, todos os dias com aulas e dias equilibrados
            double CustoTurma(int mascara)
            {
                if (mascara == 0)
                {
                    return 25;
                }

                int lo = 0;
                while ((mascara & (1 << lo)) == 0)
                {
                    lo++;
                }

                int n = System.Numerics.BitOperations.PopCount((uint)mascara);
                return Buracos(mascara) * 6 + lo * 3 + n * n * 0.7;
            }

            void Melhorar()
            {
                var mascaraTurma = new int[Math.Max(nC, 1) * D];
                var mascaraProf = new int[Math.Max(nT, 1) * D];
                foreach (var l in L)
                {
                    var x = p.Atribuicoes[l.A];
                    int d = l.S / P, per = l.S % P;
                    mascaraTurma[x.Turma * D + d] |= Bits(per, l.N);
                    mascaraProf[x.Prof * D + d] |= Bits(per, l.N);
                }

                long fim = cron.ElapsedMilliseconds + (long)Math.Min(2500, Math.Max(300, limiteMs * 0.3));
                for (int volta = 0; volta < 20 && cron.ElapsedMilliseconds < fim; volta++)
                {
                    int mexidas = 0;
                    var indices = Enumerable.Range(0, L.Count).ToArray();
                    for (int j = indices.Length - 1; j > 0; j--)
                    {
                        int k = rnd.Next(j + 1);
                        (indices[j], indices[k]) = (indices[k], indices[j]);
                    }

                    foreach (int i in indices)
                    {
                        var l = L[i];
                        var x = p.Atribuicoes[l.A];
                        int d0 = l.S / P, p0 = l.S % P;
                        int turma0 = mascaraTurma[x.Turma * D + d0] & ~Bits(p0, l.N);
                        int prof0 = mascaraProf[x.Prof * D + d0] & ~Bits(p0, l.N);
                        double baseCusto = CustoTurma(mascaraTurma[x.Turma * D + d0]) + Buracos(mascaraProf[x.Prof * D + d0]) * 3;

                        double melhorDelta = 0;
                        int melhorSlot = -1;
                        for (int s = 0; s < S; s++)
                        {
                            if (s == l.S || Conflitos(l, s) > 0)
                            {
                                continue;
                            }

                            int d = s / P, per = s % P;
                            double novo;
                            double antigo = baseCusto;
                            if (d == d0)
                            {
                                novo = CustoTurma(turma0 | Bits(per, l.N)) + Buracos(prof0 | Bits(per, l.N)) * 3;
                            }
                            else
                            {
                                int mt = mascaraTurma[x.Turma * D + d];
                                int mp = mascaraProf[x.Prof * D + d];
                                novo = CustoTurma(turma0) + Buracos(prof0) * 3
                                     + CustoTurma(mt | Bits(per, l.N)) + Buracos(mp | Bits(per, l.N)) * 3;
                                antigo = baseCusto + CustoTurma(mt) + Buracos(mp) * 3;
                            }

                            double delta = novo - antigo;
                            if (delta < melhorDelta - 1e-9)
                            {
                                melhorDelta = delta;
                                melhorSlot = s;
                            }
                        }

                        if (melhorSlot >= 0)
                        {
                            int d = melhorSlot / P, per = melhorSlot % P;
                            mascaraTurma[x.Turma * D + d0] = turma0;
                            mascaraProf[x.Prof * D + d0] = prof0;
                            Colocar(l, l.S, -1);
                            l.S = melhorSlot;
                            Colocar(l, melhorSlot, 1);
                            mascaraTurma[x.Turma * D + d] |= Bits(per, l.N);
                            mascaraProf[x.Prof * D + d] |= Bits(per, l.N);
                            mexidas++;
                        }
                    }

                    if (mexidas == 0)
                    {
                        break;
                    }
                }
            }

            var resultado = new ResultadoGerador();
            var proibidas = new int[L.Count * S];
            int iteracao = 0;

            while (cron.ElapsedMilliseconds < limiteMs)
            {
                var conflituosas = new List<int>();
                for (int i = 0; i < L.Count; i++)
                {
                    if (Conflitos(L[i], L[i].S) > 0)
                    {
                        conflituosas.Add(i);
                    }
                }

                if (conflituosas.Count == 0)
                {
                    Melhorar();
                    resultado.Sucesso = true;
                    foreach (var l in L)
                    {
                        resultado.Aulas.Add(new AulaGerada { Atribuicao = l.A, Slot = l.S, Tamanho = l.N });
                    }

                    resultado.Milissegundos = cron.ElapsedMilliseconds;
                    return resultado;
                }

                for (int k = 0; k < 40 && cron.ElapsedMilliseconds < limiteMs; k++)
                {
                    int i = conflituosas[rnd.Next(conflituosas.Count)];
                    var l = L[i];
                    iteracao++;
                    tentativas[l.A]++;

                    double melhor = double.MaxValue;
                    int novoSlot = l.S;
                    for (int s = 0; s < S; s++)
                    {
                        if (s == l.S)
                        {
                            continue;
                        }

                        double c = Conflitos(l, s) * 10 + rnd.NextDouble();
                        if (proibidas[i * S + s] > iteracao)
                        {
                            c += 25;
                        }

                        if (c < melhor)
                        {
                            melhor = c;
                            novoSlot = s;
                        }
                    }

                    if (rnd.NextDouble() < 0.04)
                    {
                        int aleatorio = rnd.Next(S);
                        if (InicioValido(l.N, aleatorio))
                        {
                            novoSlot = aleatorio;
                        }
                    }

                    if (novoSlot != l.S)
                    {
                        proibidas[i * S + l.S] = iteracao + 12 + rnd.Next(8);
                        Colocar(l, l.S, -1);
                        l.S = novoSlot;
                        Colocar(l, novoSlot, 1);
                    }
                }
            }

            resultado.Sucesso = false;
            resultado.Milissegundos = cron.ElapsedMilliseconds;
            resultado.Dificeis.AddRange(
                Enumerable.Range(0, nA)
                    .Where(i => tentativas[i] > 0)
                    .OrderByDescending(i => tentativas[i])
                    .Take(4)
                    .Select(i => p.Atribuicoes[i].Etiqueta));
            return resultado;
        }

        /// <summary>Verificação final independente do algoritmo: devolve as regras obrigatórias que falham (lista vazia = tudo certo).</summary>
        public static List<string> Validar(ProblemaGerador p, IList<AulaGerada> aulas)
        {
            var erros = new List<string>();
            int P = p.Periodos, S = p.Slots;
            var prof = new HashSet<(int, int)>();
            var turma = new HashSet<(int, int)>();
            var horas = new int[Math.Max(p.Atribuicoes.Count, 1)];

            foreach (var aula in aulas)
            {
                var a = p.Atribuicoes[aula.Atribuicao];
                horas[aula.Atribuicao] += aula.Tamanho;

                if (aula.Tamanho == 2 && (aula.Slot % P >= P - 1 || p.NaoJunta[aula.Slot % P]))
                {
                    erros.Add(a.Etiqueta + ": bloco de 2 tempos inválido.");
                }

                for (int k = 0; k < aula.Tamanho; k++)
                {
                    int q = aula.Slot + k;
                    if (!prof.Add((a.Prof, q)))
                    {
                        erros.Add(p.NomesProfessores[a.Prof] + " tem duas aulas ao mesmo tempo.");
                    }

                    if (!turma.Add((a.Turma, q)))
                    {
                        erros.Add("A turma " + p.NomesTurmas[a.Turma] + " tem duas aulas ao mesmo tempo.");
                    }

                    if (p.Indisponivel[a.Prof * S + q])
                    {
                        erros.Add(p.NomesProfessores[a.Prof] + " está indisponível num tempo atribuído (" + a.Etiqueta + ").");
                    }
                }
            }

            for (int i = 0; i < p.Atribuicoes.Count; i++)
            {
                if (horas[i] != p.Atribuicoes[i].Horas)
                {
                    erros.Add(p.Atribuicoes[i].Etiqueta + ": tem " + horas[i] + " de " + p.Atribuicoes[i].Horas + " tempos.");
                }
            }

            return erros;
        }
    }
}
