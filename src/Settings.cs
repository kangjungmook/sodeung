using Godot;
using Sodeung.Core;
using FileAccess = Godot.FileAccess;
using System.Text.Json;

namespace Sodeung;

/// 설정과 진행 저장. 저장은 임시 파일에 쓴 뒤 바꿔치기해서 도중에 꺼져도 깨지지 않는다.
public static class Settings
{
    private const string ConfigPath = "user://settings.cfg", SavePath = "user://save.json";
    private const int Version = 2;
    public static float Volume = .7f, Music = .7f;
    public static bool Fullscreen, Calm;
    public static string Locale = "ko";

    private sealed record SaveFile(int Version, Progress Progress);

    private static bool _loaded;
    public static void Load()
    {
        if (_loaded) return; _loaded = true;
        var c = new ConfigFile();
        AudioServer.AddBus(); AudioServer.SetBusName(AudioServer.BusCount - 1, "Music"); AudioServer.SetBusSend(AudioServer.BusCount - 1, "Master");
        Locale = Fonts.Guess();
        if (c.Load(ConfigPath) == Error.Ok)
        {
            Volume = Mathf.Clamp((float)c.GetValue("audio", "volume", Volume), 0, 1);
            Music = Mathf.Clamp((float)c.GetValue("audio", "music", Music), 0, 1);
            Fullscreen = (bool)c.GetValue("video", "fullscreen", false);
            Calm = (bool)c.GetValue("video", "calm", false);
            string saved = (string)c.GetValue("game", "locale", Locale); if (Fonts.Locales.Contains(saved)) Locale = saved;
        }
        Apply();
    }

    public static void Store()
    {
        var c = new ConfigFile();
        c.SetValue("audio", "volume", Volume); c.SetValue("audio", "music", Music); c.SetValue("video", "fullscreen", Fullscreen);
        c.SetValue("video", "calm", Calm); c.SetValue("game", "locale", Locale);
        c.Save(ConfigPath);
        Apply();
    }

    private static void Apply()
    {
        int bus = AudioServer.GetBusIndex("Master");
        AudioServer.SetBusMute(bus, Volume <= 0);
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(.0001f, Volume * Volume)));
        bus = AudioServer.GetBusIndex("Music"); AudioServer.SetBusMute(bus, Music <= 0); AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(.0001f, Music * Music)));
        Fonts.Use(Locale); TranslationServer.SetLocale(Locale);
        if (DisplayServer.GetName() == "headless") return;
        var want = Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        var mode = DisplayServer.WindowGetMode();
        if (mode != want && !(want == DisplayServer.WindowMode.Windowed && mode == DisplayServer.WindowMode.Maximized)) DisplayServer.WindowSetMode(want);
    }

    public static bool SaveProgress(Progress p)
    {
        using (var f = FileAccess.Open(SavePath + ".tmp", FileAccess.ModeFlags.Write))
        {
            if (f == null || !f.StoreString(JsonSerializer.Serialize(new SaveFile(Version, p)))) return false;
        }
        if (FileAccess.FileExists(SavePath)) DirAccess.RenameAbsolute(SavePath, SavePath + ".bak");
        return DirAccess.RenameAbsolute(SavePath + ".tmp", SavePath) == Error.Ok;
    }

    public static Progress? LoadProgress()
    {
        foreach (var path in new[] { SavePath, SavePath + ".bak" })
        {
            if (!FileAccess.FileExists(path)) continue;
            try
            {
                var s = JsonSerializer.Deserialize<SaveFile>(FileAccess.GetFileAsString(path));
                if (s is { Version: Version, Progress: not null }) return s.Progress;
            }
            catch (JsonException e) { GD.PushWarning($"저장 파일을 읽지 못해 예비 파일을 확인합니다: {e.Message}"); }
        }
        return null;
    }
}
