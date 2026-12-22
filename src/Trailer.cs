using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 홍보 영상용 촬영. tools/make_trailer.sh가 `-- --trailer=장면번호`로 한 장면씩 녹화한다. 실제 규칙과 실제 화면만 쓴다.
public partial class Trailer : CanvasLayer
{
    private const float Beat = 60f / 108;
    private readonly Main _m; private readonly int _scene; private readonly bool _still;
    private readonly Control _text = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Pointer? _pointer;
    public Trailer(Main m, int scene, bool still) { _m = m; _scene = scene; _still = still; Name = "Autoplay"; Layer = 50; }

    /// 장면마다 쓸 진행 상태
    public static Progress For(int scene) => scene switch
    {
        1 => new(0, 1, 0, Levels(4, 1)), 2 => new(0, 0), 3 => new(6, 40, 0, Levels(24, 7)), 4 => new(9, 50, 0, Levels(24, 99)), _ => new(0, 0),
    };
    private static int[] Levels(int hand, int rest) => Constellation.All.Select(s => Math.Min(s.Max, s.Id == Star.Hand ? hand : rest)).ToArray();

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    private void Mouse(Vector2 p) { if (_pointer != null) _pointer.Position = p; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); }
    private Vector2 See(Vector3 v) => _m.Rig.UnprojectPosition(v);

    /// 자막 한 줄. 노란 판은 힘줄 말에만 쓴다.
    private void Say(string text, float y, int size, bool punch, float after = 0, float until = 99)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, Visible = false };
        l.AddThemeFontOverride("font", Fonts.Title); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", punch ? Hud.Ink : Hud.Paper);
        var box = new StyleBoxFlat { BgColor = punch ? Hud.Lamp : Hud.Ink, BorderColor = Hud.Ink, ContentMarginLeft = 34, ContentMarginRight = 34, ContentMarginTop = 14, ContentMarginBottom = 18 }; box.SetBorderWidthAll(6); if (punch) { box.BorderWidthRight = 16; box.BorderWidthBottom = 16; }
        l.AddThemeStyleboxOverride("normal", box); _text.AddChild(l); l.ResetSize(); l.Position = new Vector2(540 - l.Size.X / 2, y); l.PivotOffset = l.Size / 2;
        var t = CreateTween(); if (after > 0) t.TweenInterval(after);
        t.TweenCallback(Callable.From(() => { l.Visible = true; l.Scale = Vector2.One * 1.35f; })); t.TweenProperty(l, "scale", Vector2.One, .16).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        if (until < 50) { t.TweenInterval(until - after - .16f); t.TweenCallback(Callable.From(l.QueueFree)); }
    }

    /// 화면 밖에서 미리 플레이한다.
    private static void Warm(Game g, Func<bool> done, int every = 4)
    {
        int c = 0;
        for (int f = 0; f < 6000 && !done(); f++)
        {
            if (f % every == 0)
                for (int tries = 0; tries < 300; tries++)
                {
                    var b = g.City.Buildings[(c * 37) % g.City.Buildings.Count]; int id = b.Windows.FindIndex(i => g.City.Windows[i].On); if (id < 0) { c++; continue; }
                    var w = g.City.Windows[b.Windows[id]]; g.SweepRay(w.X + w.Nx * .25f, w.Y, w.Z + w.Nz * .25f, -w.Nx, 0, -w.Nz); if (f % 40 == 0) c++; break;
                }
            g.Step(1 / 30f);
        }
        g.Events.Clear();
    }

    public override async void _Ready()
    {
        AddChild(_text); _text.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var g = _m.Game; _m.Hud.Clean(); AudioServer.SetBusMute(AudioServer.GetBusIndex("Music"), true); float length = 0; Func<int, float, Task>? act = null;
        if (_scene <= 4) { _m.Hud.OnStart!(); g.Events.Clear(); AddChild(_pointer = new Pointer()); }
        switch (_scene)
        {
            case 1:
            {
                // 큰 건물 하나를 가까이서 쓴다
                var b = g.City.Buildings.Where(b => b.W > 14 && b.Top > 26).OrderByDescending(b => b.Z + b.X * .5f).First(); var look = new Vector3(b.X, b.Top * .52f, b.Z + b.D / 2); _m.Rig.Shot = (look, 25);
                length = Beat * 5; Say("이거 스팀에선 유료다", 330, 92, false); Say("지금은 공짜", 480, 150, true, 1.35f);
                act = (f, t) =>
                {
                    float k = Mathf.Min(t / (length * .8f), 1) * 7; int row = Mathf.Min((int)k, 6); float x = k - row; if (row % 2 == 1) x = 1 - x;
                    Mouse(See(new Vector3(b.X + (x - .5f) * b.W * .96f, Mathf.Lerp(b.Top - 2, b.Base + 3, (row + (k - row) * .5f) / 6.5f), b.Z + b.D / 2))); return Task.CompletedTask;
                };
                break;
            }
            case 2:
                _m.Rig.Shot = (new Vector3(4, 4, 6), 62); Warm(g, () => g.TimeLeft < Beat * 6 + .5f); length = Beat * 6;
                Say("첫 판은 아무도 못 깬다", 330, 88, false); AddChild(new Countdown(g)); act = (f, t) => { Zigzag(t, 1.1f); return Task.CompletedTask; };
                break;
            case 3:
                _m.Rig.Shot = (new Vector3(0, 4, 10), 88); Warm(g, () => g.TimeLeft < g.NightLength - .6f, 30); length = Beat * 7; int used = 0;
                Say("근데 환생할수록", 330, 92, false); Say("이렇게 된다", 480, 140, true, 1.25f);
                act = (f, t) =>
                {
                    Zigzag(t, .8f); if (t > Beat * (1 + used * 1.5f) && used < 4 && t > .9f) _m.Hud.OnSkill!(new[] { Skill.Lightning, Skill.Emp, Skill.Fever, Skill.Siren }[used++]); return Task.CompletedTask;
                };
                break;
            case 4:
                _m.Rig.Shot = (new Vector3(0, 4, 20), 100); Warm(g, () => g.Lit < g.Goal + 260 || g.TimeLeft < 4, 3); length = 7.5f; bool fired = false;
                act = (f, t) =>
                {
                    if (g.Mode == Mode.Play && t < Beat) Zigzag(t, 1); else if (!fired) { fired = true; g.ForceFinale(); _pointer!.Visible = false; }
                    if (t > 2.4f)
                    {
                        // 켜진 창문 하나로 천천히 다가간다
                        float k = Mathf.SmoothStep(0, 1, Mathf.Clamp((t - 2.4f) / 4.7f, 0, 1)); var home = new Vector3(g.City.HomeX, g.City.HomeY, g.City.HomeZ);
                        _m.Rig.Shot = (new Vector3(0, 4, 20).Lerp(home, Mathf.Min(1, k * 1.25f)), Mathf.Lerp(100, 13, Mathf.Sqrt(k)));
                    }
                    return Task.CompletedTask;
                };
                Say("도시를 다 껐는데", 330, 92, false, 1.3f, 5.9f); Say("하나가 안 꺼진다", 480, 118, true, 3.2f, 5.9f); Say("누구 방일까?", 400, 130, true, 6.0f);
                break;
            default:
                _m.Hud.Visible = false; length = 5.2f; AddChild(new EndCard()); MoveChild(_text, -1); break;
        }
        for (int i = 0; i < 6; i++) { if (act != null) await act(0, 0); await Frame(); }
        g.Events.Clear(); GD.Print($"ACTION {Engine.GetFramesDrawn()} LENGTH {length}"); float now = 0; int n = Mathf.RoundToInt(length * 30);
        for (int f = 0; f < n; f++, now += 1 / 30f)
        {
            if (act != null) await act(f, now); await Frame();
            if (_still && f % (n / 3) == n / 6) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng($"/tmp/trailer/still_{_scene}_{f:000}.png"); }
        }
        GD.Print($"CUT {Engine.GetFramesDrawn()} {g.Mode} lit {g.Lit} people {g.Crowd.Count}"); GetTree().Quit();
    }

    private void Zigzag(float t, float speed) { float k = t * speed * 3; int row = (int)k; float x = k - row; if (row % 2 == 1) x = 1 - x; Mouse(new Vector2(Mathf.Lerp(90, 990, x), 760 + (row * 170 + (k - row) * 170) % 900)); }

    /// 어디를 쓰는지 보이게 하는 큰 커서
    private partial class Pointer : Control
    {
        public override void _Draw()
        {
            Vector2[] p = [new(0, 0), new(0, 74), new(18, 58), new(31, 88), new(46, 81), new(33, 52), new(56, 50)];
            DrawPolyline([.. p, p[0], p[1]], Hud.Paper, 20); DrawPolyline([.. p, p[0], p[1]], Hud.Ink, 10); DrawColoredPolygon(p, Hud.Lamp);
        }
    }

    /// 새벽까지 남은 진짜 시간과 남은 불
    private partial class Countdown(Game g) : Control
    {
        public override void _Process(double dt) => QueueRedraw();
        public override void _Draw()
        {
            string s = Mathf.Max(0, g.TimeLeft).ToString("0.0") + "초"; float w = Fonts.Title.GetStringSize(s, HorizontalAlignment.Left, -1, 170).X; var at = new Vector2(540 - w / 2, 640);
            DrawStringOutline(Fonts.Title, at, s, HorizontalAlignment.Left, -1, 170, 44, Hud.Ink); DrawString(Fonts.Title, at, s, HorizontalAlignment.Left, -1, 170, g.TimeLeft % .5f > .25f ? Hud.Lamp : Hud.Paper);
            string r = $"남은 불 {g.Lit - g.Goal:N0}개"; float v = Fonts.Title.GetStringSize(r, HorizontalAlignment.Left, -1, 58).X; DrawStringOutline(Fonts.Title, new Vector2(540 - v / 2, 730), r, HorizontalAlignment.Left, -1, 58, 26, Hud.Ink); DrawString(Fonts.Title, new Vector2(540 - v / 2, 730), r, HorizontalAlignment.Left, -1, 58, Hud.Paper);
        }
    }

    /// 마지막 화면: 캄캄한 벽에 창문 하나. 끝에서 창문이 켜진 첫 장면으로 이어진다.
    private partial class EndCard : Control
    {
        private float _t;
        public override void _Process(double dt) { _t += (float)dt; QueueRedraw(); }
        private void Mid(string s, float y, int size, Color c) { float w = Fonts.Title.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; DrawString(Fonts.Title, new Vector2(540 - w / 2, y), s, HorizontalAlignment.Left, -1, size, c); }
        public override void _Draw()
        {
            DrawRect(new Rect2(0, 0, 1080, 1920), Hud.Ink);
            for (int i = 0; i < 6; i++) for (int j = 0; j < 9; j++) if (!(j is 2 or 3 or 4 or 5 or 6 && i is > 0 and < 5) ) DrawRect(new Rect2(60 + i * 168, 70 + j * 205, 112, 140), Hud.Ink.Lightened(.09f));
            Mid("소등", 690, 330, Hud.Paper);
            var w = new Rect2(484, 770, 112, 140); DrawRect(w, Hud.Lamp); DrawRect(w, Hud.Paper, false, 6); DrawLine(new Vector2(540, 770), new Vector2(540, 910), Hud.Ink, 6);
            // 창가에 선 사람
            DrawCircle(new Vector2(566, 848), 13, Hud.Ink); DrawRect(new Rect2(551, 864, 30, 44), Hud.Ink);
            if (_t > .2f) Mid("스팀 나오면 유료", 1030, 78, new Color(Hud.Paper, .8f));
            if (_t > 1.65f)
            {
                // 댓글 창처럼 생긴 판에 글자가 찍힌다
                Mid("댓글에", 1150, 72, Hud.Paper); DrawRect(new Rect2(190, 1185, 700, 190), Hud.Lamp);
                string typed = _t > 2.75f ? "“소등”" : _t > 2.55f ? "“소" : _t % .5f > .25f ? "|" : ""; Mid(typed, 1325, 128, Hud.Ink);
            }
            if (_t > 3.5f) Mid("남기면 링크 보내 줄게", 1475, 72, Hud.Paper);
        }
    }
}
