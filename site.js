{
const $ = (s, d = document) => d.querySelector(s), $$ = (s, d = document) => [...d.querySelectorAll(s)];
const raiz = document.documentElement, dock = $('.dock'), ilha = $('.ilha'), mini = $('.mini');
const calmo = matchMedia('(prefers-reduced-motion: reduce)'), ingles = raiz.lang.startsWith('en');
const faltam = new Set(); // textos sem tradução, para conferir
// Textos do painel em inglês; em português valem os próprios nomes
const EN = {"Início":"Home","Tamanho e cantos":"Size and corners","Posição":"Position","Cores":"Colors","Itens da barra":"Bar items","Efeitos":"Effects","Notch":"Notch","Ilha dinâmica":"Dynamic island","Barra do Windows":"Windows taskbar","Geral":"General",
"Escolha um estilo pronto e depois ajuste do seu jeito.":"Pick a ready-made style, then adjust it your way.","Usar a barra nova":"Use the new bar","Fica no lugar da barra do Windows. Desligue para voltar à original.":"Takes the place of the Windows taskbar. Turn it off to go back.",
"Estilos da barra":"Bar styles","Ilha":"Island","Cápsula":"Capsule","Clássica":"Classic","Lateral":"Side","Topo":"Top","Estilo Mac":"Mac style","Neon":"Neon","Cristal":"Crystal","Festa":"Party","Leve":"Light","Ajuste rápido":"Quick adjust","Arredondamento":"Roundness","Tamanho":"Size","Fundo (0% fica transparente)":"Background (0% is transparent)",
"Temas de cor":"Color themes","Original":"Original","Vidro":"Glass","Noite":"Night","Oceano":"Ocean","Floresta":"Forest","Pôr do sol":"Sunset","A barra muda na hora.":"The bar changes right away.","Cantos da barra":"Bar corners","Tamanho da barra":"Bar size","Tamanho dos ícones dentro dela":"Icon size inside it","Espaço entre os ícones":"Space between icons",
"Contorno":"Outline","Grossura":"Thickness","Cor do contorno":"Outline color","Suave":"Subtle","Mais cores":"More colors","A página abre espaço para a barra, igual às janelas no Windows.":"The page makes room for the bar, just like windows do.","Lugar na tela":"Place on the screen","Clique no lado da tela onde a barra deve ficar.":"Click the side of the screen where the bar should go.",
"Em cima":"Top edge","Embaixo":"Bottom edge","Na esquerda":"Left edge","Na direita":"Right edge","Deslocar ao longo da borda":"Slide along the edge","Distância da borda":"Distance from the edge","Ocupar a borda inteira":"Fill the whole edge","A cor vale para a barra desta página.":"The color applies to the bar on this page.","Cor da barra":"Bar color","Padrão":"Default","Cor fixa":"Solid color","Degradê":"Gradient","Arco-íris":"Rainbow","Primeira cor":"First color","Segunda cor":"Second color",
"Transparência":"Transparency","Fundo da barra":"Bar background","Cor dos botões e detalhes":"Color of buttons and details","O que aparece na barra nova.":"What shows on the new bar.","Mostrar":"Show","Desenho do botão Iniciar":"Start button icon","Quadrados":"Squares","Bolinhas":"Dots","Casa":"House","Estrela":"Star","Coração":"Heart","Raio":"Bolt","Relógio":"Clock","Segundos no relógio da barra":"Seconds on the clock","Relógio de 12 horas":"12-hour clock","Data":"Date","Marca de programa aberto":"Open app mark","Ponto":"Dot","Linha":"Line","Nenhuma":"None",
"Passe o mouse e clique na barra para ver.":"Hover and click the bar to see them.","Ícones":"Icons","Com o mouse em cima":"On hover","Nada":"Nothing","Cresce":"Grow","Onda":"Wave","Quanto crescem":"How much they grow","Ao clicar":"On click","Pular":"Jump","Pulsar":"Pulse","Girar":"Spin","Confete":"Confetti","Em volta da barra":"Around the bar","Sombra":"Shadow","Força":"Strength","Brilho":"Glow","Cor do brilho":"Glow color","Contorno da mesma cor":"Matching outline","A linha em volta da barra acompanha a cor do brilho.":"The line around the bar follows the glow color.","Cor de destaque":"Accent color","Na barra":"On the bar","Reflexo de luz":"Light sweep","Um brilho passa pela barra de tempos em tempos.":"A glow crosses the bar every few seconds.","Contorno arco-íris girando":"Spinning rainbow outline",
"Preso no topo da tela, com música, relógio, notas e sistema.":"Attached to the top of the screen, with music, clock, notes and system.","Usar o notch":"Use the notch","Desliga a ilha dinâmica, porque os dois ficam no mesmo lugar.":"Turns the dynamic island off, because they share the same spot.","Tamanho e cor":"Size and color","Largura":"Width","Altura":"Height","Fundo":"Background","Uma pílula solta no topo, que cresce sozinha para mostrar o que está acontecendo.":"A floating pill at the top that grows by itself to show what is going on.","Usar a ilha dinâmica":"Use the dynamic island","Desliga o notch, porque os dois ficam no mesmo lugar.":"Turns the notch off, because they share the same spot.","Distância do topo":"Distance from the top","Testar os avisos":"Try the alerts","Música":"Music","Volume":"Volume","Carregador":"Charger","Timer":"Timer",
"Aqui o programa muda a barra original do Windows. Um site não consegue mexer nela, então isto só funciona no programa.":"Here the app changes the original Windows taskbar. A website can't touch it, so this only works in the app.","No programa dá para mudar":"In the app you can change","Posição e tamanho dos ícones":"Icon position and size","Caixa de pesquisa":"Search box","Juntar janelas do mesmo programa":"Grouping windows of the same app","Tema claro ou escuro":"Light or dark theme","Ocultar automaticamente":"Auto-hide","Atalhos do teclado":"Keyboard shortcuts","No programa, funcionam em qualquer janela.":"In the app, they work from any window.","esconde ou mostra a barra":"hides or shows the bar","abre o notch ou a ilha":"opens the notch or the island","Iniciar junto com o Windows":"Start with Windows","No programa, uma chave aqui faz a barra aparecer sozinha ao ligar o computador.":"In the app, a switch here makes the bar show up by itself when the computer starts.","Voltar atrás":"Go back","Deixar a página como estava":"Reset this page"};
const t = s => { if (!ingles) return s; if (!(s in EN)) faltam.add(s); return EN[s] ?? s; };

const desenhos = {
  quadrados: '<g fill="currentColor" stroke="none"><rect x="3" y="3" width="8" height="8" rx="2"/><rect x="13" y="3" width="8" height="8" rx="2"/><rect x="3" y="13" width="8" height="8" rx="2"/><rect x="13" y="13" width="8" height="8" rx="2"/></g>',
  bolinhas: '<g fill="currentColor" stroke="none"><circle cx="7" cy="7" r="4"/><circle cx="17" cy="7" r="4"/><circle cx="7" cy="17" r="4"/><circle cx="17" cy="17" r="4"/></g>',
  casa: '<path fill="currentColor" d="M4 11l8-7 8 7v9h-5v-6H9v6H4z"/>',
  estrela: '<path fill="currentColor" d="M12 3l2.700 5.800 6.300.8-4.600 4.300 1.200 6.200L12 17l-5.600 3.100 1.200-6.200L3 9.600l6.300-.8z"/>',
  coracao: '<path fill="currentColor" d="M12 20C5 15 3 12 3 8.500A4.500 4.500 0 0112 7a4.500 4.500 0 019 1.500C21 12 19 15 12 20z"/>',
  raio: '<path fill="currentColor" d="M13 2L5 14h6l-1 8 9-13h-6z"/>'
};
const icones = { // menu do painel
  'Início': '<path d="M4 11l8-7 8 7v9h-5v-6H9v6H4z"/>', 'Tamanho e cantos': '<path d="M14 4h6v6M20 4L4 20M10 20H4v-6"/>', 'Posição': '<path d="M12 3v18M3 12h18M9 6l3-3 3 3M9 18l3 3 3-3M6 9l-3 3 3 3M18 9l3 3-3 3"/>',
  'Cores': '<path d="M12 3a9 9 0 100 18c2 0 2-1.500 1.300-2.500-.9-1.500 0-3 1.700-3h2.500A3.500 3.500 0 0021 12c0-5-4-9-9-9z"/><path d="M7.500 12h.01M9.500 7.800h.01M14.500 7.800h.01"/>', 'Itens da barra': '<path d="M4 6h.01M4 12h.01M4 18h.01M9 6h11M9 12h11M9 18h11"/>',
  'Efeitos': '<path d="M13 2L5 14h6l-1 8 9-13h-6z"/>', 'Notch': '<path d="M3 5h18v12H3zM8 21h8M9 5v3h6V5"/>', 'Ilha dinâmica': '<rect x="3" y="8" width="18" height="8" rx="4"/>', 'Barra do Windows': '<path d="M3 5h18v13H3zM3 14h18"/>',
  'Geral': '<circle cx="12" cy="12" r="3"/><path d="M12 3v3M12 18v3M3 12h3M18 12h3M5.600 5.600l2.100 2.100M16.300 16.300l2.100 2.100M18.400 5.600l-2.100 2.100M7.700 16.300l-2.100 2.100"/>',
  musica: '<path d="M9 18V5l11-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="17" cy="16" r="3"/>', volume: '<path d="M4 9v6h4l5 4V5L8 9zM16.500 9a4 4 0 010 6M19 6.500a8 8 0 010 11"/>', timer: '<circle cx="12" cy="13" r="8"/><path d="M12 9v4l2.500 2M9 2h6"/>'
};
const svg = d => `<svg class="i" viewBox="0 0 24 24" aria-hidden="true">${d}</svg>`;

// ---------- como a barra e a ilha estão ----------
const zero = () => ({
  ativa: true, estilo: 'Ilha', borda: 'baixo', tam: 44, canto: 70, margem: 10, espaco: 6, inteira: false, lugar: 50, icone: 56, fundo: 88,
  modo: 'padrao', cor: '#2563eb', cor2: '#db2777', destaque: '#7c3aed', fio: 1, fioCor: '', gira: false, zoom: 'icone', forca: 20, clique: 'pular', aura: 'nenhuma', auraForca: 50, auraCor: '', fioBrilho: false, luz: false,
  iniciar: 'quadrados', relogio: true, segundos: false, h12: ingles, data: true, marca: 'ponto',
  topo: 'ilha', iLarg: 230, iAlt: 30, iDist: 8, iFundo: 100, iCor: '#000000', nLarg: 230, nAlt: 30, nCanto: 55, nFundo: 100, nCor: '#000000'
});
let D = zero();
const limpo = { lugar: 50, fundo: 88, fio: 1, fioCor: '', gira: false, zoom: 'icone', forca: 20, clique: 'pular', aura: 'nenhuma', auraForca: 50, auraCor: '', fioBrilho: false, luz: false, marca: 'ponto' };
const estilos = [ // os mesmos do programa
  ['Ilha', 'baixo', 44, 70, 10, 6, false], ['Cápsula', 'baixo', 38, 100, 8, 2, false], ['Clássica', 'baixo', 40, 0, 0, 4, true], ['Lateral', 'esquerda', 44, 70, 10, 6, false], ['Topo', 'cima', 34, 55, 6, 4, true],
  ['Estilo Mac', 'baixo', 50, 60, 8, 4, false, { zoom: 'onda', forca: 45, fundo: 60, aura: 'sombra' }, '#94a3b8'],
  ['Neon', 'baixo', 44, 100, 16, 6, false, { aura: 'neon', auraForca: 80, auraCor: '#d946ef', fio: 2, fioBrilho: true, fundo: 95, clique: 'pulsar' }, '#d946ef'],
  ['Cristal', 'baixo', 44, 80, 12, 8, false, { fundo: 30, luz: true, aura: 'sombra', auraForca: 30 }, '#67e8f9'],
  ['Festa', 'baixo', 46, 100, 14, 6, false, { gira: true, fio: 3, clique: 'confete', zoom: 'onda' }, '#facc15'],
  ['Leve', 'baixo', 32, 50, 4, 10, false, { fundo: 0, fio: 0, marca: 'linha' }, '#a1a1aa']
];
const clara = c => { const n = parseInt(c.slice(1), 16); return 0.299 * (n >> 16) + 0.587 * (n >> 8 & 255) + 0.114 * (n & 255) > 150; };
const emPe = () => D.ativa && (D.borda === 'esquerda' || D.borda === 'direita');

function pintar() {
  // Desligada, mostra uma barra comum, como a do Windows
  const d = D.ativa ? D : { ...D, ...limpo, borda: 'baixo', tam: 40, canto: 0, margem: 0, espaco: 4, inteira: true, modo: 'padrao', fundo: 100, fio: 0, icone: 56, clique: 'nenhum', zoom: 'nada', marca: 'linha', iniciar: 'quadrados' };
  const pe = emPe(), v = (n, x) => dock.style.setProperty(n, x);
  const tela = raiz.clientWidth, estreita = tela < 560, vao = Math.min(d.espaco, pe ? 12 : estreita ? 4 : 30);
  // Em tela pequena a barra diminui para caber inteira
  const cabe = Math.min(((pe ? innerHeight : tela) - 2 * d.margem - 100 - 6 * vao) / 6, pe && estreita ? 40 : 80);
  const tam = Math.min(d.tam, cabe), grossa = tam + 10, borda = document.body.dataset.borda;
  document.body.dataset.borda = d.borda;
  raiz.style.setProperty('--cor', D.destaque);
  raiz.style.setProperty('--texto-cor', clara(D.destaque) ? '#17171c' : '#fff');
  raiz.style.setProperty('--guarda', grossa + d.margem * 2 + 'px');
  v('--tam', tam + 'px'); v('--icone', tam * d.icone / 100 + 'px'); v('--espaco', vao + 'px');
  v('--raio', grossa / 2 * d.canto / 100 + 'px'); v('--opac', d.fundo / 100);
  v('--pintura', { padrao: D.ativa ? '#1c1c26' : '#2b2b30', cor: d.cor, degrade: `linear-gradient(${pe ? 180 : 90}deg,${d.cor},${d.cor2})`, arcoiris: `linear-gradient(${pe ? 180 : 90}deg,#c93b45,#c77a14,#2f8f4b,#2273bd,#7a45d6)` }[d.modo]);
  const escuro = d.modo === 'cor' && clara(d.cor) && d.fundo > 50;
  v('--tinta', escuro ? '#17171c' : '#fff');
  v('--ini', d.modo === 'padrao' && !clara(D.destaque) ? `color-mix(in srgb,${D.destaque} 72%,#fff)` : d.modo === 'padrao' ? D.destaque : 'currentColor');
  v('--fio', d.fio + 'px'); v('--fio-cor', (d.fioBrilho && d.aura === 'neon' ? d.auraCor || D.destaque : d.fioCor) || '#ffffff38');
  const f = Math.min(d.auraForca, 100) / 100, mais = Math.max(d.auraForca - 100, 0) / 100, ac = d.auraCor || D.destaque;
  v('--aura', d.aura === 'neon' ? `drop-shadow(0 0 ${4 + 14 * f}px ${ac})` + (mais ? ` drop-shadow(0 0 7px color-mix(in srgb,${ac} ${mais * 100}%,transparent))` : '') : d.aura === 'sombra' ? `drop-shadow(0 ${3 + 6 * f}px ${6 + 16 * f}px rgb(0 0 0/${0.3 + 0.6 * f}))` + (mais ? ` drop-shadow(0 0 7px rgb(0 0 0/${mais}))` : '') : 'none');
  dock.className = 'dock ' + { ponto: 'ponto', linha: 'linha-m', nenhuma: 'nenhuma' }[d.marca] + (d.gira ? ' gira' : '') + (d.luz ? ' luz' : '');
  // Lugar: anda ao longo da borda e fica à distância pedida dela
  const s = dock.style, m = d.margem + 'px', p = d.lugar / 100;
  s.inset = 'auto'; s.width = s.height = 'auto'; s.transform = 'none';
  s[{ baixo: 'bottom', cima: 'top', esquerda: 'left', direita: 'right' }[d.borda]] = m;
  if (d.inteira) pe ? (s.top = s.bottom = m) : (s.left = s.right = m);
  else if (pe) { s.top = `calc(${m} + (100% - ${2 * d.margem}px)*${p})`; s.transform = `translateY(${-p * 100}%)`; }
  else { s.left = `calc(${m} + (100% - ${2 * d.margem}px)*${p})`; s.transform = `translateX(${-p * 100}%)`; }
  $('.ini svg').innerHTML = desenhos[d.iniciar];
  $('.hora').hidden = !d.relogio;
  if (borda && borda !== d.borda && !calmo.matches) dock.animate([{ opacity: 0 }, { opacity: 1 }], 260);
  relogio(); formato();
}

// ---------- ilha e notch ----------
let aberta = false, toca = false, pos = 38, aviso = null, fimAviso;
function formato() {
  const eIlha = D.topo === 'ilha', fina = D.ativa && D.borda === 'cima', v = (n, x) => ilha.style.setProperty(n, x);
  const alt = eIlha ? D.iAlt : D.nAlt, tela = raiz.clientWidth;
  let [l, a] = aberta ? [360, 150] : aviso ? aviso.tam : fina ? [130, 6] : [eIlha ? (toca ? D.iLarg : Math.max(96, D.iLarg * 0.48)) : D.nLarg, alt];
  if (tela < 480 && !aberta && !aviso) l = Math.min(l, 190);
  ilha.hidden = !D.topo;
  ilha.classList.toggle('notch', !eIlha); ilha.classList.toggle('tocando', toca);
  const r = Math.min(a / 2, eIlha ? 34 : D.nCanto * 0.4);
  v('--i-l', l + 'px'); v('--i-a', a + 'px'); v('--i-r', eIlha ? r + 'px' : `0 0 ${r}px ${r}px`);
  v('--i-topo', (!eIlha || (fina && !aberta && !aviso) ? 0 : D.iDist) + 'px');
  v('--i-fundo', `color-mix(in srgb,${eIlha ? D.iCor : D.nCor} ${eIlha ? D.iFundo : D.nFundo}%,transparent)`);
  $('.cheia').classList.toggle('vivo', aberta); $('.aviso-i').classList.toggle('vivo', !aberta && !!aviso); mini.classList.toggle('vivo', !aberta && !aviso);
  $('.mini span').style.opacity = fina ? 0 : 1;
  mini.setAttribute('aria-expanded', aberta);
  $('#tocar').setAttribute('aria-label', $('#tocar').dataset[toca ? 'pausar' : 'tocar']);
  $('#tocar path').setAttribute('d', toca ? 'M3 2h4v12H3zM9 2h4v12H9z' : 'M4 2l10 6-10 6z');
}
const abrir = sim => { if (aberta !== sim) { aberta = sim; if (sim) aviso = null; formato(); } };
let volume = 40;
function avisar(tipo) {
  if (!D.topo) { D.topo = 'ilha'; if (atual === 'Ilha dinâmica' || atual === 'Notch') mostrar(); }
  const c = $('.aviso-i'), x = c.dataset;
  if (tipo === 'musica') toca = true;
  if (tipo === 'volume') volume = volume >= 100 ? 20 : volume + 20;
  c.innerHTML = {
    musica: `<i class="capa"></i><div><b>${x.musica}</b><span>${x.artista}</span></div><i class="ondas"><i></i><i></i><i></i><i></i></i>`,
    volume: `${svg(icones.volume)}<div><i class="trilho"><i style="width:${volume}%"></i></i></div><b>${volume}%</b>`,
    carregador: `${svg(icones['Efeitos'])}<div><b>${x.carregando}</b></div><b>80%</b>`,
    timer: `${svg(icones.timer)}<div><b>${x.timer}</b></div>`
  }[tipo];
  aviso = { tam: { musica: [320, 60], volume: [250, 40], carregador: [240, 40], timer: [250, 52] }[tipo] };
  aberta = false; formato();
  clearTimeout(fimAviso); fimAviso = setTimeout(() => { aviso = null; formato(); }, tipo === 'musica' ? 3000 : 2400);
}
ilha.addEventListener('pointerenter', p => { if (p.pointerType === 'mouse') abrir(true); });
ilha.addEventListener('pointerleave', p => { if (p.pointerType === 'mouse') abrir(false); });
mini.onclick = () => { abrir(true); $('#tocar').focus({ preventScroll: true }); };
document.addEventListener('pointerdown', p => { if (!ilha.contains(p.target)) abrir(false); });
document.addEventListener('keydown', k => { if (k.key === 'Escape' && aberta) { const dentro = ilha.contains(document.activeElement); abrir(false); if (dentro) mini.focus(); } });
ilha.addEventListener('focusout', f => { if (f.relatedTarget && !ilha.contains(f.relatedTarget)) abrir(false); });
$('#tocar').onclick = () => { toca = !toca; formato(); };
for (const b of $$('[data-aviso]')) b.onclick = () => avisar(b.dataset.aviso);

function relogio() {
  const d = new Date(), l = ingles ? 'en-US' : 'pt-BR', h = { hour: '2-digit', minute: '2-digit', hour12: D.h12 };
  $('.mini span').textContent = d.toLocaleTimeString(l, h);
  $('.hora b').textContent = d.toLocaleTimeString(l, D.segundos ? { ...h, second: '2-digit' } : h);
  $('.hora span').textContent = D.data ? d.toLocaleDateString(l, { day: '2-digit', month: '2-digit' }) : '';
}
setInterval(() => { relogio(); if (toca) { pos = (pos + 0.5) % 100; $('.cheia .trilho i').style.width = pos + '%'; } }, 1000);

// ---------- efeitos ----------
const links = $$('.dock a');
dock.addEventListener('pointermove', m => {
  if (D.zoom === 'nada' || !D.ativa || calmo.matches || m.pointerType === 'touch') return;
  const pe = emPe(), alcance = D.zoom === 'onda' ? 2.1 : 0.55;
  for (const a of links) {
    const r = a.parentElement.getBoundingClientRect(), dist = Math.abs(pe ? m.clientY - r.top - r.height / 2 : m.clientX - r.left - r.width / 2) / r.width;
    a.style.transform = dist < alcance ? `scale(${1 + D.forca / 100 * (D.zoom === 'onda' ? Math.cos(dist / alcance * Math.PI / 2) : 1)})` : '';
  }
});
dock.addEventListener('pointerleave', () => { for (const a of links) a.style.transform = ''; });
dock.addEventListener('click', m => {
  const a = m.target.closest('a');
  if (!a || calmo.matches || !D.ativa) return;
  const quadros = { pular: [{}, { transform: 'translateY(-35%)' }, {}, { transform: 'translateY(-14%)' }, {}], pulsar: [{}, { transform: 'scale(1.35)' }, {}], girar: [{ transform: 'rotate(0)' }, { transform: 'rotate(360deg)' }] }[D.clique];
  if (quadros) $('svg', a).animate(quadros, { duration: 480, easing: 'ease-out' });
  if (D.clique !== 'confete') return;
  const r = a.getBoundingClientRect(), cores = ['#f0a020', '#e5484d', '#3fae5a', '#2f8fe0', '#ec6cb9', '#fff'];
  for (let i = 0; i < 26; i++) {
    const c = document.createElement('i');
    c.className = 'confete';
    c.style.cssText = `left:${r.left + r.width / 2}px;top:${r.top + r.height / 3}px;background:${cores[i % 6]}`;
    document.body.append(c);
    const x = (Math.random() - 0.5) * 240, y = (D.borda === 'cima' ? 0.3 : -1) * (60 + Math.random() * 130);
    c.animate([{ transform: 'none' }, { transform: `translate(${x}px,${y}px) rotate(200deg)`, offset: 0.45, easing: 'ease-in' }, { transform: `translate(${x * 1.3}px,${y + 200}px) rotate(520deg)`, opacity: 0 }],
      { duration: 1100 + Math.random() * 400, easing: 'ease-out' }).onfinish = () => c.remove();
  }
});

// ---------- painel ----------
const menu = $('.menu'), pagina = $('.pagina');
let atual = 'Início', alvo = pagina;
const criar = (tag, classe, texto) => { const e = document.createElement(tag); if (classe) e.className = classe; if (texto) e.textContent = texto; return e; };
const por = e => { alvo.append(e); return e; };
function mudou() { // a página pode abrir espaço para a barra: mantém o painel parado na tela
  const y = pagina.getBoundingClientRect().top;
  pintar();
  const dif = pagina.getBoundingClientRect().top - y;
  if (Math.abs(dif) > 1) scrollBy({ top: dif, behavior: 'instant' });
}
const refazer = () => { mudou(); mostrar(true); };
const cartao = titulo => { alvo = pagina; const c = por(criar('div', 'cartao')); if (titulo) c.append(criar('h3', '', t(titulo))); alvo = c; return c; };
const cabeca = (a, b) => { alvo = pagina; por(criar('h2', '', t(a))); if (b) por(criar('p', '', t(b))); };
const rotulo = s => { if (s) por(criar('div', 'rot', t(s))); };
const linha = nome => { const l = por(criar('div', 'linha')); if (nome) { l.setAttribute('role', 'group'); l.setAttribute('aria-label', t(nome)); } return l; };
function chave(nome, campo, sub, ao, valor = D[campo]) {
  const l = por(criar('label', 'chave')), s = criar('span', '', t(nome)), i = criar('input');
  if (sub) s.append(criar('small', '', t(sub)));
  i.type = 'checkbox'; i.setAttribute('role', 'switch'); i.checked = valor; i.id = 'c-' + nome;
  i.onchange = () => { ao ? ao(i.checked) : D[campo] = i.checked; refazer(); };
  l.append(s, i);
}
function regua(nome, campo, a, b, un) {
  const d = por(criar('div', 'regua')), l = criar('label', '', t(nome)), o = criar('output'), i = criar('input');
  i.type = 'range'; i.min = a; i.max = b; i.value = D[campo]; i.id = l.htmlFor = 'r-' + campo;
  const ver = () => { o.textContent = i.value + (un === '%' ? '%' : ' ' + un); i.style.setProperty('--p', (i.value - a) / (b - a) * 100 + '%'); };
  i.oninput = () => { D[campo] = +i.value; ver(); mudou(); };
  ver(); d.append(l, o, i);
}
function opcoes(nome, campo, lista) {
  rotulo(nome);
  const l = linha(nome || atual);
  for (const [n, v] of lista) {
    const b = criar('button', 'op', t(n));
    b.type = 'button'; b.id = `o-${campo}-${v}`; b.setAttribute('aria-pressed', D[campo] === v);
    b.onclick = () => { D[campo] = v; refazer(); };
    l.append(b);
  }
}
function cores(nome, campo, lista, vazio, ao) {
  rotulo(nome);
  const l = linha(nome || atual), usar = v => { D[campo] = v; ao?.(); };
  if (vazio) { const b = criar('button', 'op', t(vazio)); b.type = 'button'; b.id = 'v-' + campo; b.setAttribute('aria-pressed', !D[campo]); b.onclick = () => { D[campo] = ''; if (campo === 'fioCor') D.fioBrilho = false; refazer(); }; l.append(b); }
  for (const v of lista) {
    const b = criar('button', 'bola');
    b.type = 'button'; b.id = `b-${campo}-${v}`; b.style.setProperty('--c', v); b.setAttribute('aria-label', v); b.setAttribute('aria-pressed', D[campo] === v);
    b.onclick = () => { usar(v); refazer(); };
    l.append(b);
  }
  const m = criar('label', 'mais'), i = criar('input');
  i.type = 'color'; i.id = 'm-' + campo; i.value = D[campo] || D.destaque;
  i.oninput = () => { usar(i.value); mudou(); };
  i.onchange = () => mostrar(true);
  m.append(i, t('Mais cores')); l.append(m);
}
const paleta = ['#7c3aed', '#2563eb', '#0891b2', '#16a34a', '#eab308', '#ea580c', '#dc2626', '#db2777', '#ffffff', '#000000'];
const doTopo = ['#000000', '#18181e', '#1e1b4b', '#0c2a3f', '#0b3b24', '#431407', '#4a0d2b'];

const paginas = {
  'Início'() {
    cabeca('Início', 'Escolha um estilo pronto e depois ajuste do seu jeito.');
    cartao(); chave('Usar a barra nova', 'ativa', 'Fica no lugar da barra do Windows. Desligue para voltar à original.');
    cartao('Estilos da barra');
    const g = por(criar('div', 'estilos'));
    for (const [n, borda, tam, canto, margem, espaco, inteira, mais, cor] of estilos) {
      const b = criar('button'), tela = criar('span', 'tela'), i = criar('i'), pe = borda === 'esquerda', esp = tam / 5, m = margem / 2.5;
      b.type = 'button'; b.id = 'e-' + n; b.setAttribute('aria-pressed', D.ativa && D.estilo === n);
      if (cor) i.style.setProperty('--c', cor);
      i.style.borderRadius = tam / 10 * canto / 100 + 'px';
      i.style[pe ? 'width' : 'height'] = esp + 'px'; i.style[pe ? 'height' : 'width'] = inteira ? `calc(100% - ${2 * m}px)` : '64%';
      i.style[{ baixo: 'bottom', cima: 'top', esquerda: 'left' }[borda]] = m + 'px'; i.style[pe ? 'top' : 'left'] = inteira ? m + 'px' : '18%';
      tela.append(i); b.append(tela, t(n));
      b.onclick = () => { Object.assign(D, limpo, { ativa: true, estilo: n, borda, tam, canto, margem, espaco, inteira }, mais); refazer(); };
      g.append(b);
    }
    if (D.ativa) { cartao('Ajuste rápido'); regua('Arredondamento', 'canto', 0, 100, '%'); regua('Tamanho', 'tam', 24, 80, 'px'); regua('Fundo (0% fica transparente)', 'fundo', 0, 100, '%'); }
    cartao('Temas de cor');
    const l = linha('Temas de cor');
    for (const [n, modo, cor, fundo, destaque] of [['Original', 'padrao', null, 88, '#7c3aed'], ['Vidro', 'padrao', null, 45, '#0e7490'], ['Noite', 'cor', '#000000', 100, '#4f46e5'], ['Oceano', 'cor', '#0369a1', 90, '#0369a1'], ['Floresta', 'cor', '#166534', 90, '#15803d'], ['Pôr do sol', 'cor', '#ea580c', 90, '#c2410c'], ['Festa', 'arcoiris', null, 90, '#be185d']]) {
      const b = criar('button', 'op', t(n));
      b.type = 'button'; b.id = 't-' + n; b.style.background = destaque; b.style.color = '#fff';
      b.onclick = () => { Object.assign(D, { ativa: true, modo, fundo, destaque }, cor && { cor }); refazer(); };
      l.append(b);
    }
  },
  'Tamanho e cantos'() {
    cabeca('Tamanho e cantos', 'A barra muda na hora.');
    cartao('Tamanho'); regua('Tamanho da barra', 'tam', 24, 80, 'px'); regua('Tamanho dos ícones dentro dela', 'icone', 40, 100, '%'); regua('Espaço entre os ícones', 'espaco', 0, 30, 'px');
    cartao('Arredondamento'); regua('Cantos da barra', 'canto', 0, 100, '%');
    cartao('Contorno'); regua('Grossura', 'fio', 0, 6, 'px'); cores('Cor do contorno', 'fioCor', paleta, 'Suave', () => { D.fioBrilho = false; if (!D.fio) D.fio = 2; });
  },
  'Posição'() {
    cabeca('Posição', 'A página abre espaço para a barra, igual às janelas no Windows.');
    cartao('Lugar na tela');
    const l = linha(), m = criar('div', 'monitor');
    l.style.gap = '14px 24px';
    for (const [n, v] of [['Em cima', 'cima'], ['Embaixo', 'baixo'], ['Na esquerda', 'esquerda'], ['Na direita', 'direita']]) {
      const b = criar('button', v); b.type = 'button'; b.id = 'p-' + v; b.title = t(n); b.setAttribute('aria-label', t(n)); b.setAttribute('aria-pressed', D.borda === v);
      b.onclick = () => { D.borda = v; refazer(); }; m.append(b);
    }
    l.append(m, criar('span', '', t('Clique no lado da tela onde a barra deve ficar.')));
    regua('Deslocar ao longo da borda', 'lugar', 0, 100, '%'); regua('Distância da borda', 'margem', 0, 60, 'px'); chave('Ocupar a borda inteira', 'inteira');
  },
  'Cores'() {
    cabeca('Cores', 'A cor vale para a barra desta página.');
    cartao('Cor da barra'); opcoes(null, 'modo', [['Padrão', 'padrao'], ['Cor fixa', 'cor'], ['Degradê', 'degrade'], ['Arco-íris', 'arcoiris']]);
    const deg = D.modo === 'degrade';
    cores(deg ? 'Primeira cor' : 'Cor fixa', 'cor', paleta, null, () => { if (D.modo !== 'degrade') D.modo = 'cor'; });
    if (deg) cores('Segunda cor', 'cor2', paleta);
    cartao('Transparência'); regua('Fundo da barra', 'fundo', 0, 100, '%');
    cartao('Cor dos botões e detalhes'); cores(null, 'destaque', ['#7c3aed', '#4f46e5', '#2563eb', '#0e7490', '#15803d', '#c2410c', '#dc2626', '#be185d']);
  },
  'Itens da barra'() {
    cabeca('Itens da barra', 'O que aparece na barra nova.');
    cartao('Mostrar'); opcoes('Desenho do botão Iniciar', 'iniciar', [['Quadrados', 'quadrados'], ['Bolinhas', 'bolinhas'], ['Casa', 'casa'], ['Estrela', 'estrela'], ['Coração', 'coracao'], ['Raio', 'raio']]);
    chave('Relógio', 'relogio'); chave('Segundos no relógio da barra', 'segundos'); chave('Relógio de 12 horas', 'h12'); chave('Data', 'data');
    opcoes('Marca de programa aberto', 'marca', [['Ponto', 'ponto'], ['Linha', 'linha'], ['Nenhuma', 'nenhuma']]);
  },
  'Efeitos'() {
    cabeca('Efeitos', 'Passe o mouse e clique na barra para ver.');
    cartao('Ícones'); opcoes('Com o mouse em cima', 'zoom', [['Nada', 'nada'], ['Cresce', 'icone'], ['Onda', 'onda']]); regua('Quanto crescem', 'forca', 5, 100, '%');
    opcoes('Ao clicar', 'clique', [['Nada', 'nenhum'], ['Pular', 'pular'], ['Pulsar', 'pulsar'], ['Girar', 'girar'], ['Confete', 'confete']]);
    cartao('Em volta da barra'); opcoes(null, 'aura', [['Nada', 'nenhuma'], ['Sombra', 'sombra'], ['Brilho', 'neon']]);
    if (D.aura !== 'nenhuma') regua('Força', 'auraForca', 5, 200, '%');
    if (D.aura === 'neon') { cores('Cor do brilho', 'auraCor', paleta, 'Cor de destaque'); chave('Contorno da mesma cor', 'fioBrilho', 'A linha em volta da barra acompanha a cor do brilho.', v => { D.fioBrilho = v; if (v && !D.fio) D.fio = 2; }, D.fioBrilho && D.fio > 0); }
    cartao('Na barra'); chave('Reflexo de luz', 'luz', 'Um brilho passa pela barra de tempos em tempos.'); chave('Contorno arco-íris girando', 'gira');
  },
  'Notch'() {
    cabeca('Notch', 'Preso no topo da tela, com música, relógio, notas e sistema.');
    cartao(); chave('Usar o notch', 'topo', 'Desliga a ilha dinâmica, porque os dois ficam no mesmo lugar.', v => D.topo = v ? 'notch' : '', D.topo === 'notch');
    cartao('Tamanho e cor'); regua('Largura', 'nLarg', 150, 420, 'px'); regua('Altura', 'nAlt', 24, 56, 'px'); regua('Arredondamento', 'nCanto', 0, 100, '%'); regua('Fundo', 'nFundo', 30, 100, '%'); cores(null, 'nCor', doTopo);
  },
  'Ilha dinâmica'() {
    cabeca('Ilha dinâmica', 'Uma pílula solta no topo, que cresce sozinha para mostrar o que está acontecendo.');
    cartao(); chave('Usar a ilha dinâmica', 'topo', 'Desliga o notch, porque os dois ficam no mesmo lugar.', v => D.topo = v ? 'ilha' : '', D.topo === 'ilha');
    cartao('Testar os avisos');
    const l = linha('Testar os avisos');
    for (const [n, v] of [['Música', 'musica'], ['Volume', 'volume'], ['Carregador', 'carregador'], ['Timer', 'timer']]) { const b = criar('button', 'op', t(n)); b.type = 'button'; b.id = 'a-' + v; b.onclick = () => avisar(v); l.append(b); }
    cartao('Tamanho e cor'); regua('Largura', 'iLarg', 200, 420, 'px'); regua('Altura', 'iAlt', 24, 56, 'px'); regua('Distância do topo', 'iDist', 0, 40, 'px'); regua('Fundo', 'iFundo', 30, 100, '%'); cores(null, 'iCor', doTopo);
  },
  'Barra do Windows'() {
    cabeca('Barra do Windows', 'Aqui o programa muda a barra original do Windows. Um site não consegue mexer nela, então isto só funciona no programa.');
    cartao('No programa dá para mudar');
    for (const s of ['Posição e tamanho dos ícones', 'Caixa de pesquisa', 'Juntar janelas do mesmo programa', 'Tema claro ou escuro', 'Ocultar automaticamente']) por(criar('p', '', t(s))).style.padding = '5px 0';
  },
  'Geral'() {
    cabeca('Geral');
    cartao('Iniciar junto com o Windows'); por(criar('p', '', t('No programa, uma chave aqui faz a barra aparecer sozinha ao ligar o computador.')));
    cartao('Atalhos do teclado'); por(criar('p', '', t('No programa, funcionam em qualquer janela.')));
    for (const [k, s] of [['Ctrl+Alt+B', 'esconde ou mostra a barra'], ['Ctrl+Alt+N', 'abre o notch ou a ilha']]) { const p = por(criar('p')); p.style.paddingTop = '10px'; p.append(criar('kbd', '', k), ' ' + t(s)); }
    cartao('Voltar atrás'); const b = por(criar('button', 'op', t('Deixar a página como estava'))); b.type = 'button'; b.id = 'zerar'; b.onclick = () => { D = zero(); toca = false; refazer(); };
  }
};
function mostrar(mesma) {
  const foco = pagina.contains(document.activeElement) && document.activeElement.id, y = pagina.scrollTop;
  pagina.replaceChildren(); alvo = pagina; paginas[atual]();
  pagina.scrollTop = mesma ? y : 0;
  if (foco) document.getElementById(foco)?.focus({ preventScroll: true });
}
for (const n of Object.keys(paginas)) {
  const b = criar('button');
  b.type = 'button'; b.innerHTML = svg(icones[n]); b.append(t(n));
  if (n === atual) b.setAttribute('aria-current', 'page');
  b.onclick = () => { $('[aria-current]', menu).removeAttribute('aria-current'); b.setAttribute('aria-current', 'page'); atual = n; mostrar(); b.scrollIntoView({ block: 'nearest', inline: 'center' }); };
  menu.append(b);
}
addEventListener('resize', pintar);
mostrar(); pintar();
window.barisland = { D: () => D, faltam, estilos, paginas };
}
