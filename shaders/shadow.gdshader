shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 p;
void vertex() {
	vec3 w = MODEL_MATRIX[0].xyz + VERTEX * MODEL_MATRIX[1].xyz;
	p = w.xz + vec2(.46, -.20) * w.y;
	VERTEX = (VIEW_MATRIX * vec4(p.x, .36, p.y, 1.)).xyz;
}
void fragment() { ALBEDO = flat_color(mix(PAPER * vec3(.875, .878, .89), INK * .8, night(p))); }
