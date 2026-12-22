shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 u;
varying flat vec2 sz;
varying flat vec4 k; // 씨앗, 문, 켜짐, 정전된 벽
varying flat float flash;
varying flat float gold;
float h1(float x) { return fract(sin(x * 127.1) * 4375.5); }
void vertex() {
	float code = MODEL_MATRIX[1].x;
	gold = step(7.5, code); code -= gold * 8.;
	float door = step(3.5, code);
	int dir = int(code - door * 4. + .5);
	vec3 n = dir == 0 ? vec3(0., 0., 1.) : dir == 1 ? vec3(0., 0., -1.) : dir == 2 ? vec3(1., 0., 0.) : vec3(-1., 0., 0.);
	vec3 r = vec3(n.z, 0., -n.x);
	sz = MODEL_MATRIX[1].yz;
	vec2 it = MODEL_MATRIX[2].yz, ib = MODEL_MATRIX[3].xy;
	float a = g_now - it.x, b = g_now - ib.x;
	float on = it.y > .5 ? step(0., a) : 1. - step(0., a);
	float dk = ib.y < .5 ? step(0., b) : 1. - step(0., b);
	if (it.y > .5 && a > 0. && a < .22) on = step(.5, fract(a * 13.));   // 버티는 불은 깜빡인다
	k = vec4(MODEL_MATRIX[2].x, door, on, dk);
	float pop = a > 0. && a < 3. ? exp(-a * 11.) : 0.;
	flash = it.y < .5 ? pop : 0.;
	float s = 1. + (it.y < .5 ? .75 : .35) * pop;
	u = VERTEX.xy + .5;
	vec3 w = MODEL_MATRIX[0].xyz + (r * VERTEX.x * sz.x + vec3(0., VERTEX.y * sz.y, 0.)) * s + n * (.06 + pop * .5);
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	vec2 px = fwidth(u), e = min(u, 1. - u) / px;
	float line = 1. - smoothstep(.9, 1.9, min(e.x, e.y));
	float fine = smoothstep(5., 12., 1. / px.x);   // 작게 보일 때는 선을 덜어 불빛 색을 살린다
	line *= mix(.45, 1., fine);
	float bar = fine * (1. - smoothstep(.5, 1.4, abs(u.x - .5) / px.x));
	vec3 col;
	if (k.y > .5) {
		float f = max(line, bar);
		col = mix(mix(PAPER * .9, INK, f), mix(INK, PAPER * .5, f), k.w);
	} else {
		float s = h1(k.x * 7. + 1.);
		vec2 q = (u - vec2(.30 + .4 * s, 0.)) * sz;
		float body = min(length(q - vec2(0., .86)) - .23, max(abs(q.x) - .30, q.y - .60));
		float man = fine * (s > .62 ? 1. - smoothstep(-.02, .03, body) : 0.);
		float curtain = s < .3 ? step(u.x, .24) + step(.76, u.x) : 0.; curtain *= fine;
		vec3 lit = mix(mix(LAMP, PAPER, min(curtain, 1.)), INK, max(man, max(line, bar)));
		if (gold > .5) {
			// 황금 창문: 먹 바탕에 반짝이는 별
			vec2 g = abs(u - .5) * 2.; float star = pow(g.x, .55) + pow(g.y, .55);
			lit = mix(LAMP, INK, max(line, step(1.02 + .12 * sin(g_now * 5. + k.x * 40.), star)));
		}
		vec3 off = mix(INK, PAPER * .45, k.w * max(line, bar * .6));
		col = mix(off, lit, k.z);
	}
	ALBEDO = print(mix(col, LAMP, flash * .8));
}
