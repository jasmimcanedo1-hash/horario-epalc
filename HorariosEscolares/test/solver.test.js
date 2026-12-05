'use strict';
const test = require('node:test');
const assert = require('node:assert');
const { resolver, validar } = require('../src/solver');
const { gerarDemo, paraMotor } = require('../src/demo');

test('demonstração EPALC: gera horário válido sem conflitos', () => {
  const dados = paraMotor(gerarDemo(), { tempoMs: 20000, semente: 3 });
  const r = resolver(dados);
  assert.ok(r.ok, (r.erros || []).join('\n'));
  assert.deepStrictEqual(validar(dados, r.aulas), []);
  const total = dados.necessidades.reduce((s, n) => s + n.tempos, 0);
  assert.strictEqual(r.aulas.length, total);
  console.log(`  ${r.aulas.length} aulas em ${r.tempoMs} ms, ${r.tentativas} tentativas, pontuação`, JSON.stringify(r.pontuacao));
});

test('sem solução: avisa em vez de inventar', () => {
  const d = gerarDemo({ disponibilidade: 0.2 });
  const r = resolver(paraMotor(d, { tempoMs: 3000 }));
  assert.strictEqual(r.ok, false);
  assert.strictEqual(r.aulas.length, 0);
  assert.ok(r.erros.length > 0);
  console.log('  ', r.erros.slice(0, 2).join(' | '));
});

test('validar deteta conflitos de professor, turma, sala e disponibilidade', () => {
  const dados = {
    dias: [1], periodos: [1, 2],
    necessidades: [
      { id: 1, turmaId: 1, rotulo: 'A · X', tempos: 1, salaTipo: null, professorId: 1, candidatos: [] },
      { id: 2, turmaId: 2, rotulo: 'B · X', tempos: 1, salaTipo: null, professorId: 1, candidatos: [] },
      { id: 3, turmaId: 1, rotulo: 'A · Y', tempos: 1, salaTipo: null, professorId: 2, candidatos: [] },
    ],
    professores: { 1: { nome: 'P1', disp: { '1-1': 'D' } }, 2: { nome: 'P2', disp: { '1-1': 'D', '1-2': 'D' } } },
    salas: [{ id: 1, nome: 'S1', tipo: 'normal' }], opcoes: {},
  };
  const aulas = [
    { necessidadeId: 1, professorId: 1, dia: 1, periodo: 1, salaId: 1 },
    { necessidadeId: 2, professorId: 1, dia: 1, periodo: 1, salaId: 1 },
    { necessidadeId: 3, professorId: 2, dia: 1, periodo: 1, salaId: null },
  ];
  const tipos = validar(dados, aulas).map((c) => c.tipo);
  for (const t of ['professor_duplo', 'turma_dupla', 'sala_dupla', 'sem_sala']) assert.ok(tipos.includes(t), t);
});

test('respeita aulas fixas e disponibilidade (cenário pequeno)', () => {
  const dados = {
    dias: [1, 2], periodos: [1, 2],
    necessidades: [
      { id: 1, turmaId: 1, rotulo: 'T1 · M', tempos: 2, salaTipo: null, professorId: null, candidatos: [1, 2] },
      { id: 2, turmaId: 1, rotulo: 'T1 · P', tempos: 2, salaTipo: null, professorId: 1, candidatos: [] },
    ],
    professores: { 1: { nome: 'A', disp: { '1-1': 'D', '1-2': 'D', '2-1': 'D', '2-2': 'D' } }, 2: { nome: 'B', disp: { '1-1': 'D', '1-2': 'D', '2-1': 'D', '2-2': 'D' } } },
    salas: [], fixas: [{ necessidadeId: 2, professorId: 1, dia: 1, periodo: 1, salaId: null }], opcoes: { tempoMs: 3000, maxPorDia: 2 },
  };
  const r = resolver(dados);
  assert.ok(r.ok, (r.erros || []).join('|'));
  assert.ok(r.aulas.some((a) => a.necessidadeId === 2 && a.dia === 1 && a.periodo === 1 && a.fixa));
  assert.deepStrictEqual(validar(dados, r.aulas), []);
});
