global uniform float g_now;
global uniform float g_dark;
global uniform float g_phone;
global uniform float g_up;
global uniform vec3 g_pool;
global uniform vec3 g_right;

const vec3 INK = vec3(.082, .086, .106);
const vec3 PAPER = vec3(.980, .973, .957);
const vec3 LAMP = vec3(1., .788, .235);

// 마지막 장면: 내 방 불빛이 닿는 원 바깥은 먹색
float night(vec2 p) { return g_dark * smoothstep(g_pool.z - .3, g_pool.z + .3, length(p - g_pool.xy)); }
// 호환 렌더러는 환경 설정이 없으면 색을 변환하지 않으므로 적힌 색이 그대로 보인다.
// 렌더러를 바꾸면 여기만 고치면 된다.
vec3 flat_color(vec3 c) { return c; }
// 인스턴스 행렬 12칸을 좌표 대신 데이터로 쓴다
