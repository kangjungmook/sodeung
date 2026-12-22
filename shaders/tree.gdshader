shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 q;
varying flat vec3 g;
void vertex() {
	vec4 f = MODEL_MATRIX[0];
	float size = f.z;
	g = vec3(f.xy, MODEL_MATRIX[1].x);
	q = vec2(VERTEX.x * 1.1, VERTEX.y + .5);
	vec3 w = vec3(f.x, .3, f.y) + g_right * q.x * size + vec3(0., q.y * size * 1.2 * g_up, 0.);
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	float a = atan(q.y - .62, q.x), px = fwidth(q.x);
	float d = length(vec2(q.x, q.y - .62)) - .335 - .022 * sin(a * 7. + g.z * 20.);
	float t = max(abs(q.x) - .035, abs(q.y - .16) - .16);
	if (min(d, t) > px) discard;
	float n = night(g.xy);
	vec3 fill = mix(PAPER, INK * 1.25, n), ink = mix(INK, PAPER * .6, n);
	vec3 c = d < 0. ? mix(fill, ink, smoothstep(-2.4 * px, -1.2 * px, d)) : ink;
	vec2 m = q - vec2(.10, .52);
	if (d < -.05 && abs(length(m) - .17) < .7 * px && m.x > -.02 && m.y < .06) c = ink;
	if (d < 0. && q.x + q.y * .25 > .34) c = mix(c, ink, .12);
	ALBEDO = flat_color(c);
}
