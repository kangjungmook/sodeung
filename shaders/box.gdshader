shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
// 면마다 톤 하나 + 두께가 일정한 외곽선. 정전되면 위에서부터 먹색으로 뒤집힌다.
varying vec2 c;
varying vec3 w;
varying flat vec2 h;
varying flat vec3 n;
varying flat vec3 t;
void vertex() {
	vec3 s = MODEL_MATRIX[1].xyz;
	vec3 l = VERTEX * s;
	n = NORMAL;
	t = MODEL_MATRIX[2].xyz;
	w = MODEL_MATRIX[0].xyz + l;
	if (abs(n.y) > .5) { c = l.xz; h = s.xz * .5; }
	else if (abs(n.x) > .5) { c = l.zy; h = s.zy * .5; }
	else { c = l.xy; h = s.xy * .5; }
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	vec2 e = h - abs(c);
	float d = min(e.x / fwidth(c.x), e.y / fwidth(c.y));
	float line = 1. - smoothstep(.8, 1.8, d);
	float a = g_now - t.x, y = t.z - a * 85.;
	float off = t.y < .5 ? step(y, w.y) * step(0., a) : 1. - step(0., a) * step(w.y, a * 60.);
	bool walk = t.z < .1;
	if (walk) off = night(w.xz);
	float s = abs(n.y) > .5 ? (walk ? .965 : 1.) : abs(n.z) > .5 ? .955 : .84;
	float k = abs(n.y) > .5 ? 1.9 : abs(n.z) > .5 ? 1.25 : .85;
	vec3 col = mix(mix(PAPER * s, INK, line), mix(INK * k, PAPER * .62, line * .8), off);
	if (!walk && t.y < .5 && a > 0. && w.y < y && w.y > y - 1.2) col = LAMP;
	ALBEDO = flat_color(col);
}
