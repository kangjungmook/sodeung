shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
#include "building.gdshaderinc"
// 옥상 물탱크
varying vec3 w;
varying vec3 n;
varying vec3 l;
varying flat vec3 t;
void vertex() {
	n = NORMAL; l = VERTEX;
	t = MODEL_MATRIX[2].xyz;
	w = MODEL_MATRIX[0].xyz + VERTEX * MODEL_MATRIX[1].xyz;
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	vec2 f = FRAGCOORD.xy;
	bool top = n.y > .5;
	float rim = top ? smoothstep(.80, .90, length(l.xz)) : max(smoothstep(.40, .46, abs(l.y)), 1. - smoothstep(.02, .06, abs(abs(l.y) - .16)));
	float facing = top ? 1. : abs(dot(normalize(n.xz), normalize(vec2(-g_right.z, g_right.x))));
	rim = max(rim, 1. - smoothstep(.16, .30, facing));
	float shade = top ? 0. : clamp(.35 + dot(n.xz, vec2(.75, -.35)), 0., 1.);
	vec3 day = mix(mix(PAPER, INK, tone(f, shade * .4) * .8), INK, rim);
	vec3 dark = mix(INK * (top ? 1.9 : 1.2), PAPER * .5, rim * .8);
	ALBEDO = print(mix(day, dark, blackout(t.xy, t.z, w.y, f).x));
}
