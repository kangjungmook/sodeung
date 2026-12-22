import { dotnet } from './_framework/dotnet.js';
import * as V from './view.js';
import * as S from './sound.js';
import { TEXT } from './texts.js';
import { STEAM } from './config.js';

const $ = id => document.getElementById(id), el = (tag, cls = '', html = '') => { const e = document.createElement(tag); if (cls) e.className = cls; e.innerHTML = html; return e; };
const store = { get(k) { try { return localStorage.getItem('sodeung.' + k); } catch { return null; } }, set(k, v) { try { localStorage.setItem('sodeung.' + k, v); } catch { } } };
const LANGS = Object.keys(TEXT), MODES = ['Title', 'Play', 'Blackout', 'Dawn', 'Home', 'LightsOut', 'KeepOn'], UPS = ['HAND', 'BRUSH', 'REACH', 'DRONE', 'CHAIN', 'GOLD'], SKILLS = ['LIGHTNING', 'FEVER', 'EMP', 'SIREN'];
const touch = matchMedia('(pointer:coarse)').matches, calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
let lang = store.get('lang') || guess(), G, city, stars, st = {}, mode = '', paused = false, muted = store.get('mute') === '1', maxPeople = touch ? 2600 : 9000, wipe = false;

function guess() { const l = navigator.language || 'ko'; if (l.startsWith('zh')) return /TW|HK|MO|Hant/.test(l) ? 'zh_TW' : 'zh_CN'; return LANGS.find(k => k.split('_')[0] === l.slice(0, 2)) || 'en'; }
const tr = (k, ...a) => (TEXT[lang][k] ?? TEXT.ko[k] ?? k).replace(/\{(\d)\}/g, (_, i) => a[i]).replace(/\n/g, '<br>');
function num(v) { const u = tr('NUM_UNITS').split(','), step = u[0] === 'K' ? 1e3 : 1e4; if (Math.abs(v) < 1e5) return Math.floor(v + 1e-6).toLocaleString('en-US'); let i = -1; while (Math.abs(v) >= step && i < u.length - 1) { v /= step; i++; } return (v < 100 ? +v.toFixed(1) : Math.round(v).toLocaleString('en-US')) + u[i]; }
function effect(id, v) {
  const f = (x, d) => +x.toFixed(d);
  if (['Time', 'Fever', 'Overtime'].includes(id)) return tr('SECONDS', f(v, 2)); if (['Chain', 'Gold', 'Siren', 'Fuse', 'Echo'].includes(id)) return f(v * 100, 1) + '%'; if (['Cheap', 'Cooldown', 'Dark'].includes(id)) return '-' + f((1 - v) * 100, 1) + '%';
  if (id === 'Start') return num(v); if (['Brush', 'Reach', 'Emp'].includes(id)) return f(v, 1); if (['Drone', 'Lightning'].includes(id)) return f(v, 0); return '×' + (v < 100 ? f(v, 2) : num(v));
}
const station = i => i < 10 ? tr('S' + (i + 1)) : tr('S_ENDLESS', i - 9);
const button = (label, main, act) => { const b = el('button', main ? 'main' : '', label); b.onclick = () => { S.wake(); act(b); }; return b; };
function route(stage) { const r = el('div', 'route', `<div class="line"><u style="width:calc((100% - 16px)*${Math.min(stage, 9) / 9})"></u>${Array.from({ length: 10 }, (_, i) => `<i class="${i === stage ? 'now' : i < stage ? 'done' : ''}"></i>`).join('')}</div><p>${station(stage)}</p>`); return r; }
function journal() {
  const rows = [0, 1, 2, 3].map(i => G.JournalAt(i)), names = ['R_OFF', 'R_TRIPS', 'R_COMBO', 'R_NIGHTS'];
  return el('div', 'log', `<h3>${tr('JOURNAL', Math.round(rows[0][4] * 100))}</h3>` + rows.map((r, i) => `<span>${tr(names[i])}</span><span>${num(r[0])}${r[2] ? ' / ' + num(r[2]) : ''}</span><i>${Array.from({ length: r[3] }, (_, k) => `<u class="${k < r[1] ? 'on' : ''}"></u>`).join('')}</i>`).join(''));
}
function picker(done) { const p = el('div', 'lang'), go = d => { lang = LANGS[(LANGS.indexOf(lang) + d + LANGS.length) % LANGS.length]; store.set('lang', lang); document.documentElement.lang = lang.replace('_', '-'); done(); }; const a = button('‹', false, () => go(-1)), b = button('›', false, () => go(1)); a.ariaLabel = b.ariaLabel = tr('LANGUAGE'); p.append(a, el('span', '', tr('LANG_NAME')), b); return p; }

// ---------- 상태 ----------
function read() {
  const s = G.State(); st = { mode: MODES[s[0]], age: s[1], now: s[2], lit: s[3], goal: s[4], total: s[5], power: s[6], meter: s[7], combo: s[8], pay: s[9], time: s[10], length: s[11], fever: s[12], phone: s[13], stage: s[14], nights: s[15], bank: s[16], off: s[17], trips: s[18], best: s[19], won: s[20], cleared: s[21], people: s[22], emp: s[24], brush: s[25] };
}
function open(save, start) { G.Open(save || '', maxPeople, 1 + Math.random() * 6e4 | 0); city = JSON.parse(G.Info()); read(); mode = ''; $('sky').hidden = true; if (start) { G.Start(); read(); } changed(); }
const save = () => store.set('save', G.Save());
function begin() { S.bell(); if (st.cleared) { const p = G.Save(); store.set('save', p); open(p, true); } else { G.Start(); read(); changed(); } }

function changed() {
  if (mode === st.mode) return; mode = st.mode; $('title').hidden = $('glow').hidden = mode !== 'Title'; $('play').hidden = mode !== 'Play'; $('end').hidden = true; $('sky').hidden = true;
  if (mode === 'Title') title(); if (mode === 'Play') labels(); if (mode === 'Dawn') sky(true); if (mode === 'Dawn' || mode === 'Home') save(); if (mode === 'Dawn' || mode === 'Blackout') { S.bell(); navigator.vibrate?.(mode === 'Blackout' ? 120 : 0); }
}

// ---------- 시작 화면 ----------
function title() {
  const t = $('title'), again = st.nights > 0; t.replaceChildren(); wipe = false;
  t.append(el('div', 'lamp', '<i></i><b></b><s></s>'), picker(title), el('h1', '', tr('TITLE')));
  const go = el('div', 'box go', `<p>${tr('INTRO')}</p>`); go.append(button(again ? tr('CONTINUE', st.nights + 1) : tr('START'), true, begin));
  if (again) { const row = el('div', 'row'); row.append(button(tr('OPEN_SKY'), false, () => { G.OpenSky(); read(); mode = 'Dawn'; t.hidden = $('glow').hidden = true; sky(false); }), button(`<small>${tr('RESTART')}</small>`, false, b => { if (wipe) { store.set('save', ''); open('', false); } else { wipe = true; b.innerHTML = `<small>${tr('RESTART_SURE')}</small>`; } })); go.append(row); }
  if (STEAM) go.append(button('Steam', false, () => window.open(STEAM, '_blank')));
  const r = route(st.stage); r.classList.add('box'); t.append(go, r); if (again) { const j = journal(), b = el('div', 'box journal'); b.append(j); t.append(b); }
  t.querySelector('h1').style.fontSize = ''; const h = t.querySelector('h1'), max = Math.min(innerWidth - 32, 480); if (h.scrollWidth > max) h.style.fontSize = parseFloat(getComputedStyle(h).fontSize) * max / h.scrollWidth + 'px';
}

// ---------- 밤 화면 ----------
const ICON = { LIGHTNING: '<path d="M27 3 8 26h11l-4 17 20-24H23z"/>', FEVER: '<path d="M8 22 23 9l15 13M8 33l15-13 15 13M8 43l15-13 15 13" fill="none" stroke-width="5"/>', EMP: '<circle cx="23" cy="23" r="5"/><circle cx="23" cy="23" r="12" fill="none" stroke-width="4"/><circle cx="23" cy="23" r="20" fill="none" stroke-width="4"/>', SIREN: '<path d="M4 17h9l13-10v32L13 29H4z"/><path d="M32 15q6 8 0 16M38 10q10 13 0 26" fill="none" stroke-width="4"/>' };
const shop = UPS.map((k, i) => { const b = el('button'); b.addEventListener('pointerdown', e => { e.stopPropagation(); if (G.Buy(i)) S.click(); hud(true); }); return b; }), skill = SKILLS.map((k, i) => { const b = el('button', '', `<s></s><svg viewBox="0 0 46 46">${ICON[k]}</svg>${touch ? '' : `<kbd>${'QWER'[i]}</kbd>`}`); b.addEventListener('pointerdown', e => { e.stopPropagation(); cast(i); }); return b; });
$('shop').lastElementChild.append(...shop); $('skills').append(...skill); $('count').lastElementChild.innerHTML = '<u></u>'.repeat(touch ? 24 : 32);
$('turn').innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3"><path d="M5 8a8 8 0 1 1-1 6M5 2v6h6"/></svg>'; $('pause').innerHTML = '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M6 4h4v16H6zM14 4h4v16h-4z"/></svg>';
$('turn').onclick = () => V.cam.yawTo += Math.PI / 2; $('pause').onclick = () => pause(true);
let shown = 0, uiAt = 0; const cells = [...$('count').lastElementChild.children];
function labels() { shown = st.lit; $('count').children[1].innerHTML = tr('REMAIN'); $('clock').lastElementChild.innerHTML = tr('NIGHT_AT', st.nights, station(st.stage)); $('shop').firstElementChild.firstElementChild.innerHTML = tr('POWER'); $('turn').ariaLabel = tr('TURN'); $('pause').ariaLabel = tr('PAUSE'); skill.forEach((b, i) => b.ariaLabel = tr('SK_' + SKILLS[i])); hud(true); }
function hud(force) {
  if (!force && performance.now() - uiAt < 66) return; uiAt = performance.now(); shown = Math.abs(shown - st.lit) < 4 ? st.lit : shown + (st.lit - shown) * .45;
  $('count').firstElementChild.textContent = Math.max(0, Math.round(shown) - st.goal).toLocaleString('en-US'); const left = Math.ceil(Math.max(0, st.lit - st.goal) / (st.total - st.goal) * cells.length); cells.forEach((c, i) => c.className = i * 13 % cells.length < left ? '' : 'off');
  const c = $('clock'); c.firstElementChild.textContent = st.time < 10 ? st.time.toFixed(1) : Math.ceil(st.time); c.classList.toggle('hurry', st.time < 8); c.children[1].firstElementChild.style.width = Math.min(100, st.time / st.length * 100) + '%';
  const k = $('combo'); k.textContent = st.combo < 30 ? '' : `${tr('COMBO', num(st.combo))} ×${st.pay.toFixed(1)}`; k.style.transform = `scale(${1 + Math.min(.35, st.combo / 6000)})`; $('shop').querySelector('header b').textContent = num(st.power);
  shop.forEach((b, i) => { const [lv, cost, open, max] = G.ShopAt(i), can = open && !max && st.power >= cost, key = `${lv}|${cost}|${open}|${max}|${can}|${lang}`; if (b.key === key) return; b.key = key; b.className = !open ? 'lock' : can ? 'can' : ''; b.innerHTML = open ? `<b>${tr('UP_' + UPS[i])}</b>${max ? 'MAX' : '<svg class="bolt" viewBox="0 0 12 16"><path d="M8 0 1 9h4l-1 7 7-9H7z"/></svg>' + num(cost)}<em>${lv || ''}</em>` : tr('LOCKED'); });
  skill.forEach((b, i) => { const [open, fill] = G.SkillAt(i); b.hidden = !open; b.className = fill >= 1 ? 'ready' : ''; b.firstElementChild.style.height = Math.min(1, fill) * 100 + '%'; });
}
let hintT; function hint(k, n) { const h = $('hint'); h.innerHTML = tr(k, n); h.classList.add('on'); clearTimeout(hintT); hintT = setTimeout(() => h.classList.remove('on'), k === 'HINT_SWEEP' ? 9000 : 4200); }
function cast(i) { const [o, d] = V.ray(...aim), k = (6 - o[1]) / d[1]; if (!G.Use(i, o[0] + d[0] * k, o[2] + d[2] * k)) return; if (i === 1) burst(innerWidth / 2, innerHeight * .42, tr('SK_FEVER') + '!'); if (i === 3) for (let j = 0; j < 3; j++) rings.push({ at: [0, 4, 0], r: 90 + j * 60, t: 0 }); hud(true); }

// ---------- 만화 효과 (말풍선, 번개, 고리, 과부하 퓨즈) ----------
const fx = $('fx').getContext('2d'), pops = [], bolts = [], rings = []; let bubble = null; const INK = '#15161b', PAPER = '#faf8f4', LAMP = '#ffc93c';
function pop(p, text) { if (pops.length > 7) return; const [x, y] = V.project(p); pops.push({ x: Math.min(innerWidth - 50, Math.max(50, x)), y: Math.max(150, y), text, t: 0 }); }
function burst(x, y, text) { bubble = { x, y, text, t: 0, spike: Array.from({ length: 28 }, (_, i) => (i % 2 ? 1.1 : 1.42) + Math.random() * .14) }; }
function effects(dt) {
  const w = innerWidth, h = innerHeight; fx.clearRect(0, 0, w, h); fx.lineJoin = 'round'; fx.textAlign = 'center'; fx.textBaseline = 'middle';
  for (const list of [pops, bolts, rings]) for (let i = list.length - 1; i >= 0; i--) if ((list[i].t += dt) > (list === pops ? 1 : list === bolts ? .5 : .9)) list.splice(i, 1);
  for (const r of rings) { const a = r.t / .9, q = r.r * (1 - (1 - a) ** 2); fx.beginPath(); for (let i = 0; i <= 48; i++) { const [x, y] = V.project([r.at[0] + Math.cos(i / 48 * 6.2832) * q, r.at[1], r.at[2] + Math.sin(i / 48 * 6.2832) * q]); i ? fx.lineTo(x, y) : fx.moveTo(x, y); } fx.strokeStyle = INK; fx.lineWidth = 18 * (1 - a) + 1; fx.stroke(); fx.strokeStyle = LAMP; fx.lineWidth = 10 * (1 - a); fx.stroke(); }
  for (const b of bolts) { const n = Math.max(2, Math.min(b.p.length, b.t / .16 * b.p.length | 0)), k = Math.max(0, Math.min(1, (.5 - b.t) / .3)); fx.beginPath(); b.p.slice(0, n).forEach((q, i) => i ? fx.lineTo(...q) : fx.moveTo(...q)); for (const [c, l] of [[INK, 16], [LAMP, 9], [PAPER, 3]]) { fx.strokeStyle = c; fx.lineWidth = l * k + .1; fx.stroke(); } }
  fx.font = '700 17px ' + css('--text'); for (const p of pops) { fx.globalAlpha = Math.min(1, (1 - p.t) * 5); fx.lineWidth = 6; fx.strokeStyle = PAPER; fx.fillStyle = INK; fx.strokeText(p.text, p.x, p.y - p.t * 26); fx.fillText(p.text, p.x, p.y - p.t * 26); } fx.globalAlpha = 1;
  if (bubble) {
    const b = bubble; if ((b.t += dt) > 1.25) bubble = null; const fs = w < 700 ? 34 : 54; fx.font = `${fs}px ` + css('--big'); const hw = fx.measureText(b.text).width / 2, hh = fs * .5, z = calm ? 1 : Math.min(1, .5 + b.t * 4) * (1 + .12 * Math.max(0, 1 - Math.abs(b.t - .15) * 12)), ex = hw * 1.5 + 20, ey = hh * 1.8 + hw * .15;
    const x = Math.min(w - ex, Math.max(ex, b.x)), y = Math.min(h - ey - (w < 900 ? 250 : 130), Math.max(ey + 150, b.y)); fx.save(); fx.translate(x, y); fx.rotate(-.08); fx.scale(z, z); fx.globalAlpha = Math.min(1, (1.25 - b.t) * 7);
    const ring = (g, ox = 0, oy = 0) => { fx.beginPath(); b.spike.forEach((s, i) => { const a = i / 28 * 6.2832, c = Math.cos(a), q = Math.sin(a); fx.lineTo(c * (s * (hw * 1.04 + 4) + g) + ox, q * (s * (hh * 1.25 + hw * .1) + g) + oy); }); fx.closePath(); fx.fill(); }; fx.fillStyle = INK; ring(11, 5, 6); ring(10); fx.fillStyle = LAMP; ring(6); fx.fillStyle = INK; fx.fillText(b.text, 0, 0); fx.restore();
  }
  if (st.mode === 'Play' && st.meter > .01 && inside) { for (let i = 0; i < 12; i++) { const a = i / 12 * 6.2832 - 1.5708, on = Math.max(0, Math.min(1, st.meter * 12 - i)), l = 7 + 6 * on, R = touch ? 46 : 28, c = Math.cos(a), s = Math.sin(a); for (const [col, lw, e] of [[INK, 8, 1], [on > 0 ? LAMP : PAPER, 4.5, 0]]) { fx.beginPath(); fx.moveTo(aim[0] + c * (R - e), aim[1] + s * (R - e)); fx.lineTo(aim[0] + c * (R + l + e), aim[1] + s * (R + l + e)); fx.strokeStyle = col; fx.lineWidth = lw; fx.stroke(); } } }
}
const cssv = {}; const css = k => cssv[lang + k] ??= getComputedStyle(document.documentElement).getPropertyValue(k);
function events(text) {
  if (!text) return;
  for (const l of text.split('\n')) {
    if (!l) continue; const [k, x, y, z, n, t] = l.split('|'), p = [+x, +y, +z], a = +n;
    switch (k) {
      case 'Tick': S.tick(); break; case 'SoftTick': S.tick(true); break; case 'Boom': S.boom(Math.min(1, .55 + a / 500)); V.cam.shake = Math.min(1, V.cam.shake + .6); if (a > 60) navigator.vibrate?.(30); break; case 'SmallBoom': S.boom(.3); V.cam.shake = Math.min(1, V.cam.shake + .2); break;
      case 'Trip': pop(p, '+' + num(a)); break; case 'Gold': pop(p, '+' + num(a)); S.coin(); break; case 'Surge': burst(...V.project(p), tr('SURGE', num(a))); break; case 'Hint': hint(t, a); break; case 'Revive': pop(p, tr('REVIVE')); break;
      case 'Bolt': { const path = G.Bolt().split('|').map(q => V.project(q.split(',').map(Number))), out = [[path[0][0] + 40, -20]]; for (const to of path) { const f = out[out.length - 1], dx = to[0] - f[0], dy = to[1] - f[1], L = Math.hypot(dx, dy) || 1; for (let i = 1; i < 6; i++) { const j = (Math.random() - .5) * 32; out.push([f[0] + dx * i / 6 - dy / L * j, f[1] + dy * i / 6 + dx / L * j]); } out.push(to); } bolts.push({ p: out, t: 0 }); S.zap(); break; }
      case 'Emp': rings.push({ at: [p[0], 4, p[2]], r: st.emp * 1.4, t: 0 }); S.zap(); break; case 'Siren': case 'Fever': S.rise(); break;
    }
  }
}

// ---------- 새벽: 별자리 ----------
let pick = 0, stay = null;
function sky(settled) {
  const k = $('sky'); k.replaceChildren(); k.hidden = false; const stage = st.stage + (settled && st.cleared ? 1 : 0), head = el('header'), a = el('div', '', `<h2>${settled ? st.cleared ? tr('DAWN_CLEAR', station(st.stage)) : tr('DAWN') : tr('OPEN_SKY')}</h2>`);
  if (settled) { if (st.cleared && st.stage < 9) a.append(el('p', 'left', tr('DAWN_LEFT'))); a.append(el('div', 'sum', `<span>${tr('R_OFF')}</span><span>${tr('R_TRIPS')}</span><span>${tr('R_COMBO')}</span><span class="st">${tr('R_STARS')}</span><b>${num(st.off)}</b><b>${num(st.trips)}</b><b>${num(st.best)}</b><b class="st">+${num(st.won)}</b>`)); }
  const bank = el('div', 'bank'); head.append(a, bank);
  const map = el('div'), field = el('div'), cv = el('canvas'), foot = el('footer'), info = el('div', 'info'); map.id = 'map'; field.append(cv); map.append(field); k.append(head, map, foot);
  const xs = stars.map(s => s[2]), ys = stars.map(s => s[3]), x0 = Math.min(...xs), y0 = Math.min(...ys), w = Math.max(map.clientWidth, 1180), h = Math.max(map.clientHeight - 4, 560), kx = (w - 150) / (Math.max(...xs) - x0), ky = (h - 150) / (Math.max(...ys) - y0), at = stars.map(s => [75 + (s[2] - x0) * kx, 45 + (s[3] - y0) * ky]); field.style.width = w + 'px'; field.style.height = h + 'px';
  const nodes = stars.map((s, i) => { const b = el('button', 'star'); b.style.left = at[i][0] + 'px'; b.style.top = at[i][1] + 'px'; b.onclick = e => { S.wake(); const same = pick === i; pick = i; if (e.pointerType !== 'touch' || same) buy(); else paint(); }; if (!touch) b.onmouseenter = () => { pick = i; describe(); }; field.append(b); return b; });
  function buy() { if (G.Light(pick)) { S.star(G.StarAt(pick)[0]); navigator.vibrate?.(15); read(); save(); paint(); const n = nodes[pick]; n.classList.remove('pop'); void n.offsetWidth; n.classList.add('pop'); } else paint(); }
  const shape = (r, q) => Array.from({ length: 10 }, (_, i) => { const a = i / 10 * 6.2832 - 1.5708, d = i % 2 ? r * q : r; return `${26 + Math.cos(a) * d},${26 + Math.sin(a) * d}`; }).join(' ');
  function describe() { const [lv, cost, v, next, see] = G.StarAt(pick), id = stars[pick][0], max = lv >= stars[pick][4]; if (!see) return; info.replaceChildren(el('p', '', `${tr('ST_' + id.toUpperCase())}<br><span>${max ? effect(id, v) : tr('STAR_NEXT', effect(id, v), effect(id, next))}</span>`)); if (!max) { const b = button('★ ' + num(cost), true, buy); b.disabled = st.bank < cost; info.append(b); } }
  function paint() {
    bank.textContent = '★ ' + num(st.bank); const data = stars.map((_, i) => G.StarAt(i)), r = Math.min(2, devicePixelRatio); cv.width = w * r; cv.height = h * r; cv.style.cssText = `width:${w}px;height:${h}px`; const c = cv.getContext('2d'); c.scale(r, r); let seed = 7; const rnd = () => (seed = seed * 16807 % 2147483647) / 2147483647, dust = Math.min(900, Math.max(14, Math.sqrt(G.JournalAt(0)[0]) * 1.6 | 0));
    for (let i = 0; i < dust; i++) { c.globalAlpha = i % 3 ? .3 : .6; c.fillStyle = PAPER; c.beginPath(); c.arc(rnd() * w, rnd() * h, .6 + rnd() * 1.2, 0, 7); c.fill(); } c.globalAlpha = 1;
    stars.forEach((s, i) => {
      const [lv, cost, , , see] = data[i], par = s[1], show = see || par >= 0 && data[par][4], n = nodes[i], max = lv >= s[4], can = see && !max && st.bank >= cost; n.hidden = !show; n.disabled = !see; if (!show) return;
      if (par >= 0) { const A = at[par], B = at[i], L = Math.hypot(B[0] - A[0], B[1] - A[1]), q = 28 / L; c.beginPath(); c.moveTo(A[0] + (B[0] - A[0]) * q, A[1] + (B[1] - A[1]) * q); c.lineTo(B[0] - (B[0] - A[0]) * q, B[1] - (B[1] - A[1]) * q); c.setLineDash(see ? [] : [6, 6]); c.strokeStyle = lv ? LAMP : PAPER; c.globalAlpha = see ? 1 : .35; c.lineWidth = lv ? 3.5 : 2; c.stroke(); c.globalAlpha = 1; }
      n.className = `star${can ? ' can' : ''}${pick === i ? ' pick' : ''}`; n.innerHTML = see ? `<svg viewBox="0 0 52 52"><polygon points="${shape(25, .54)}" fill="${lv || can ? LAMP : PAPER}"/>${lv ? `<text x="26" y="${max ? 31 : 33}" text-anchor="middle" font-size="${max ? 11 : 17}" fill="${INK}">${max ? 'MAX' : lv}</text>` : `<polygon points="${shape(17, .5)}" fill="${INK}"/>`}</svg>${tr('ST_' + s[0].toUpperCase())}${max ? '' : `<small>★ ${num(cost)}</small>`}` : `<svg viewBox="0 0 52 52"><circle cx="26" cy="26" r="7" fill="none" stroke="${PAPER}" stroke-width="2" opacity=".5"/></svg>`;
    }); describe();
  }
  info.append(el('p', '', tr('STAR_PICK'))); const line = route(stage), go = button(settled && st.cleared ? tr('NEXT_AREA', station(stage)) : settled ? tr('NEXT') : tr('CONTINUE', st.nights + 1), true, begin); foot.append(info, go); if (innerHeight > 700) foot.prepend(line); if (innerWidth >= 900) { line.remove(); a.append(line); line.style.marginTop = '12px'; line.style.width = '420px'; }
  paint(); info.replaceChildren(el('p', '', settled && st.nights < 3 ? tr('DAWN_SUB') : tr('STAR_PICK'))); if (stay) map.scrollTo(...stay); else map.scrollTo(at[0][0] - map.clientWidth / 2, at[0][1] - map.clientHeight / 2); map.onscroll = () => stay = [map.scrollLeft, map.scrollTop]; k.redraw = () => sky(settled);
  let drag = null; map.onpointerdown = e => { if (e.pointerType === 'mouse') drag = [e.clientX + map.scrollLeft, e.clientY + map.scrollTop]; }; map.onpointermove = e => { if (drag && e.buttons) map.scrollTo(drag[0] - e.clientX, drag[1] - e.clientY); else drag = null; };
}

// ---------- 엔딩, 멈춤 ----------
function ending() {
  const e = $('end'); if (!e.hidden) return; const card = (k, ...b) => { e.innerHTML = tr(k); const d = el('div'); d.append(...b); e.append(d); e.hidden = false; }, away = button(tr('OPEN_SKY'), true, () => { G.Leave(); read(); changed(); });
  if (st.mode === 'Home' && st.age > 5.2) card('END_HOME', button(tr('END_OFF'), true, () => G.Choose(true)), button(tr('END_KEEP'), false, () => G.Choose(false))); if (st.mode === 'LightsOut' && st.age > 5.6) card('END_PHONE', away); if (st.mode === 'KeepOn' && st.age > 2.6) card('END_STAY', away);
}
function pause(on) {
  if (on && st.mode !== 'Play') return; paused = on; $('menu').hidden = !on; S.hush(on); if (!on) return; const b = el('div', 'box', `<h2>${tr('PAUSED')}</h2>`), snd = () => `${tr('VOLUME')} ${muted ? '—' : '●'}`;
  b.append(journal(), button(snd(), false, x => { muted = !muted; store.set('mute', muted ? '1' : '0'); S.mute(muted); x.innerHTML = snd(); }), picker(() => { labels(); pause(true); }), button(tr('RESUME'), true, () => pause(false))); $('menu').replaceChildren(b);
}

// ---------- 입력: 손가락마다 지나간 길을 촘촘히 훑는다 ----------
const fingers = new Map(); let aim = [innerWidth / 2, innerHeight / 2], inside = false, floor = null; const cv = $('view');
function sweep(id, x, y) {
  const from = fingers.get(id) || [x, y]; fingers.set(id, [x, y]); aim = [x, y]; if (st.mode !== 'Play' || paused) return; const n = Math.max(1, Math.min(24, Math.ceil(Math.hypot(x - from[0], y - from[1]) / 10)));
  for (let i = 1; i <= n; i++) { const [o, d] = V.ray(from[0] + (x - from[0]) * i / n, from[1] + (y - from[1]) * i / n); if (G.Sweep(...o, ...d)) { G.Stir(0, 0, 0, 0, 0); floor = null; continue; } const k = (.3 - o[1]) / d[1], h = [o[0] + d[0] * k, o[2] + d[2] * k]; G.Stir(h[0], h[1], floor ? (h[0] - floor[0]) * 18 : 0, floor ? (h[1] - floor[1]) * 18 : 0, 4 + st.brush * .5); floor = h; }
}
function lean(x, y) { if (touch) { const e = (v, m) => { const p = v / m; return p < .16 ? -((.16 - p) / .16) : p > .84 ? (p - .84) / .16 : 0; }; V.cam.lean = [e(x, innerWidth), y > innerHeight - 240 ? 0 : e(y, innerHeight - 240) * .7]; } else { const f = v => Math.sign(v) * v * v; if (x < innerWidth - 280) V.cam.lean = [f(x / innerWidth * 2 - 1), f(y / innerHeight * 2 - 1)]; } }
cv.addEventListener('pointerdown', e => { S.wake(); inside = true; if (e.pointerType !== 'mouse') fingers.delete(e.pointerId); sweep(e.pointerId, e.clientX, e.clientY); if (e.button === 2) V.cam.yawTo += Math.PI / 2; });
cv.addEventListener('pointermove', e => { inside = true; for (const p of e.getCoalescedEvents?.().slice(0, -1) || []) sweep(e.pointerId, p.clientX, p.clientY); sweep(e.pointerId, e.clientX, e.clientY); });
const gone = e => { fingers.delete(e.pointerId); if (!fingers.size) { inside = false; floor = null; V.cam.lean = touch ? [0, 0] : V.cam.lean; G?.Stir(0, 0, 0, 0, 0); } }; for (const n of ['pointerup', 'pointercancel', 'pointerleave']) cv.addEventListener(n, e => { if (n !== 'pointerup' || e.pointerType !== 'mouse') gone(e); });
addEventListener('contextmenu', e => e.preventDefault()); cv.addEventListener('wheel', e => { V.cam.zoom = Math.min(1.35, Math.max(.35, V.cam.zoom * (e.deltaY > 0 ? 1.1 : .9))); }, { passive: true }); for (const n of ['touchmove', 'gesturestart']) document.addEventListener(n, e => { if (e.target === cv) e.preventDefault(); }, { passive: false });
addEventListener('keydown', e => { if (e.repeat || !G) return; const i = ['KeyQ', 'KeyW', 'KeyE', 'KeyR'].indexOf(e.code), d = /^Digit([1-6])$/.exec(e.code); if (e.code === 'Escape') pause(!paused); else if (paused || st.mode !== 'Play') return; else if (i >= 0) cast(i); else if (d) { if (G.Buy(d[1] - 1)) S.click(); } else if (e.code === 'KeyA' || e.code === 'KeyD') V.cam.yawTo += e.code === 'KeyD' ? Math.PI / 2 : -Math.PI / 2; });
document.addEventListener('visibilitychange', () => { if (document.hidden) { if (st.mode === 'Play') pause(true); else S.hush(true); } else if (!paused) S.hush(false); });

// ---------- 매 프레임. 느린 기기에서는 해상도를 낮춘다 ----------
let prev = 0, ratio = Math.min(devicePixelRatio || 1, 2), slow = 0, frames = 0, halt = false;
function size() { V.resize(ratio); const c = $('fx'), r = Math.min(devicePixelRatio || 1, 2); c.width = innerWidth * r; c.height = innerHeight * r; fx.setTransform(r, 0, 0, r, 0, 0); if (st.mode === 'Title') title(); else if (st.mode === 'Dawn') $('sky').redraw?.(); }
function tickFrame(dt, dry) {
  if (inside) lean(...aim); events(G.Step(dt)); read(); if (mode !== st.mode) changed(); if (st.mode === 'Play') hud(); else ending();
  if (st.mode === 'Dawn') { effects(dt); return; } if (touch && st.mode === 'Play') for (const [id, p] of fingers) sweep(id, ...p); V.rig(st, city, dt); if (dry) return; V.draw(); effects(dt);
}
function loop(now) {
  requestAnimationFrame(loop); const raw = (now - prev) / 1000; prev = now; if (paused || halt || document.hidden) return; S.mood(st); tickFrame(Math.min(.04, Math.max(.001, raw)));
  if (++frames > 60 && raw < .2) { slow = slow * .96 + (raw > .024 ? .04 : 0); if (slow > .6 && ratio > 1) { ratio = Math.max(1, ratio - .35); slow = 0; frames = 0; V.resize(ratio); } }
}
async function main() {
  document.documentElement.lang = lang.replace('_', '-'); const bar = $('load').querySelector('s'); if (!V.ok) { $('load').innerHTML = `<p style="max-width:280px;text-align:center">${lang === 'ko' ? '이 브라우저는 그래픽을 지원하지 않아요. 크롬이나 사파리에서 열어 주세요.' : 'This browser cannot show the game. Please open it in Chrome or Safari.'}</p>`; return; }
  const rt = await dotnet.withModuleConfig({ onDownloadResourceProgress: (a, b) => bar.style.width = a / b * 90 + '%' }).create(); rt.setModuleImports('view', { batch: V.batch }); G = (await rt.getAssemblyExports('Sodeung.Web.dll')).Bridge; V.build(); V.cam.calm = calm; S.mute(muted);
  await Promise.race([document.fonts.load('40px Big', '소등').then(() => document.fonts.load('16px Text', '밤')), new Promise(r => setTimeout(r, 2500))]);
  open(store.get('save'), false); stars = JSON.parse(G.Stars()); addEventListener('resize', size); size(); tickFrame(.016); $('load').style.opacity = 0; setTimeout(() => $('load').remove(), 450); prev = performance.now(); requestAnimationFrame(loop);
  if (location.hash === '#test') window.game = { G, open, read: () => st, begin, tickFrame, V, sweep, stop() { halt = true; }, go() { halt = false; } };
}
main().catch(e => { console.error(e); $('load').innerHTML = `<p>${tr('TITLE')}</p><p style="font-size:14px;max-width:300px">${String(e).slice(0, 200)}</p>`; });
document.getElementById('view').addEventListener('webglcontextlost', () => { if (G) save(); location.reload(); });
