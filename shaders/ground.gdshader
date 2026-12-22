shader_type spatial;
render_mode unshaded, skip_vertex_transform, cull_disabled, shadows_disabled, ambient_light_disabled, fog_disabled;
#include "common.gdshaderinc"
varying vec2 p;
void vertex() { p = VERTEX.xz; VERTEX = (VIEW_MATRIX * vec4(VERTEX, 1.)).xyz; }
void fragment() { ALBEDO = print(mix(PAPER, INK, night(p, FRAGCOORD.xy))); }
