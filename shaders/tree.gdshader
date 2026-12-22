shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 q;
varying flat vec3 g;
void vertex() {
	vec4 f = MODEL_MATRIX[0];
	g = vec3(f.xy, MODEL_MATRIX[1].x);
	q = vec2(VERTEX.x * 1.1, VERTEX.y + .5);
	vec3 w = vec3(f.x, .3, f.y) + g_right * q.x * f.z + vec3(0., q.y * f.z * 1.2 * g_up, 0.);
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	// 겨울 가로수: 잎 대신 스크린톤 덩어리 셋
	vec2 f = FRAGCOORD.xy, c = vec2(q.x, q.y - .62);
	float px = fwidth(q.x);
	float d = min(length(c - vec2(0., .10)) - .27, min(length(c - vec2(-.17, -.08)) - .22, length(c - vec2(.18, -.10)) - .21));
	float t = max(abs(q.x) - .035, abs(q.y - .17) - .17);
	if (min(d, t) > px) discard;
	float n = night_at(g.xy);
	vec3 fill = mix(mix(PAPER, INK, tone(f, clamp(.18 + c.x * .9 - c.y * .9, 0., .5)) * .85), INK * 1.6, n), ink = mix(INK, PAPER * .55, n);
	ALBEDO = print(d < 0. ? mix(fill, ink, smoothstep(-2. * px, -.9 * px, d)) : ink);
}
