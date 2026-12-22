// 효과음은 합성, 음악은 audio/의 줄기를 상황에 맞춰 겹친다 (src/Sfx.cs와 같은 규칙).
let c, master, noise; const g = {}, SCALE = [0, 3, 5, 7, 10]; let last = 0, n = 0; export let on = true;
export function mute(v) { on = !v; if (master) master.gain.value = on ? .8 : 0; }
export function hush(v) { if (c) v ? c.suspend() : c.resume(); }
export function wake() {
  if (c) { if (c.state !== 'running') c.resume(); return; }
  const A = window.AudioContext || window.webkitAudioContext; if (!A) return; c = new A(); if (navigator.audioSession) navigator.audioSession.type = 'playback';
  master = c.createGain(); master.gain.value = on ? .8 : 0; const lim = c.createDynamicsCompressor(); lim.threshold.value = -9; lim.ratio.value = 12; lim.attack.value = .002; master.connect(lim).connect(c.destination);
  noise = c.createBuffer(1, c.sampleRate, c.sampleRate); const d = noise.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  const names = ['floor', 'beat', 'dawn']; Promise.all(names.map(async k => { const r = await fetch(`audio/${k}.m4a`); return c.decodeAudioData(await r.arrayBuffer()); })).then(bufs => { const t = c.currentTime + .05; bufs.forEach((b, i) => { const s = c.createBufferSource(), v = c.createGain(); s.buffer = b; s.loop = true; const len = [35.5556, 35.5556, 29.0909][i], skip = Math.max(0, b.duration - len) > .02 ? Math.min(.0479, b.duration - len) : 0; s.loopStart = skip; s.loopEnd = Math.min(b.duration, skip + len); v.gain.value = 0; s.connect(v).connect(master); s.start(t, skip); g[names[i]] = v; }); }).catch(() => {});
}
const fade = (k, v, s = .5) => g[k] && g[k].gain.setTargetAtTime(v, c.currentTime, s);
export function mood(s) {
  if (!c) return; const quiet = ['Blackout', 'Home'].includes(s.mode), play = s.mode === 'Play';
  fade('floor', play ? .55 : s.mode === 'Title' ? .4 : 0, quiet ? .06 : .6); fade('beat', play ? (s.combo > 120 || s.fever || s.time < 10 ? .55 : .26) : 0, quiet ? .06 : .6); fade('dawn', ['Dawn', 'LightsOut', 'KeepOn'].includes(s.mode) ? .55 : 0, .9);
}
function osc(f, at, len, vol, type = 'sine', to) { const t = c.currentTime + at, o = c.createOscillator(), v = c.createGain(); o.type = type; o.frequency.setValueAtTime(f, t); if (to) o.frequency.exponentialRampToValueAtTime(to, t + len); v.gain.setValueAtTime(vol, t); v.gain.exponentialRampToValueAtTime(.0008, t + len); o.connect(v).connect(master); o.start(t); o.stop(t + len + .02); }
function hiss(at, len, vol, hz, type = 'highpass') { const t = c.currentTime + at, s = c.createBufferSource(), f = c.createBiquadFilter(), v = c.createGain(); s.buffer = noise; f.type = type; f.frequency.value = hz; v.gain.setValueAtTime(vol, t); v.gain.exponentialRampToValueAtTime(.0008, t + len); s.connect(f).connect(v).connect(master); s.start(t, Math.random() * .5); s.stop(t + len + .02); }
const live = () => c && on && c.state === 'running';
export function tick(soft) {
  if (!live()) return; const t = c.currentTime; if (!soft) { if (t - last < .045) return; if (t - last > .8) n = 0; last = t; }
  const i = soft ? 10 + (Math.random() * 8 | 0) : n < 19 ? n : 19 - (n * 2 % 7); if (!soft) n++; const f = 220 * 2 ** ((SCALE[i % 5] + 12 * (i / 5 | 0)) / 12), v = (soft ? .22 : 1) * (1 - i * .022);
  osc(f, 0, .26, .36 * v); osc(f * 4, 0, .09, .13 * v); hiss(0, .02, .3 * v, 2500);
}
export function boom(p = 1) { if (!live()) return; osc(120, 0, 1.1, .62 * p, 'sine', 30); osc(210, 0, 1, .10 * p, 'triangle', 26); hiss(0, .4, .18 * p, 300, 'lowpass'); }
export const coin = () => live() && (osc(1760, 0, .25, .2), osc(2637, .07, .35, .2)), star = l => live() && [0, 7, 12, 19].forEach((s, i) => osc(880 * 2 ** ((s + SCALE[l % 5]) / 12), i * .06, .9, .13)), click = () => live() && (hiss(0, .04, .4, 1200), osc(180, 0, .09, .3), hiss(.045, .03, .3, 2000)), zap = () => live() && (hiss(0, .5, .5, 900), osc(90, 0, .5, .3, 'sawtooth', 40)), rise = () => live() && osc(110, 0, .9, .2, 'triangle', 660), bell = () => live() && (osc(440, 0, 2.6, .2), osc(660, 0, 2, .1), osc(1318, 0, 1, .06));
