shader_type spatial;
render_mode unshaded, depth_test_disabled, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 q;
void vertex() {
	q = VERTEX.xy * 4.;
	VERTEX = (VIEW_MATRIX * vec4(MODEL_MATRIX[0].xyz + g_right * q.x + vec3(0., q.y * g_up, 0.), 1.)).xyz;
}
void fragment() {
	float b = length(vec2(q.x * .8, q.y + .05)) - .55;
	float r = min(length(vec2((abs(q.x) - 1.2) * (.65 + .35 * sin(g_now * 60.)), (q.y - .5) * 3.2)) - .6, max(abs(q.x) - 1.2, abs(q.y - .2) - .08));
	float d = min(b, r);
	if (d > .14) discard;
	ALBEDO = print(length(q - vec2(0., -.08)) < .26 ? LAMP : d < 0. ? INK : PAPER);
}
