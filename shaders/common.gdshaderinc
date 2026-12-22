global uniform float g_now;
global uniform float g_lit;
global uniform float g_dark;   // 마지막 장면
global uniform float g_phone;
global uniform float g_up;
global uniform float g_dot;    // 스크린톤 한 칸의 화면 픽셀
global uniform vec3 g_pool;
global uniform vec3 g_right;

// 먹, 종이, 불빛. 색은 이 셋뿐이다.
const vec3 INK = vec3(.082, .086, .106), PAPER = vec3(.980, .973, .957), LAMP = vec3(1., .788, .235);

// 만화 스크린톤. ink 비율만큼 점이 커진다. 0이면 종이, 1이면 전부 먹
float tone(vec2 frag, float ink) {
	vec2 p = mat2(vec2(.7071, .7071), vec2(-.7071, .7071)) * frag / g_dot;
	float r = sqrt(clamp(ink, 0., 1.)) * .74;
	return 1. - smoothstep(r - .7 / g_dot, r + .7 / g_dot, length(fract(p) - .5) + step(ink, .004));
}
// 마지막 장면: 내 방 불빛이 닿는 원 바깥은 먹색. 경계는 스크린톤으로 번진다
float night(vec2 p, vec2 frag) {
	float d = length(p - g_pool.xy);
	return g_dark < .02 ? 0. : tone(frag, g_dark * smoothstep(g_pool.z - 8., g_pool.z + 2., d) * 1.25);
}
float night_at(vec2 p) { return g_dark * smoothstep(g_pool.z - 3., g_pool.z, length(p - g_pool.xy)); }
// 호환 렌더러는 환경 설정이 없으면 색을 변환하지 않는다. 렌더러를 바꾸면 여기만 고친다.
vec3 print(vec3 c) { return c; }
