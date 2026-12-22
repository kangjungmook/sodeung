shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 p;
void vertex() {
	vec3 w = MODEL_MATRIX[0].xyz + VERTEX * MODEL_MATRIX[1].xyz;
	p = w.xz + vec2(-.42, .16) * w.y;
	VERTEX = (VIEW_MATRIX * vec4(p.x, .36, p.y, 1.)).xyz;
}
void fragment() {
	vec2 f = FRAGCOORD.xy;
	ALBEDO = print(mix(mix(PAPER, INK, tone(f, .20) * .75), INK * .8, night(p, f)));
}
