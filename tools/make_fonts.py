"""번역에 실제로 쓰인 글자만 담은 작은 글꼴을 만든다. text.csv를 고친 뒤 다시 실행한다.

pip install fonttools
python tools/make_fonts.py <NotoSans, NotoSansJP, NotoSansSC, NotoSansTC .ttf가 있는 폴더>
"""
import csv, sys
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

root, src = Path(__file__).parent.parent, Path(sys.argv[1])
rows = list(csv.reader(open(root / "translations/text.csv", encoding="utf-8")))
names = "".join(rows[[r[0] for r in rows].index("LANG_NAME")][1:])
basic = "".join(map(chr, range(0x20, 0x17F))) + "".join(map(chr, range(0x400, 0x460))) + "’…·×–★→—"
fonts = {"NotoSans": [], "NotoSansJP": ["ja"], "NotoSansSC": ["zh_CN"], "NotoSansTC": ["zh_TW"]}
for font, locales in fonts.items():
    text = names + (basic if not locales else "".join(chr(c) for c in range(0x20, 0x7F)))
    text += "".join(r[rows[0].index(l)] for l in locales for r in rows[1:])
    for label, weight in (("Bold", 700), ("Black", 900)):
        f = TTFont(src / f"{font}.ttf")
        axes = {a.axisTag for a in f["fvar"].axes}
        f = instantiateVariableFont(f, {"wght": weight, **({"wdth": 100} if "wdth" in axes else {})})
        s = subset.Subsetter(subset.Options(layout_features=["kern", "locl", "ccmp", "mark"], notdef_outline=True))
        s.populate(text=text); s.subset(f)
        out = root / f"fonts/{font}-{label}.ttf"
        f.save(out); print(out.name, out.stat().st_size // 1024, "KB")
