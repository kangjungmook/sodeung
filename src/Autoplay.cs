using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 개발용. `-- --autoplay=폴더`로 실행하면 스스로 한 밤을 플레이하며 장면을 사진으로 남긴다.
public partial class Autoplay : Node
{
    private readonly Main _m; private readonly string _dir;
    public Autoplay(Main m, string dir) { _m = m; _dir = dir; Name = "Autoplay"; }

    private async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    private async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_dir}/{name}.png");
        GD.Print($"shot {name}: people {_m.Game.Crowd.Count}, lit {_m.Game.Lit}");
    }

    private void Mouse(Vector2 p) => Input.ParseInputEvent(new InputEventMouseMotion { Position = p * GetViewport().GetScreenTransform().Scale, GlobalPosition = p * GetViewport().GetScreenTransform().Scale });

    public override async void _Ready()
    {
        var g = _m.Game; await Frames(8); await Shot("1_title");
        if (OS.GetCmdlineUserArgs().Contains("--languages"))
        {
            foreach (var l in Fonts.Locales) { Settings.Locale = l; Fonts.Use(l); TranslationServer.SetLocale(l); _m.Hud.RefreshTitle(); await Frames(3); await Shot("t_" + l); }
            _m.Hud.OnStart!(); g.Load(new Progress(2, 500, [2, 1, 3])); await Frames(12);
            foreach (var l in Fonts.Locales) { Settings.Locale = l; Fonts.Use(l); TranslationServer.SetLocale(l); _m.Hud.Hint("HINT_KEEP", 0); _m.Hud.Surge(new Vector2(800, 500), 1234); _m.Hud.Redraw(); await Frames(14); await Shot("p_" + l); }
            GetTree().Quit(); return;
        }
        _m.Hud.OnStart!(); await Frames(50); await Shot("2_play");
        var size = GetViewport().GetVisibleRect().Size; bool surged = false, mid = false; int turn = 0;
        for (int round = 0; round < 400 && g.Mode == Mode.Play; round++)
        {
            float y = size.Y * (.18f + .055f * (round % 12));
            for (int i = 0; i <= 8 && g.Mode == Mode.Play; i++)
            {
                float x = (round % 2 == 0 ? i : 8 - i) / 8f; Mouse(new Vector2(size.X * (.16f + .68f * x), y)); await Frames(1);
            }
            if (!surged && g.Surges > 0) { surged = true; await Frames(5); await Shot("3_surge"); }
            if (!mid && g.Lit < g.City.TotalLit * .45f) { mid = true; await Shot("4_half"); }
            foreach (var u in Enum.GetValues<Upgrade>()) _m.Hud.OnBuy!(u);
            if (++turn % 12 == 0) _m.Rig.Turn(1);
        }
        GD.Print($"night {g.Now:0}s mode {g.Mode} levels {string.Join('/', g.Levels)}");
        while (g.Mode != Mode.Home || g.ModeTime < 6.5f) { for (int i = 0; i < 4; i++) g.Step(1 / 30f); await Frames(1); } await Shot("5_home");
        _m.Hud.OnChoose!(true); while (g.ModeTime < 6.5f) { for (int i = 0; i < 3; i++) g.Step(1 / 30f); await Frames(1); } await Shot("6_phones");
        _m.Hud.OnNext!(); await Frames(60); _m.Hud.OnPause!(); await Frames(3); await Shot("7_pause");
        GetTree().Quit(g.Night == 2 && g.Lit > 0 ? 0 : 1);
    }
}
