using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 개발용. `-- --autoplay=폴더`로 실행하면 여러 시점의 진행을 차례로 플레이하며 장면을 사진으로 남긴다.
public partial class Autoplay : Node
{
    private static int _act;
    private readonly Main _m; private readonly string _dir;
    public Autoplay(Main m, string dir) { _m = m; _dir = dir; Name = "Autoplay"; }

    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_dir}/{name}.png"); var g = _m.Game;
        GD.Print($"shot {name}: {g.Mode} stage {g.Stage} night {g.Nights} people {g.Crowd.Count} lit {g.Lit} stars {g.StarBank}");
    }
    private void Mouse(Vector2 p) => Input.ParseInputEvent(new InputEventMouseMotion { Position = p * GetViewport().GetScreenTransform().Scale, GlobalPosition = p * GetViewport().GetScreenTransform().Scale });

    private async Task Play(string name, float until, bool buy = true)
    {
        var g = _m.Game; var size = GetViewport().GetVisibleRect().Size; bool shot = false;
        for (int round = 0; g.Mode == Mode.Play; round++)
        {
            float y = size.Y * (.2f + .055f * (round % 11));
            for (int i = 0; i <= 8 && g.Mode == Mode.Play; i++) { float x = (round % 2 == 0 ? i : 8 - i) / 8f; Mouse(new Vector2(size.X * (.12f + .66f * x), y)); await Frames(1); }
            if (buy) foreach (var u in Enum.GetValues<Upgrade>()) _m.Hud.OnBuy!(u);
            if (!shot && g.TimeLeft < g.NightLength * until) { shot = true; foreach (var k in Enum.GetValues<Skill>()) if (k != Skill.Siren) _m.Hud.OnSkill!(k); await Frames(5); await Shot(name); }
        }
    }

    /// 별을 budget만큼 싼 것부터 사 둔 진행
    private static Progress At(int stage, int nights, long stars, double budget)
    {
        var sky = new int[Constellation.Count];
        while (true)
        {
            var open = Constellation.All.Where(s => sky[(int)s.Id] < s.Max && (s.Parent is not { } p || sky[(int)p] > 0)).ToArray(); if (open.Length == 0) break;
            var pick = open.MinBy(s => Constellation.Cost(s.Id, sky[(int)s.Id]) * (s.Id == Star.Hand ? .45 : 1)); int c = Constellation.Cost(pick.Id, sky[(int)pick.Id]); if ((budget -= c) < 0) break;
            sky[(int)pick.Id]++;
        }
        return new(stage, nights, stars, sky, 40_000L * (stage + 1) * (stage + 1), 900 * (stage + 1), 3000 * (stage + 1), 2000);
    }

    public override async void _Ready()
    {
        var args = OS.GetCmdlineUserArgs(); await Frames(6); var g = _m.Game;
        if (args.Contains("--languages"))
        {
            if (_act == 0) { _act = 1; _m.Reload(At(3, 14, 900, 3000), false); return; }
            foreach (var l in Fonts.Locales) { Lang(l); _m.Hud.RefreshTitle(); await Frames(3); await Shot("t_" + l); }
            g.OpenSky(); foreach (var l in Fonts.Locales) { Lang(l); _m.Hud.OpenSky(); await Frames(20); await Shot("s_" + l); }
            _m.Hud.OnNext!(); await Frames(12);
            foreach (var l in Fonts.Locales) { Lang(l); _m.Hud.ModeChanged(); _m.Hud.Hint("HINT_GEN", 0); _m.Hud.Surge(new Vector2(800, 500), 1234); _m.Hud.Redraw(); await Frames(8); await Shot("p_" + l); }
            GetTree().Quit(); return;
        }
        // --act=2 처럼 시작할 막을 고를 수 있다
        if (_act == 0 && args.FirstOrDefault(a => a.StartsWith("--act=")) is { } from && from != "--act=0") { _act = from[^1] - '0'; _m.Reload(_act == 1 ? At(4, 21, 4000, 12000) : At(9, 49, 0, 1e9), _act == 2); return; }
        switch (_act++)
        {
            case 0:   // 첫 밤
                await Frames(90); await Shot("1_title"); _m.Hud.OnStart!(); await Frames(20); await Shot("2_start"); await Play("3_first", .35f); await Frames(45); await Shot("4_dawn");
                if (g.Mode != Mode.Dawn || g.Cleared) { GD.PrintErr("첫 밤이 새벽으로 끝나지 않았다"); GetTree().Quit(1); return; }
                foreach (var s in new[] { Star.Hand, Star.Hand, Star.Brush }) _m.Hud.OnLight!(s);
                _m.Hud.OnNext!(); await Frames(10); if (g.Mode != Mode.Play || g.Nights != 2) { GD.PrintErr("다음 밤이 시작되지 않았다"); GetTree().Quit(1); return; }
                _m.Hud.OnPause!(); await Frames(3); await Shot("5_pause"); _m.Reload(At(4, 21, 4000, 12000), false); break;
            case 1:   // 다섯 번째 동네
                await Frames(60); await Shot("6_title_mid"); g.OpenSky(); _m.Hud.OpenSky(); await Frames(25); await Shot("7_sky"); _m.Hud.OnNext!(); await Play("8_mid", .55f); await Frames(80); await Shot("9_after"); _m.Reload(At(9, 49, 0, 1e9), true); break;
            default:   // 마지막 동네와 엔딩
                await Play("a_last", .9f); while (g.Mode != Mode.Home || g.ModeTime < 6.5f) { for (int i = 0; i < 4; i++) g.Step(1 / 30f); await Frames(1); } await Shot("b_home");
                _m.Hud.OnChoose!(true); while (g.ModeTime < 6.5f) { for (int i = 0; i < 3; i++) g.Step(1 / 30f); await Frames(1); } await Shot("c_phones");
                _m.Hud.OnLeave!(); await Frames(45); await Shot("d_after"); GetTree().Quit(g.Ended ? 0 : 1); break;
        }
    }
    private static void Lang(string l) { Settings.Locale = l; Fonts.Use(l); TranslationServer.SetLocale(l); }
}
