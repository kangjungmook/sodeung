shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
// 롱패딩을 입은 사람들
varying vec2 q;
varying flat vec4 a; // 걸음, 씨앗, 떠 있음, 밤
float h1(float x) { return fract(sin(x * 91.7) * 4375.5); }
void vertex() {
	vec3 f = MODEL_MATRIX[0].xyz, s = MODEL_MATRIX[1].xyz;
	a = vec4(s.x, s.y, step(.02, f.z), night_at(f.xy));
	q = vec2(VERTEX.x * 2., (VERTEX.y + .5) * 2.45 - .12);
	float lean = sin(s.x) * .10; // 뒤뚱뒤뚱
	vec3 w = vec3(f.x, .32 + f.z, f.y) + (g_right * (q.x + q.y * lean) + vec3(0., q.y * g_up, 0.)) * s.z;
	VERTEX = (VIEW_MATRIX * vec4(w, 1.)).xyz;
}
void fragment() {
	float w = sin(a.x), px = fwidth(q.x), ln = max(1.3 * px, .055);
	float wide = mix(.46, .30, clamp((q.y - .3) / 1.1, 0., 1.));
	float coat = max(abs(q.x) - wide + .10, abs(q.y - .82) - .46) - .10;
	float head = length(q - vec2(0., 1.55)) - .33;
	float leg = min(max(abs(q.x + .17) - .10, abs(q.y - .20 - .10 * max(w, 0.)) - .20), max(abs(q.x - .17) - .10, abs(q.y - .20 - .10 * max(-w, 0.)) - .20));
	float arm = a.z > .5 ? min(length(q - vec2(-.52, 1.40)) - .15, length(q - vec2(.52, 1.40)) - .15) : 9.;
	bool phone = g_phone > 0. && g_now > g_phone + a.y * 3.5;
	float lamp = phone ? length(q - vec2(.34, 1.90)) - .27 : 9.;
	float d = min(min(coat, head), min(leg, arm));
	if (min(d, lamp) > ln) discard;
	float s = h1(a.y);
	bool white = s < .42;            // 흰 패딩, 검은 패딩, 줄무늬 패딩
	vec3 cloth = white ? PAPER : INK * 1.15, trim = white ? INK : PAPER * .62;
	vec3 c = cloth;
	if (coat < 0.) c = mix(cloth, trim, smoothstep(.78, .80, fract(q.y * 2.9)) * (s > .85 ? 1. : .75));  // 누빔
	if (head < 0.) c = length(q - vec2(-.05, 1.51)) < .19 ? PAPER : cloth;                                 // 얼굴과 모자
	if (min(coat, min(head, arm)) > 0.) c = INK;
	// 흰 패딩은 먹선으로, 검은 패딩은 종이선으로 배경과 분리
	vec3 rim = white ? mix(INK, PAPER * .55, a.w * .0) : mix(PAPER, PAPER * .70, a.w);
	if (white) c = mix(c, c * .80, a.w);
	c = mix(rim, c, 1. - smoothstep(-.4 * px, .4 * px, d));
	if (lamp < ln) c = lamp < 0. ? LAMP : INK;
	ALBEDO = print(c);
}
