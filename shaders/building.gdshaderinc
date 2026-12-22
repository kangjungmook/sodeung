// 정전: 위에서부터 스크린톤으로 먹이 번진다. x: 먹의 양, y: 경계의 불빛
vec2 blackout(vec2 t, float top, float y, vec2 frag) {
	float a = g_now - t.x;
	if (t.y < .5) {
		float ink = a < 0. ? 0. : clamp((y - (top + 7. - a * 80.)) / 7. + 1., 0., 1.);
		return vec2(tone(frag, ink * 1.25), a > 0. ? smoothstep(0., .2, ink) * smoothstep(.8, .4, ink) : 0.);
	}
	return vec2(tone(frag, (a < 0. ? 1. : clamp((y - a * 60.) / 7. + 1., 0., 1.)) * 1.25), 0.);
}
