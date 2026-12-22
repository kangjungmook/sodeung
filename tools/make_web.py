"""웹판을 만든다: 규칙(C#)은 웹용으로 변환하고, 셰이더·글·글꼴·음악은 스팀판 것을 그대로 바꿔 쓴다.

필요한 것: .NET 10 SDK와 `dotnet workload install wasm-tools`, ffmpeg, pip install fonttools brotli
python tools/make_web.py <결과 폴더>
"""
import csv, json, re, shutil, subprocess, sys
from pathlib import Path

root = Path(__file__).resolve().parent.parent; web = root / "web/wwwroot"; out = Path(sys.argv[1]).resolve()

# ---- 셰이더: Godot 문법을 WebGL2로 ----
uniforms = "".join(f"uniform {t} {n};\n" for t, n in (("float", x) for x in "g_now g_lit g_dark g_phone g_up g_dot".split())) + "uniform vec3 g_pool, g_right;\n"
def convert(name):
    src = (root / f"shaders/{name}.gdshader").read_text(encoding="utf-8")
    for _ in range(3): src = re.sub(r'#include "([^"]+)"', lambda m: (root / "shaders" / m[1]).read_text(encoding="utf-8"), src)
    src = re.sub(r"^\s*(shader_type|render_mode|global uniform)[^;]*;", "", src, flags=re.M)
    varying = re.findall(r"varying\s+(flat\s+)?(\w+)\s+(\w+);", src); src = re.sub(r"varying[^;]*;", "", src)
    v0, f0 = src.index("void vertex()"), src.index("void fragment()"); head, vert, frag = src[:v0], src[v0:f0], src[f0:]
    io = lambda d: "".join(f"{'flat ' if flat else ''}{d} {t} {n};\n" for flat, t, n in varying)
    pre = "#version 300 es\nprecision highp float;\nprecision highp int;\n" + uniforms
    vs = pre + "in vec3 aPos, aNor, i0, i1, i2, i3;\nuniform mat4 uView, uProj;\n" + io("out") + "vec3 VERTEX, NORMAL; mat4 MODEL_MATRIX, VIEW_MATRIX;\n" + head.replace("fwidth", "") + vert.replace("void vertex()", "void go()")
    vs += "void main() { VERTEX = aPos; NORMAL = aNor; MODEL_MATRIX = mat4(vec4(i0, 0.), vec4(i1, 0.), vec4(i2, 0.), vec4(i3, 1.)); VIEW_MATRIX = uView; go(); gl_Position = uProj * vec4(VERTEX, 1.); }\n"
    fs = pre + io("in") + "out vec4 outColor;\nvec3 ALBEDO; vec4 FRAGCOORD;\n" + head + frag.replace("void fragment()", "void go()") + "void main() { FRAGCOORD = gl_FragCoord; go(); outColor = vec4(ALBEDO, 1.); }\n"
    return [vs, fs]
names = "ground road shadow box tank window tree person badge drone".split()
(web / "shaders.js").write_text("// tools/make_web.py가 만든 파일\nexport const SHADERS = " + json.dumps({n: convert(n) for n in names}, ensure_ascii=False) + ";\n", encoding="utf-8")

# ---- 글, 글꼴 ----
rows = list(csv.reader(open(root / "translations/text.csv", encoding="utf-8"))); langs = rows[0][1:]
(web / "texts.js").write_text("// tools/make_web.py가 만든 파일\nexport const TEXT = " + json.dumps({l: {r[0]: r[i + 1] for r in rows[1:]} for i, l in enumerate(langs)}, ensure_ascii=False) + ";\n", encoding="utf-8")
from fontTools import subset
from fontTools.ttLib import TTFont
(web / "fonts").mkdir(exist_ok=True); basic = "".join(map(chr, range(32, 127))) + "×…·—’“”‹›●★⚡"; used = lambda ls: basic + "".join(r[langs.index(l) + 1] for l in ls for r in rows[1:]) + "".join(rows[[r[0] for r in rows].index("LANG_NAME")][1:])
for file, src, ls in (("big", "BlackHanSans-Regular", ["ko", "en"]), ("text", "IBMPlexSansKR-Bold", ["ko", "en"]), ("la", "NotoSans-Bold", langs), ("lab", "NotoSans-Black", langs), ("ja", "NotoSansJP-Bold", ["ja"]), ("jab", "NotoSansJP-Black", ["ja"]), ("sc", "NotoSansSC-Bold", ["zh_CN"]), ("scb", "NotoSansSC-Black", ["zh_CN"]), ("tc", "NotoSansTC-Bold", ["zh_TW"]), ("tcb", "NotoSansTC-Black", ["zh_TW"])):
    f = TTFont(root / f"fonts/{src}.ttf"); o = subset.Options(flavor="woff2", layout_features=["kern"]); s = subset.Subsetter(o); s.populate(text=used(ls)); s.subset(f); f.flavor = "woff2"; f.save(web / f"fonts/{file}.woff2")

# ---- 음악 ----
(web / "audio").mkdir(exist_ok=True); a = root / "audio"
def sound(name, *src): subprocess.run(["ffmpeg", "-loglevel", "error", "-y", *sum((["-i", str(a / f"{s}.ogg")] for s in src), []), "-filter_complex", f"amix=inputs={len(src)}:normalize=0", "-c:a", "aac", "-b:a", "80k", str(web / f"audio/{name}.m4a")], check=True)
sound("floor", "night_floor"); sound("beat", "night_drum", "night_tune"); sound("dawn", "dawn")

# ---- 규칙 변환과 묶기 ----
tmp = root / "build/web"; shutil.rmtree(tmp, ignore_errors=True)
subprocess.run(["dotnet", "publish", str(root / "web/Web.csproj"), "-c", "Release", "-o", str(tmp), "--nologo", "-v", "q"], check=True)
shutil.rmtree(out, ignore_errors=True); shutil.copytree(tmp / "wwwroot", out)
(out / "_headers").write_text("/_framework/*.wasm\n  Cache-Control: public, max-age=31536000, immutable\n/fonts/*\n  Cache-Control: public, max-age=604800\n/audio/*\n  Cache-Control: public, max-age=604800\n")
print("만든 폴더:", out, sum(f.stat().st_size for f in out.rglob("*") if f.is_file()) // 1024, "KB")
