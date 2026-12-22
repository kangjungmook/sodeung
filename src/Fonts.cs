using Godot;

namespace Sodeung;

/// 언어에 맞는 글꼴. 한국어 글꼴이 기본이고, 없는 글자는 뒤의 글꼴에서 찾는다.
public static class Fonts
{
    public static readonly string[] Locales = ["ko", "en", "ja", "zh_CN", "zh_TW", "es", "fr", "de", "pt_BR", "ru"];
    public static readonly FontVariation Body = new(), Title = new();
    private static readonly string[] Cjk = ["JP", "SC", "TC"];

    /// 컴퓨터 언어를 지원하면 그 언어로, 아니면 영어로 시작한다.
    public static string Guess()
    {
        string full = OS.GetLocale(), lang = OS.GetLocaleLanguage();
        if (lang == "zh") return full.Contains("TW") || full.Contains("HK") || full.Contains("MO") || full.Contains("Hant") ? "zh_TW" : "zh_CN";
        return Locales.FirstOrDefault(l => l.Split('_')[0] == lang) ?? "en";
    }

    public static void Use(string locale)
    {
        string? own = locale switch { "ja" => "JP", "zh_CN" => "SC", "zh_TW" => "TC", _ => null };
        Set(Body, "Bold", "IBMPlexSansKR-Bold", own); Set(Title, "Black", "BlackHanSans-Regular", own);
    }

    private static Font Load(string name) => GD.Load<Font>($"res://fonts/{name}.ttf");

    private static void Set(FontVariation f, string weight, string korean, string? own)
    {
        // 한자 모양은 나라마다 달라서 일본어와 중국어는 자기 글꼴을 먼저 쓴다
        var order = new List<string>();
        if (own != null) order.Add($"NotoSans{own}-{weight}");
        order.Add(korean); order.Add($"NotoSans-{weight}");
        order.AddRange(Cjk.Where(c => c != own).Select(c => $"NotoSans{c}-{weight}"));
        var fonts = order.Select(Load).ToArray();
        f.BaseFont = fonts[0]; f.Fallbacks = new Godot.Collections.Array<Font>(fonts.Skip(1));
    }
}
