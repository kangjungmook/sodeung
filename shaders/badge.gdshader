shader_type spatial;
render_mode unshaded, depth_test_disabled, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
// 비상발전기 표시: 노란 동그라미 속 먹색 번개. 되살아나는 중이면 깜빡인다
varying vec2 q;
varying flat float busy;
void vertex() {
	q = VERTEX.xy * 2.4; busy = MODEL_MATRIX[1].x;
	VERTEX = (VIEW_MATRIX * vec4(MODEL_MATRIX[0].xyz + (g_right * q.x + vec3(0., q.y * g_up, 0.)) * MODEL_MATRIX[1].y, 1.)).xyz;
}
void fragment() {
	float r = length(q);
	if (r > 1.15) discard;
	vec2 p = q * (q.y < 0. ? -1. : 1.);
	float bolt = max(max(p.x * .9 + p.y * .42 - .36, -(p.x * .9 + p.y * .42) - .04), -p.y - .02);
	bool on = busy < .5 || fract(g_now * 5.) > .5;
	ALBEDO = print(r > .95 || bolt < 0. ? INK : on ? LAMP : PAPER);
}
