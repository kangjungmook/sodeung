using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 숫자를 언어에 맞게 짧게 쓴다. 한국어·일본어·중국어는 만 단위, 나머지는 천 단위로 끊는다.
public static class Num
{
    public static string Of(double v)
    {
        var units = TranslationServer.Translate("NUM_UNITS").ToString().Split(','); bool east = units[0] != "K"; double step = east ? 1e4 : 1e3;
        if (Math.Abs(v) < (east ? 1e5 : 1e5)) return Math.Floor(v + 1e-6).ToString("N0");
        int i = -1; while (Math.Abs(v) >= step && i < units.Length - 1) { v /= step; i++; }
        return v.ToString(v < 100 ? "0.#" : "N0") + units[i];
    }

    /// 별의 효과를 사람이 읽는 값으로
    public static string Effect(Star s, int level)
    {
        float v = Constellation.Value(s, level); string Sec(float x) => string.Format(TranslationServer.Translate("SECONDS").ToString(), x.ToString("0.##")); string Pct(float x) => (x * 100).ToString("0.#") + "%";
        return s switch
        {
            Star.Time or Star.Fever or Star.Overtime => Sec(v),
            Star.Chain or Star.Gold or Star.Siren or Star.Fuse or Star.Echo => Pct(v),
            Star.Cheap or Star.Cooldown or Star.Dark => "-" + Pct(1 - v),
            Star.Start => Of(v),
            Star.Brush or Star.Reach or Star.Emp => v.ToString("0.#"),
            Star.Drone or Star.Lightning => v.ToString("0"),
            _ => "×" + (v < 100 ? v.ToString("0.##") : Of(v)),
        };
    }
}
