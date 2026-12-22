shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
#include "building.gdshaderinc"
varying vec2 c;
varying vec3 w;
varying flat vec2 h;
varying flat vec3 n;
varying flat vec3 t;
varying flat vec3 k; // 종류, 부위, 씨앗
void vertex() {
	vec3 s = MODEL_MATRIX[1].xyz, l = VERTEX * s;
	n = NORMAL;
	t = MODEL_MATRIX[2].xyz;
	k = MODEL_MATRIX[3].xyz;
	w = MODEL_MATRIX[0].xyz + l;
	if (abs(n.y) > .5) { c = l.xz; h = s.xz * .5; }
	else if (abs(n.x) > .5) { c = l.zy; h = s.zy * .5; }
	else { c = l.xy; h = s.xy * .5; }
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	vec2 f = FRAGCOORD.xy, e = h - abs(c);
	float d = min(e.x / fwidth(c.x), e.y / fwidth(c.y));
	float line = 1. - smoothstep(.7, 1.7, d);
	int part = int(k.y + .5);
	bool top = abs(n.y) > .5, side = abs(n.x) > .5;
	if (part == 3) {
		float o = night(w.xz, f);
		ALBEDO = print(mix(mix(PAPER * (top ? .955 : .7), INK, line), mix(INK * 1.7, PAPER * .5, line * .8), o));
	} else {
		float g = 0.;
		if (side) g = .13 + .12 * clamp(1. - w.y / 22., 0., 1.);  // 그늘진 면은 스크린톤
		else if (top && part == 2) g = .06;                        // 방수 페인트 칠한 옥상
		vec3 day = mix(PAPER, INK, tone(f, g) * .8);
		// 벽돌 빌라: 드문드문 벽돌 자국
		if (part == 0 && !top && k.x > 2.5) {
			vec2 b = c / vec2(1.1, .55); b.x += .5 * mod(floor(b.y), 2.);
			vec2 id = floor(b), q = fract(b);
			float r = fract(sin(dot(id, vec2(12.98, 78.23))) * 43758.5);
			if (r > .90 && q.y < .75 && q.x < .9) day = mix(day, INK, .22);
		}
		vec3 dark = INK * (top ? 1.9 : side ? .85 : 1.25);
		if (part == 6) {
			// 세로 간판: 먹판에 흰 글자 자리, 또는 그 반대
			bool inv = k.z > .5;
			float cell = fract((c.y + h.y) / 1.15), mark = step(.22, cell) * step(cell, .82) * step(abs(c.x), h.x * .48) * step(.35, h.y - abs(c.y));
			day = side ? mix(inv ? INK : PAPER, inv ? PAPER : INK, mark) : INK;
			dark = side ? mix(INK * 1.5, PAPER * .42, mark) : INK;
		}
		vec2 b = blackout(t.xy, t.z, w.y, f);
		vec3 col = mix(mix(day, INK, line), mix(dark, PAPER * .60, line * .8), b.x);
		ALBEDO = print(mix(col, LAMP, b.y * (1. - b.x)));
	}
}
