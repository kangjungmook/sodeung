shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 p;
void vertex() {
	vec4 f = MODEL_MATRIX[0];
	p = f.xy + vec2(VERTEX.x, -VERTEX.y) * vec2(f.z, MODEL_MATRIX[1].x);
	VERTEX = (VIEW_MATRIX * vec4(p.x, .03, p.y, 1.)).xyz;
}
void fragment() { ALBEDO = print(mix(vec3(.80, .79, .77), vec3(.21, .22, .25), night(p, FRAGCOORD.xy))); }
