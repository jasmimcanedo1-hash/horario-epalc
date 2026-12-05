'use strict';
// Dados FICTÍCIOS de demonstração (cursos e tempos do EPALC; professores inventados).
const { mulberry32 } = require('./solver');

const PERIODOS = [
  { numero: 1, inicio: '09:00', fim: '10:15', letivo: 1 },
  { numero: 2, inicio: '10:15', fim: '11:15', letivo: 1 },
  { numero: 3, inicio: '11:15', fim: '12:30', letivo: 1 },
  { numero: 4, inicio: '13:00', fim: '13:10', letivo: 0 }, // intervalo curto: bloqueado por omissão
  { numero: 5, inicio: '13:10', fim: '14:10', letivo: 1 },
  { numero: 6, inicio: '14:10', fim: '15:10', letivo: 1 },
  { numero: 7, inicio: '15:10', fim: '16:10', letivo: 1 },
];

const SALAS = [
  ['Sala 1', 'normal'], ['Sala 2', 'normal'], ['Sala 3', 'normal'], ['Sala 4', 'normal'], ['Sala 5', 'normal'], ['Sala 6', 'normal'],
  ['Lab. Informática 1', 'informatica'], ['Lab. Informática 2', 'informatica'],
  ['Laboratório', 'laboratorio'], ['Pavilhão', 'ginasio'], ['Oficina Elétrica', 'oficina'],
  ['Sala de Cabeleireiro', 'cabeleireiro'], ['Sala de Termas', 'termas'],
];

const COMUM = [['Português', 3, null, 'port'], ['Inglês', 2, null, 'ing'], ['Matemática', 3, null, 'mat'], ['Educação Física', 2, 'ginasio', 'ef'], ['Área de Integração', 2, null, 'ai']];
const CURSOS = [
  { nome: 'Programador/a de Informática', turmas: [['PI 1.º A', 1], ['PI 2.º A', 2]], esp: [['Programação', 4, 'informatica', 'info'], ['Bases de Dados', 3, 'informatica', 'info'], ['Sistemas Operativos', 3, 'informatica', 'info'], ['Redes', 2, null, 'info']] },
  { nome: 'Técnico/a de Informática de Gestão', turmas: [['TIG 1.º A', 1], ['TIG 2.º A', 2]], esp: [['Gestão de Empresas', 3, null, 'gest'], ['Programação Web', 3, 'informatica', 'info'], ['Folha de Cálculo', 3, 'informatica', 'info'], ['Contabilidade', 3, null, 'gest']] },
  { nome: 'Técnico de Sistemas Eólicos e Fotovoltaicos', turmas: [['TSEF 1.º A', 1]], esp: [['Eletricidade', 4, 'oficina', 'elet'], ['Energia Solar', 3, null, 'elet'], ['Energia Eólica', 3, null, 'elet'], ['Desenho Técnico', 2, null, 'elet']] },
  { nome: 'Técnico de Gestão de Ambiente', turmas: [['TGA 1.º A', 1]], esp: [['Ecologia', 3, null, 'amb'], ['Gestão de Resíduos', 3, null, 'amb'], ['Química Ambiental', 3, 'laboratorio', 'amb'], ['Legislação Ambiental', 3, null, 'gest']] },
  { nome: 'Técnico/a de Termalismo', turmas: [['TT 1.º A', 1]], esp: [['Anatomia', 3, null, 'term'], ['Técnicas de Massagem', 4, 'termas', 'term'], ['Hidrologia', 3, null, 'term'], ['Atendimento', 2, null, 'gest']] },
  { nome: 'Cabeleireiro/a', turmas: [['CAB 1.º A', 1], ['CAB 2.º A', 2]], esp: [['Técnicas de Corte', 5, 'cabeleireiro', 'cab'], ['Coloração', 4, 'cabeleireiro', 'cab'], ['Estética e Imagem', 3, null, 'cab']] },
];
const POOLS = {
  port: ['Marta Figueiredo', 'Rui Sampaio'], ing: ['Helena Brandão', 'Tiago Meireles'], mat: ['Paulo Nogueira', 'Sónia Albuquerque'],
  ef: ['Nuno Valadares', 'Inês Cardoso'], ai: ['Rita Mourão', 'Marta Figueiredo'],
  info: ['Carlos Pimentel', 'Joana Lacerda', 'Filipe Barroso'], gest: ['Teresa Quintela', 'Joana Lacerda'],
  elet: ['André Cerqueira', 'Luís Magalhães'], amb: ['Patrícia Domingues', 'Luís Magalhães'],
  term: ['Sofia Anjos', 'Patrícia Domingues'], cab: ['Cláudia Rebelo', 'Vera Lourenço'],
};

/** Devolve linhas relacionais com ids já atribuídos. `carga` reduz a disponibilidade (dificuldade). */
function gerarDemo(opts = {}) {
  const rng = mulberry32(opts.semente || 7);
  const dias = [1, 2, 3, 4, 5];
  const letivos = PERIODOS.filter((p) => p.letivo).map((p) => p.numero);
  const out = { periodos: PERIODOS.map((p, i) => ({ id: i + 1, ...p })), salas: SALAS.map(([nome, tipo], i) => ({ id: i + 1, nome, tipo })), cursos: [], turmas: [], disciplinas: [], necessidades: [], professores: [], respostas: {} };
  const discId = new Map();
  const disc = (nome) => { if (!discId.has(nome)) { discId.set(nome, discId.size + 1); out.disciplinas.push({ id: discId.get(nome), nome }); } return discId.get(nome); };
  const profId = new Map();
  const prof = (nome) => {
    if (!profId.has(nome)) {
      const id = profId.size + 1; profId.set(nome, id);
      const email = nome.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().replace(/\s+/g, '.') + '@escola.exemplo.pt';
      out.professores.push({ id, nome, email });
    }
    return profId.get(nome);
  };
  let tid = 0, nid = 0;
  CURSOS.forEach((c, ci) => {
    const cursoId = ci + 1; out.cursos.push({ id: cursoId, nome: c.nome });
    for (const [nome, ano] of c.turmas) {
      const turmaId = ++tid; out.turmas.push({ id: turmaId, nome, cursoId, ano });
      for (const [dn, tempos, tipo, pool] of [...COMUM, ...c.esp]) {
        out.necessidades.push({ id: ++nid, turmaId, disciplinaId: disc(dn), tempos, salaTipo: tipo, professorId: null, candidatos: POOLS[pool].map(prof) });
      }
    }
  });
  // disponibilidades fictícias: cada professor tem ~70-75 % dos tempos livres e um dia mais curto
  const fator = opts.disponibilidade == null ? 0.78 : opts.disponibilidade;
  for (const p of out.professores) {
    const disp = {};
    const diaFolga = dias[Math.floor(rng() * dias.length)];
    for (const d of dias) for (const t of letivos) {
      if (d === diaFolga && rng() < 0.7) continue;
      if (rng() < fator) disp[`${d}-${t}`] = rng() < 0.12 ? 'P' : 'D';
    }
    out.respostas[p.id] = { disp, excecoes: '', confirmado: 1 };
  }
  return out;
}

/** Converte linhas relacionais para a entrada do motor. */
function paraMotor(d, opcoes = {}) {
  const lectivos = d.periodos.filter((p) => p.letivo).sort((a, b) => a.numero - b.numero).map((p) => p.numero);
  const nomeTurma = new Map(d.turmas.map((t) => [t.id, t.nome]));
  const nomeDisc = new Map(d.disciplinas.map((x) => [x.id, x.nome]));
  const professores = {};
  for (const p of d.professores) professores[p.id] = { nome: p.nome, disp: (d.respostas[p.id] || {}).disp || {} };
  return {
    dias: [1, 2, 3, 4, 5], periodos: lectivos,
    necessidades: d.necessidades.map((n) => ({ id: n.id, turmaId: n.turmaId, rotulo: `${nomeTurma.get(n.turmaId)} · ${nomeDisc.get(n.disciplinaId)}`, tempos: n.tempos, salaTipo: n.salaTipo, professorId: n.professorId, candidatos: n.candidatos })),
    professores, salas: d.salas, fixas: [], opcoes,
  };
}

module.exports = { gerarDemo, paraMotor, PERIODOS };
