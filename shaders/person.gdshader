shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 q;
varying flat vec4 a; // 걸음, 씨앗, 떠 있음, 밤
float cap(vec2 p, vec2 x, vec2 y, float r) { vec2 e = p - x, b = y - x; return length(e - b * clamp(dot(e, b) / dot(b, b), 0., 1.)) - r; }
void vertex() {
	vec3 f = MODEL_MATRIX[0].xyz, s = MODEL_MATRIX[1].xyz; // x z 높이 / 걸음 씨앗 크기
	a = vec4(s.x, s.y, step(.02, f.z), night(f.xy));
	q = vec2(VERTEX.x * 2., (VERTEX.y + .5) * 2.3 - .12);
	vec3 w = vec3(f.x, .32 + f.z, f.y) + (g_right * q.x + vec3(0., q.y * g_up, 0.)) * s.z;
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	float w = sin(a.x), v = cos(a.x), p = fwidth(q.x), ln = max(1.2 * p, .05);
	float d = length(q - vec2(0., 1.56)) - .30;
	d = min(d, cap(q, vec2(0., .78), vec2(0., 1.06), .21));
	d = min(d, cap(q, vec2(-.07, .7), vec2(-.10 - .20 * w, .08 + .10 * max(v, 0.)), .095));
	d = min(d, cap(q, vec2(.07, .7), vec2(.10 + .20 * w, .08 + .10 * max(-v, 0.)), .095));
	float arm = mix(.62, 1.62, max(a.z, step(.72, a.y) * step(.3, abs(w))));
	d = min(d, cap(q, vec2(-.16, 1.08), vec2(-.42, arm + .08 * w), .075));
	d = min(d, cap(q, vec2(.16, 1.08), vec2(.42, arm - .08 * w), .075));
	bool phone = g_phone > 0. && g_now > g_phone + a.y * 3.5;
	float l = length(q - vec2(.34, 1.86)) - .26;
	if (min(d, phone ? l : 9.) > ln) discard;
	vec3 c = d < 0. ? INK : mix(PAPER, PAPER * .72, a.w);
	if (phone && l < 0.) c = LAMP;
	ALBEDO = flat_color(c);
}
