'use strict';

/* =====================================================================
   Day View - telas do sistema (JavaScript simples, sem bibliotecas)
   1. Ferramentas (chamar a API, criar elementos, janelas, avisos)
   2. Entrada: login, cadastro, esqueci a senha, nova senha
   3. Menu lateral de quadros
   4. Tela 1: lista de atividades
   5. Tela 2: quadro Kanban
   6. Perfil
   ===================================================================== */

const API = '/api';
const CHAVE_TOKEN = 'dayview_token';

let token = localStorage.getItem(CHAVE_TOKEN);
let usuario = null;
let quadros = [];
let quadroAtual = null;   // null = está na lista; senão é o id do quadro aberto no Kanban

const $ = (id) => document.getElementById(id);

/* ---------- 1. Ferramentas ---------- */

// Cria um elemento HTML. Usar textos (e não innerHTML) evita problemas de segurança.
function h(tag, props = {}, ...filhos) {
  const e = document.createElement(tag);
  for (const [chave, valor] of Object.entries(props)) {
    if (valor === undefined || valor === null || valor === false) continue;
    if (chave === 'class') e.className = valor;
    else if (chave === 'style') Object.assign(e.style, valor);
    else if (chave.startsWith('on')) e.addEventListener(chave.slice(2), valor);
    else if (valor === true) e.setAttribute(chave, '');
    else e.setAttribute(chave, valor);
  }
  for (const f of filhos.flat()) {
    if (f !== null && f !== undefined && f !== false) e.append(f);
  }
  return e;
}

// Chama a API. Devolve os dados ou lança um Error com a mensagem para mostrar ao usuário.
async function api(metodo, caminho, corpo) {
  const opcoes = { method: metodo, headers: {} };
  if (corpo !== undefined) {
    opcoes.headers['Content-Type'] = 'application/json';
    opcoes.body = JSON.stringify(corpo);
  }
  if (token) opcoes.headers['Authorization'] = 'Bearer ' + token;

  let resposta;
  try {
    resposta = await fetch(API + caminho, opcoes);
  } catch {
    throw new Error('Não foi possível conectar ao servidor. A API está ligada?');
  }

  if (resposta.status === 204) return null;

  let dados = null;
  try { dados = await resposta.json(); } catch { /* resposta sem corpo */ }

  if (!resposta.ok) {
    if (resposta.status === 401 && token) {
      sair();
      throw new Error('Sua sessão terminou. Entre de novo.');
    }
    throw new Error((dados && (dados.detail || dados.title)) || 'Algo deu errado. Tente de novo.');
  }
  return dados;
}

let temporizadorAviso = null;
function aviso(texto, erro = false) {
  const caixa = $('aviso');
  caixa.textContent = texto;
  caixa.classList.toggle('erro', erro);
  caixa.classList.remove('oculto');
  clearTimeout(temporizadorAviso);
  temporizadorAviso = setTimeout(() => caixa.classList.add('oculto'), 4000);
}

// Executa uma ação e mostra o erro (se acontecer) em um aviso.
async function seguro(funcao) {
  try {
    await funcao();
  } catch (erro) {
    aviso(erro.message, true);
  }
}
const acao = (funcao) => () => seguro(funcao);

// Janela de perguntas/confirmações. Devolve os valores digitados, ou null se cancelar.
function abrirDialogo({ titulo, mensagem = '', campos = [], botao = 'Salvar', perigo = false, extra = null }) {
  return new Promise((resolve) => {
    const janela = $('modal');
    let resultado = null;

    const botoes = h('div', { class: 'acoes' },
      h('button', { type: 'button', class: 'sec', onclick: () => janela.close() }, 'Cancelar'),
      extra && h('button', { type: 'button', class: 'perigo', onclick: () => { resultado = { __extra: true }; janela.close(); } }, extra),
      h('button', { type: 'submit', class: perigo ? 'perigo' : '' }, botao));

    const form = h('form', { method: 'dialog' },
      h('h3', {}, titulo),
      mensagem && h('p', {}, mensagem),
      campos.map((c) => h('label', {}, c.rotulo,
        c.tipo === 'textarea'
          ? h('textarea', { name: c.nome, maxlength: c.max, rows: 4 }, c.valor || '')
          : h('input', { name: c.nome, type: c.tipo || 'text', value: c.valor || '', maxlength: c.max }))),
      botoes);

    form.addEventListener('submit', (e) => {
      e.preventDefault();
      resultado = Object.fromEntries(new FormData(form));
      janela.close();
    });

    janela.replaceChildren(form);
    janela.addEventListener('close', () => resolve(resultado), { once: true });
    janela.showModal();
  });
}

function formatarData(texto) {
  if (!texto) return '—';
  const [ano, mes, dia] = texto.split('-');
  return `${dia}/${mes}/${ano}`;
}

/* ---------- 2. Entrada ---------- */

function mostrarForm(id) {
  for (const f of document.querySelectorAll('#auth form')) {
    f.classList.toggle('oculto', f.id !== id);
  }
}

document.querySelectorAll('[data-ir]').forEach((link) => {
  link.addEventListener('click', (e) => {
    e.preventDefault();
    mostrarForm(link.dataset.ir);
  });
});

$('formLogin').addEventListener('submit', (e) => {
  e.preventDefault();
  const form = e.target;
  seguro(async () => {
    const d = Object.fromEntries(new FormData(form));
    const resposta = await api('POST', '/auth/login', { email: d.email, senha: d.senha });
    token = resposta.token;
    localStorage.setItem(CHAVE_TOKEN, token);
    form.reset();
    await entrarNoApp();
  });
});

$('formCadastro').addEventListener('submit', (e) => {
  e.preventDefault();
  const form = e.target;
  seguro(async () => {
    const d = Object.fromEntries(new FormData(form));
    await api('POST', '/auth/cadastro', {
      nome: d.nome, email: d.email, senha: d.senha, confirmacaoSenha: d.confirmacao
    });
    aviso('Conta criada! Agora é só entrar. ☕');
    $('formLogin').elements.email.value = d.email;
    form.reset();
    mostrarForm('formLogin');
  });
});

$('formEsqueci').addEventListener('submit', (e) => {
  e.preventDefault();
  const form = e.target;
  seguro(async () => {
    const d = Object.fromEntries(new FormData(form));
    const resposta = await api('POST', '/auth/esqueci-senha', { email: d.email });
    aviso(resposta.mensagem);
    form.reset();
    mostrarForm('formLogin');
  });
});

$('formRedefinir').addEventListener('submit', (e) => {
  e.preventDefault();
  const form = e.target;
  seguro(async () => {
    const d = Object.fromEntries(new FormData(form));
    const resposta = await api('POST', '/auth/redefinir-senha', {
      email: d.email, token: d.token, novaSenha: d.senha, confirmacaoSenha: d.confirmacao
    });
    aviso(resposta.mensagem);
    history.replaceState({}, '', '/');   // tira o código do endereço
    form.reset();
    mostrarForm('formLogin');
  });
});

async function entrarNoApp() {
  usuario = await api('GET', '/usuarios/eu');
  $('nomeUsuario').textContent = usuario.nome;
  $('auth').classList.add('oculto');
  $('app').classList.remove('oculto');
  await carregarQuadros();
  await abrirLista();
}

function sair() {
  token = null;
  usuario = null;
  localStorage.removeItem(CHAVE_TOKEN);
  $('app').classList.add('oculto');
  $('auth').classList.remove('oculto');
  mostrarForm('formLogin');
}

$('btnSair').addEventListener('click', acao(async () => {
  try { await api('POST', '/auth/logout'); } catch { /* sair mesmo assim */ }
  sair();
}));

/* ---------- 3. Menu lateral de quadros ---------- */

async function carregarQuadros() {
  quadros = await api('GET', '/quadros');
  renderMenu();
  preencherSelects();
}

function renderMenu() {
  $('btnLista').classList.toggle('ativo', quadroAtual === null);
  const ul = $('listaQuadros');
  ul.replaceChildren();
  for (const q of quadros) {
    ul.append(h('li', { class: q.id === quadroAtual ? 'ativo' : '' },
      h('button', { class: 'nome-quadro', title: q.nome, onclick: acao(() => abrirKanban(q.id)) }, q.nome),
      h('button', { class: 'icone', title: 'Renomear quadro', onclick: acao(() => renomearQuadro(q)) }, '✎'),
      h('button', { class: 'icone', title: 'Excluir quadro', onclick: acao(() => excluirQuadro(q)) }, '🗑')));
  }
}

// Atualiza as listas de escolha de quadro da tela da lista, mantendo o que estava selecionado.
function preencherSelects() {
  const novo = $('novoQuadro');
  const filtro = $('filtroQuadro');
  const novoAntes = novo.value;
  const filtroAntes = filtro.value;

  novo.replaceChildren(...quadros.map((q) => h('option', { value: q.id }, q.nome)));
  filtro.replaceChildren(
    h('option', { value: '' }, 'Todos os quadros'),
    ...quadros.map((q) => h('option', { value: q.id }, q.nome)));

  if (quadros.some((q) => q.id === novoAntes)) novo.value = novoAntes;
  if (quadros.some((q) => q.id === filtroAntes)) filtro.value = filtroAntes;
}

$('btnNovoQuadro').addEventListener('click', acao(async () => {
  const r = await abrirDialogo({
    titulo: 'Novo quadro',
    campos: [{ nome: 'nome', rotulo: 'Nome do quadro', max: 50 }],
    botao: 'Criar'
  });
  if (!r) return;
  const criado = await api('POST', '/quadros', { nome: r.nome });
  await carregarQuadros();
  await abrirKanban(criado.id);
}));

async function renomearQuadro(q) {
  const r = await abrirDialogo({
    titulo: 'Renomear quadro',
    campos: [{ nome: 'nome', rotulo: 'Novo nome', valor: q.nome, max: 50 }]
  });
  if (!r) return;
  await api('PUT', '/quadros/' + q.id, { nome: r.nome });
  await carregarQuadros();
  await recarregarTela();
}

async function excluirQuadro(q) {
  // busca de novo para saber quantas atividades existem agora
  const atuais = await api('GET', '/quadros');
  const atual = atuais.find((x) => x.id === q.id) || q;
  const r = await abrirDialogo({
    titulo: 'Excluir quadro?',
    mensagem: `O quadro "${q.nome}" e as ${atual.totalAtividades} atividade(s) dentro dele serão apagados para sempre.`,
    botao: 'Excluir',
    perigo: true
  });
  if (!r) return;
  await api('DELETE', '/quadros/' + q.id);
  await carregarQuadros();
  if (quadroAtual === q.id) await abrirLista();
  else await recarregarTela();
  aviso('Quadro excluído.');
}

$('btnLista').addEventListener('click', acao(abrirLista));

async function recarregarTela() {
  if (quadroAtual === null) await carregarLista();
  else await carregarKanban();
}

/* ---------- 4. Tela 1: lista de atividades ---------- */

async function abrirLista() {
  quadroAtual = null;
  renderMenu();
  $('titulo').textContent = '📋 Minha lista';
  $('telaLista').classList.remove('oculto');
  $('telaKanban').classList.add('oculto');
  await carregarLista();
}

async function carregarLista() {
  const filtro = $('filtroQuadro').value;
  const caminho = '/atividades' + (filtro ? '?quadroId=' + encodeURIComponent(filtro) : '');
  const lista = await api('GET', caminho);

  const ul = $('atividades');
  ul.replaceChildren();

  if (lista.length === 0) {
    ul.append(h('li', { class: 'vazio' }, 'Nenhuma atividade por aqui. Que tal adicionar a primeira? ☕'));
    return;
  }

  for (const a of lista) {
    ul.append(h('li', {},
      // a cor do texto é a da coluna em que a atividade está (RN20)
      h('span', { class: 'texto', style: { color: a.corTexto } }, a.titulo),
      h('span', { class: 'etiqueta', style: { background: a.corPastel } }, a.colunaNome),
      h('span', { class: 'quadro-nome' }, a.quadroNome),
      h('button', { class: 'icone', title: 'Editar título', onclick: acao(() => editarTitulo(a)) }, '✎'),
      h('button', { class: 'icone', title: 'Excluir atividade', onclick: acao(() => excluirAtividade(a)) }, '🗑')));
  }
}

$('formAtividade').addEventListener('submit', (e) => {
  e.preventDefault();
  seguro(async () => {
    const titulo = $('novoTitulo').value;
    const quadroId = $('novoQuadro').value || null;
    await api('POST', '/atividades', { titulo, quadroId });
    $('novoTitulo').value = '';
    await carregarQuadros();   // atualiza as contagens
    await carregarLista();
  });
});

$('filtroQuadro').addEventListener('change', acao(carregarLista));

async function editarTitulo(a) {
  const r = await abrirDialogo({
    titulo: 'Editar atividade',
    campos: [{ nome: 'titulo', rotulo: 'Título', valor: a.titulo, max: 100 }]
  });
  if (!r) return;
  await api('PUT', '/atividades/' + a.id, { titulo: r.titulo });
  await recarregarTela();
}

async function excluirAtividade(a) {
  const r = await abrirDialogo({
    titulo: 'Excluir atividade?',
    mensagem: `"${a.titulo}" será apagada da lista e do Kanban.`,
    botao: 'Excluir',
    perigo: true
  });
  if (!r) return;
  await api('DELETE', '/atividades/' + a.id);
  await carregarQuadros();
  await recarregarTela();
}

/* ---------- 5. Tela 2: quadro Kanban ---------- */

async function abrirKanban(id) {
  quadroAtual = id;
  renderMenu();
  $('telaLista').classList.add('oculto');
  $('telaKanban').classList.remove('oculto');
  $('progresso').classList.add('oculto');
  await carregarKanban();
}

async function carregarKanban() {
  const kanban = await api('GET', '/quadros/' + quadroAtual);
  $('titulo').textContent = '📌 ' + kanban.nome;

  const area = $('colunas');
  area.replaceChildren();

  for (const c of kanban.colunas) {
    const caixa = h('div', { class: 'coluna' },
      h('h3', { style: { background: c.corPastel } },
        h('span', {}, c.nome),
        h('span', {}, String(c.atividades.length))),
      c.atividades.map((a) => criarCartao(a, kanban.colunas)));

    // Arrastar e soltar um cartão em outra coluna
    caixa.addEventListener('dragover', (e) => { e.preventDefault(); caixa.classList.add('sobre'); });
    caixa.addEventListener('dragleave', () => caixa.classList.remove('sobre'));
    caixa.addEventListener('drop', (e) => {
      e.preventDefault();
      caixa.classList.remove('sobre');
      const id = e.dataTransfer.getData('text/plain');
      if (id) seguro(() => moverAtividade(id, c.coluna));
    });

    area.append(caixa);
  }

  if (!$('progresso').classList.contains('oculto')) await mostrarProgresso();
}

function criarCartao(a, colunas) {
  // Alternativa ao arrastar: escolher a coluna na lista
  const seletor = h('select', {
    title: 'Mover para...',
    onchange: (e) => seguro(() => moverAtividade(a.id, Number(e.target.value)))
  }, colunas.map((c) => h('option', { value: String(c.coluna), selected: c.coluna === a.coluna }, c.nome)));

  const cartao = h('div', { class: 'cartao', draggable: 'true' },
    h('div', { class: 'titulo' }, a.titulo),
    (a.dataInicio || a.dataFim) && h('div', { class: 'datas' }, `📅 ${formatarData(a.dataInicio)} → ${formatarData(a.dataFim)}`),
    a.observacoes && h('div', { class: 'datas' }, '💬 Tem observações'),
    h('div', { class: 'acoes' },
      seletor,
      h('button', { class: 'icone', title: 'Detalhes: datas e observações', onclick: acao(() => detalhar(a)) }, '📝')));

  cartao.addEventListener('dragstart', (e) => e.dataTransfer.setData('text/plain', a.id));
  return cartao;
}

async function moverAtividade(id, coluna) {
  await api('PATCH', `/atividades/${id}/coluna`, { coluna });
  await carregarKanban();
}

async function detalhar(a) {
  const r = await abrirDialogo({
    titulo: a.titulo,
    mensagem: 'Etapa atual: ' + a.colunaNome,
    campos: [
      { nome: 'dataInicio', rotulo: 'Data de início', tipo: 'date', valor: a.dataInicio || '' },
      { nome: 'dataFim', rotulo: 'Data de fim', tipo: 'date', valor: a.dataFim || '' },
      { nome: 'observacoes', rotulo: 'Observações', tipo: 'textarea', valor: a.observacoes || '', max: 500 }
    ]
  });
  if (!r) return;
  await api('PUT', `/atividades/${a.id}/detalhes`, {
    dataInicio: r.dataInicio || null,
    dataFim: r.dataFim || null,
    observacoes: r.observacoes || null
  });
  await carregarKanban();
}

$('btnProgresso').addEventListener('click', acao(async () => {
  const caixa = $('progresso');
  if (!caixa.classList.contains('oculto')) {
    caixa.classList.add('oculto');
    return;
  }
  await mostrarProgresso();
}));

async function mostrarProgresso() {
  const p = await api('GET', `/quadros/${quadroAtual}/progresso`);
  const caixa = $('progresso');
  caixa.replaceChildren(
    h('strong', {}, `${p.percentualConcluido}% concluído (${p.concluidas} de ${p.total} atividades)`),
    h('div', { class: 'barra-progresso' }, h('div', { style: { width: p.percentualConcluido + '%' } })),
    h('div', { class: 'resumo' },
      p.porColuna.map((c) => h('span', { style: { background: c.corPastel } }, `${c.nome}: ${c.quantidade}`))));
  caixa.classList.remove('oculto');
}

/* ---------- 6. Perfil ---------- */

$('btnPerfil').addEventListener('click', acao(async () => {
  const r = await abrirDialogo({
    titulo: 'Meu perfil',
    mensagem: 'E-mail: ' + usuario.email,
    campos: [{ nome: 'nome', rotulo: 'Nome ou apelido', valor: usuario.nome, max: 30 }],
    extra: 'Excluir meu perfil'
  });
  if (!r) return;
  if (r.__extra) {
    await excluirPerfil();
    return;
  }
  usuario = await api('PUT', '/usuarios/eu', { nome: r.nome });
  $('nomeUsuario').textContent = usuario.nome;
  aviso('Perfil atualizado.');
}));

async function excluirPerfil() {
  const r = await abrirDialogo({
    titulo: 'Excluir perfil?',
    mensagem: 'Seu perfil, seus quadros e suas atividades serão apagados para sempre. Digite sua senha para confirmar.',
    campos: [{ nome: 'senha', rotulo: 'Senha', tipo: 'password' }],
    botao: 'Excluir tudo',
    perigo: true
  });
  if (!r) return;
  await api('DELETE', '/usuarios/eu', { senha: r.senha });
  sair();
  aviso('Perfil excluído.');
}

/* ---------- Início ---------- */

async function iniciar() {
  // Veio do link do e-mail de redefinição de senha?
  const params = new URLSearchParams(location.search);
  if (params.get('token') && params.get('email')) {
    const form = $('formRedefinir');
    form.elements.email.value = params.get('email');
    form.elements.token.value = params.get('token');
    mostrarForm('formRedefinir');
    return;
  }

  if (token) {
    try {
      await entrarNoApp();
      return;
    } catch {
      sair();
    }
  }
  mostrarForm('formLogin');
}

iniciar();
