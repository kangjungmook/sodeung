shader_type spatial;
render_mode unshaded, depth_test_disabled, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 q;
void vertex() {
	q = VERTEX.xy * 4.;
	VERTEX = (VIEW_MATRIX * vec4(MODEL_MATRIX[0].xyz + g_right * q.x + vec3(0., q.y * g_up, 0.), 1.)).xyz;
}
void fragment() {
	float b = max(abs(q.x) - .55, abs(q.y) - .38) - .12;
	float r = min(length(vec2((abs(q.x) - 1.25) * (.65 + .35 * sin(g_now * 60.)), (q.y - .45) * 3.)) - .55, max(abs(q.x) - 1.25, abs(q.y - .15) - .07));
	float d = min(b, r);
	if (d > .14) discard;
	ALBEDO = flat_color(length(q - vec2(0., -.02)) < .2 ? LAMP : d < 0. ? INK : PAPER);
}
