// 도시를 그린다. 셰이더는 스팀판(shaders/)을 그대로 바꿔 쓴다(shaders.js는 자동 생성).
import { SHADERS } from './shaders.js';
const gl = document.getElementById('view').getContext('webgl2', { antialias: true, alpha: false, powerPreference: 'high-performance' });
export const ok = !!gl;
const U = { g_now: 0, g_lit: 1, g_dark: 0, g_phone: -1, g_up: 1.2, g_dot: 5, g_pool: [0, 0, 60], g_right: [1, 0, 0] };
const programs = {}, meshes = {}, sets = {};

function shader(type, src) { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(s) + src.split('\n').map((l, i) => i + 1 + ' ' + l).join('\n').slice(0, 1500)); return s; }
function mesh(v, n, idx) {
  const vb = gl.createBuffer(), ib = gl.createBuffer(), data = new Float32Array(v.length / 3 * 6);
  for (let i = 0; i < v.length / 3; i++) { data.set(v.slice(i * 3, i * 3 + 3), i * 6); data.set(n.slice(i * 3, i * 3 + 3), i * 6 + 3); }
  gl.bindBuffer(gl.ARRAY_BUFFER, vb); gl.bufferData(gl.ARRAY_BUFFER, data, gl.STATIC_DRAW); gl.bindVertexArray(null); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ib); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(idx), gl.STATIC_DRAW);
  return { vb, ib, n: idx.length };
}
function cube() {
  const v = [], n = [], x = [];
  for (const [a, s] of [[0, 1], [0, -1], [1, 1], [1, -1], [2, 1], [2, -1]]) {
    const b = (a + 1) % 3, c = (a + 2) % 3, k = v.length / 3;
    for (const [p, q] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { const o = [0, 0, 0], m = [0, 0, 0]; o[a] = s / 2; o[b] = p / 2; o[c] = q / 2; m[a] = s; v.push(...o); n.push(...m); }
    x.push(k, k + 1, k + 2, k, k + 2, k + 3);
  }
  return mesh(v, n, x);
}
function cylinder(seg = 20) {
  const v = [0, .5, 0], n = [0, 1, 0], x = [];
  for (let i = 0; i <= seg; i++) { const a = i / seg * Math.PI * 2, c = Math.cos(a), s = Math.sin(a); v.push(c, .5, s, c, .5, s, c, -.5, s); n.push(0, 1, 0, c, 0, s, c, 0, s); if (i) { const k = 1 + i * 3; x.push(0, k, k - 3, k + 1, k - 2, k + 2, k - 2, k - 1, k + 2); } }
  return mesh(v, n, x);
}
if (ok) {
  meshes.cube = cube(); meshes.tank = cylinder();
  meshes.quad = mesh([-.5, -.5, 0, .5, -.5, 0, .5, .5, 0, -.5, .5, 0], [0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1], [0, 1, 2, 0, 2, 3]);
  meshes.plane = mesh([-800, 0, -800, 800, 0, -800, 800, 0, 800, -800, 0, 800], [0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], [0, 1, 2, 0, 2, 3]);
}
const order = [['ground', 'plane'], ['road', 'quad'], ['shadow', 'cube'], ['box', 'cube'], ['tank', 'tank'], ['window', 'quad'], ['tree', 'quad'], ['person', 'quad'], ['badge', 'quad', 1], ['drone', 'quad', 1]];
export function build() {
  gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL); gl.clearColor(.98, .973, .957, 1);
  for (const [name, m] of order) {
    const p = gl.createProgram(); gl.attachShader(p, shader(gl.VERTEX_SHADER, SHADERS[name][0])); gl.attachShader(p, shader(gl.FRAGMENT_SHADER, SHADERS[name][1]));
    ['aPos', 'aNor', 'i0', 'i1', 'i2', 'i3'].forEach((a, i) => gl.bindAttribLocation(p, i, a)); gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(name + ' ' + gl.getProgramInfoLog(p));
    const loc = {}; for (const u of [...Object.keys(U), 'uView', 'uProj']) loc[u] = gl.getUniformLocation(p, u);
    const vao = gl.createVertexArray(), a = gl.createBuffer(), b = gl.createBuffer(), g = meshes[m]; gl.bindVertexArray(vao);
    gl.bindBuffer(gl.ARRAY_BUFFER, g.vb); for (const i of [0, 1]) { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, 3, gl.FLOAT, false, 24, i * 12); }
    for (const [buf, at] of [[a, 2], [b, 4]]) { gl.bindBuffer(gl.ARRAY_BUFFER, buf); gl.bufferData(gl.ARRAY_BUFFER, 48, gl.DYNAMIC_DRAW); for (const i of [0, 1]) { gl.enableVertexAttribArray(at + i); gl.vertexAttribPointer(at + i, 3, gl.FLOAT, false, 24, i * 12); gl.vertexAttribDivisor(at + i, 1); } }
    if (name !== 'box' && name !== 'tank' && name !== 'window') { gl.disableVertexAttribArray(4); gl.disableVertexAttribArray(5); }
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, g.ib); gl.bindVertexArray(null);
    programs[name] = { p, loc }; sets[name] = { vao, a, b, na: 0, nb: 0, count: name === 'ground' ? 1 : 0, idx: g.n };
  }
}
/// C#이 보내는 그림 데이터. 이름 뒤 +는 자주 바뀌는 절반이다.
export function batch(name, stride, view) {
  const late = name.endsWith('+'), s = sets[late ? name.slice(0, -1) : name], bytes = view.slice(); if (!s) return;
  gl.bindBuffer(gl.ARRAY_BUFFER, late ? s.b : s.a); const k = late ? 'nb' : 'na';
  if (bytes.length > s[k] || s[k] > bytes.length * 4 && !late) { s[k] = Math.max(48, bytes.length); gl.bufferData(gl.ARRAY_BUFFER, s[k], gl.DYNAMIC_DRAW); }
  if (bytes.length) gl.bufferSubData(gl.ARRAY_BUFFER, 0, bytes);
  if (!late) s.count = bytes.length / (stride * 4);
}

// ---------- 카메라 (src/CameraRig.cs) ----------
const PITCH = .56, Q = Math.PI / 2, BASE = .52, lerp = (a, b, k) => a + (b - a) * k, clamp = (v, a, b) => Math.min(b, Math.max(a, v));
export const cam = { yawTo: BASE, zoom: 1, lean: [0, 0], shake: 0, calm: false };
let look = [0, 4, 0], yaw = BASE, span = 43, pan = [0, 0], t = 0, dark = 0, pool = 90, first = true, view = new Float32Array(16), proj = new Float32Array(16), W = 1, H = 1, back = [0, 0, 1], up = [0, 1, 0], right = [1, 0, 0], eye = [0, 0, 0];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export function resize(ratio) { const c = gl.canvas; W = innerWidth; H = innerHeight; const w = Math.round(W * ratio), h = Math.round(H * ratio); if (c.width !== w || c.height !== h) { c.width = w; c.height = h; } gl.viewport(0, 0, w, h); }
/// s: 상태, city: [반폭, 내 방 x, y, z]
export function rig(s, city, dt) {
  t += dt; const aspect = W / H, tall = aspect < 1, end = s.mode === 'Home' || s.mode === 'LightsOut' || s.mode === 'KeepOn', wide = clamp(1.55 / aspect, 1, 1.75), half = city[0]; let to, sp;
  // 폰을 세로로 들면 창문이 손끝에 맞게 커지도록 가까이서 본다
  if (end) { to = [city[1] + 2, 0, city[3] + 17]; sp = 33 * wide; cam.yawTo = BASE + Math.round((yaw - BASE) / Math.PI / 2) * Math.PI * 2; }
  else if (s.mode === 'Title') { to = tall ? [0, 8, 6 + 10 * Math.sin(t * .05)] : [-22 + 10 * Math.sin(t * .05), 8, 0]; sp = tall ? 62 : 46 * wide; }
  else {
    const grow = (half / 106) ** .3; sp = (tall ? clamp(37 / aspect, 63, 92) : 63 * wide) * cam.zoom * (tall ? 1 : grow);
    const room = [Math.max(0, half * 1.3 - sp * aspect + (tall ? 8 : 40)), Math.max(0, half * 1.3 - sp / Math.sin(PITCH) + (tall ? 40 : 20))];
    if (tall) for (const i of [0, 1]) pan[i] = clamp(pan[i] + cam.lean[i] * dt * 70, -room[i], room[i]); else for (const i of [0, 1]) pan[i] = lerp(pan[i], cam.lean[i] * room[i], 1 - Math.exp(-1.6 * dt));
    const r = [Math.cos(yaw), -Math.sin(yaw)], n = [Math.sin(yaw), Math.cos(yaw)], x = pan[0] + (tall ? 0 : 7 * cam.zoom * grow * aspect / 1.78); to = [r[0] * x + n[0] * pan[1], 3, r[1] * x + n[1] * pan[1]];
  }
  const k = first ? 1 : 1 - Math.exp(-(end ? 1.5 : tall && s.mode === 'Play' ? 9 : 4.5) * dt); first = false; look = look.map((v, i) => lerp(v, to[i], k)); span = lerp(span, sp, k); yaw = lerp(yaw, cam.yawTo, 1 - Math.exp(-7 * dt)); cam.shake = Math.max(0, cam.shake - dt * 1.6);
  back = [Math.sin(yaw) * Math.cos(PITCH), Math.sin(PITCH), Math.cos(yaw) * Math.cos(PITCH)]; right = [Math.cos(yaw), 0, -Math.sin(yaw)]; up = cross(back, right); const q = cam.calm ? 0 : cam.shake * cam.shake * 1.5, ox = q * Math.sin(t * 61), oy = q * Math.sin(t * 73);
  eye = look.map((v, i) => v + back[i] * 320 + right[i] * ox + up[i] * oy);
  view.set([right[0], up[0], back[0], 0, right[1], up[1], back[1], 0, right[2], up[2], back[2], 0, -dot(right, eye), -dot(up, eye), -dot(back, eye), 1]);
  proj.set([1 / (span * aspect), 0, 0, 0, 0, 1 / span, 0, 0, 0, 0, -2 / 899, 0, 0, 0, -901 / 899, 1]);
  const goal = s.mode === 'LightsOut' ? 0 : s.mode === 'KeepOn' ? 34 : 25; if (!end) { pool = 90; dark = 0; } else { dark = lerp(dark, 1, 1 - Math.exp(-3 * dt)); pool = lerp(pool, goal, 1 - Math.exp(-2.4 * dt)); }
  U.g_dark = dark; U.g_pool = [city[1], city[3] + 15, goal === 0 && pool < .4 ? -2 : pool]; U.g_right = right; U.g_up = 1 / Math.cos(PITCH); U.g_now = s.now; U.g_phone = s.phone; U.g_dot = Math.max(3.2, gl.canvas.height / (tall ? 340 : 230));
}
export function ray(x, y) { const a = (x / W * 2 - 1) * span * W / H, b = (1 - y / H * 2) * span; return [eye.map((v, i) => v + right[i] * a + up[i] * b), back.map(v => -v)]; }
export function project(p) { const d = p.map((v, i) => v - eye[i]); return [(dot(d, right) / (span * W / H) + 1) / 2 * W, (1 - dot(d, up) / span) / 2 * H]; }
export function draw() {
  gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  for (const [name, , over] of order) {
    const s = sets[name], { p, loc } = programs[name]; if (!s.count) continue;
    gl.useProgram(p); gl.uniformMatrix4fv(loc.uView, false, view); gl.uniformMatrix4fv(loc.uProj, false, proj);
    for (const u in U) if (loc[u]) Array.isArray(U[u]) ? gl.uniform3fv(loc[u], U[u]) : gl.uniform1f(loc[u], U[u]);
    over ? gl.disable(gl.DEPTH_TEST) : gl.enable(gl.DEPTH_TEST); gl.bindVertexArray(s.vao); gl.drawElementsInstanced(gl.TRIANGLES, s.idx, gl.UNSIGNED_SHORT, 0, s.count);
  }
  gl.bindVertexArray(null);
}
