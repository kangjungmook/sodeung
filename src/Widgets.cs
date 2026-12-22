using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 두꺼비집 스위치 하나. 살 수 있으면 노란 불이 들어오고, 누르면 레버가 딸깍 올라간다.
public partial class Breaker : BaseButton
{
    public Upgrade Upgrade { get; init; }
    public string Key { get; init; } = "";
    private int _level; private float _cost; private bool _max, _open = true;
    private float _throw;

    public Breaker() { CustomMinimumSize = new Vector2(344, 104); FocusMode = FocusModeEnum.All; ActionMode = ActionModeEnum.Press; MouseDefaultCursorShape = CursorShape.PointingHand; }

    public void Set(int level, float cost, bool max, bool can, bool open)
    {
        if (level > _level) { _throw = 1; }
        if (_level == level && _cost == cost && _max == max && Disabled == !can && _open == open) return;
        (_level, _cost, _max, Disabled, _open) = (level, cost, max, !can, open); QueueRedraw();
    }

    public override void _Process(double dt) { if (_throw > 0) { _throw = Mathf.Max(0, _throw - (float)dt * 4); QueueRedraw(); } }

    public override void _Draw()
    {
        Color ink = Hud.Ink, paper = Hud.Paper, lamp = Hud.Lamp; bool can = !Disabled;
        DrawRect(new Rect2(0, 0, Size.X, Size.Y), IsHovered() && can ? new Color("fff0c2") : paper);
        DrawLine(new Vector2(0, Size.Y), Size, ink, 3);
        if (!_open)
        {
            DrawRect(new Rect2(0, 0, Size.X, Size.Y), ink.Lightened(.12f)); DrawLine(new Vector2(0, Size.Y), Size, ink, 3); var g = paper.Darkened(.35f);
            DrawRect(new Rect2(30, 48, 30, 24), g); DrawArc(new Vector2(45, 48), 10, Mathf.Pi, Mathf.Tau, 12, g, 5);
            string t = Tr("LOCKED"); int fs = 23; while (fs > 15 && Fonts.Body.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X > Size.X - 104) fs--;
            DrawString(Fonts.Body, new Vector2(92, 60), t, HorizontalAlignment.Left, Size.X - 100, fs, g); return;
        }
        // 스위치 몸통과 레버
        var body = new Rect2(16, 10, 60, 82);
        DrawRect(body, ink);
        float up = can ? 1 : 0; if (_throw > 0) up = 1 - Mathf.Sin(_throw * Mathf.Pi);
        var lever = new Rect2(body.Position + new Vector2(10, Mathf.Lerp(42, 8, up)), new Vector2(40, 32));
        DrawRect(lever, can ? lamp : paper.Darkened(.25f));
        for (int i = 0; i < 3; i++) DrawLine(lever.Position + new Vector2(8, 9 + i * 7), lever.Position + new Vector2(32, 9 + i * 7), ink, 3);
        // 이름, 값
        float x = 92, w = Size.X - x - 12; string name = Tr(Key), cost = _max ? Tr("MAXED") : Num.Of(_cost);
        int size = 27; while (size > 17 && Fonts.Body.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > w) size--;
        DrawString(Fonts.Body, new Vector2(x, 33), name, HorizontalAlignment.Left, w, size, ink);
        if (!_max) Bolt(new Vector2(x + 8, 54), can ? ink : Hud.Soft);
        DrawString(Fonts.Body, new Vector2(x + (_max ? 0 : 24), 63), cost, HorizontalAlignment.Left, w, 25, can ? ink : Hud.Soft);
        // 단계: 켜진 창문 칸
        for (int i = 0; i < 10; i++)
        {
            var r = new Rect2(x + i * 21, 74, 15, 17); int filled = _level <= 10 ? _level : 10;
            DrawRect(r, i < filled ? lamp : paper); DrawRect(r, ink, false, 2.5f);
        }
        if (_level > 10) DrawString(Fonts.Body, new Vector2(Size.X - 70, 63), "Lv" + _level, HorizontalAlignment.Left, -1, 22, ink);
        if (HasFocus()) DrawRect(new Rect2(4, 4, Size.X - 8, Size.Y - 9), lamp, false, 5);
    }

    private void Bolt(Vector2 c, Color color) => DrawColoredPolygon([c + new Vector2(3, -12), c + new Vector2(-8, 3), c + new Vector2(-1, 3), c + new Vector2(-3, 12), c + new Vector2(8, -3), c + new Vector2(1, -3)], color);
}

/// 남은 불빛을 작은 창문들로 보여준다. 끌수록 한 칸씩 먹색이 된다.
public partial class WindowGauge : Control
{
    private const int Cols = 16, Rows = 2;
    private int _on = Cols * Rows;
    public WindowGauge() { CustomMinimumSize = new Vector2(Cols * 21, Rows * 25); MouseFilter = MouseFilterEnum.Ignore; }
    public void Set(float ratio) { int n = Mathf.CeilToInt(ratio * Cols * Rows); if (n != _on) { _on = n; QueueRedraw(); } }
    public override void _Draw()
    {
        for (int i = 0; i < Cols * Rows; i++)
        {
            int order = i * 13 % (Cols * Rows); var r = new Rect2(i % Cols * 21, i / Cols * 25, 16, 20);
            DrawRect(r.Grow(2.5f), Hud.Paper); DrawRect(r, order < _on ? Hud.Lamp : Hud.Ink); DrawRect(r, Hud.Ink, false, 2.5f);
        }
    }
}

/// 커서를 도는 열두 개의 퓨즈. 다 차면 과부하가 터진다.
public partial class FuseRing : Control
{
    private float _v;
    public FuseRing() { MouseFilter = MouseFilterEnum.Ignore; }
    public void Set(float v, Vector2 at) { Position = at; Visible = v > .01f; if (Mathf.Abs(v - _v) > .002f) { _v = v; QueueRedraw(); } }
    public override void _Draw()
    {
        for (int i = 0; i < 12; i++)
        {
            var d = Vector2.FromAngle(i / 12f * Mathf.Tau - Mathf.Pi / 2); float on = Mathf.Clamp(_v * 12 - i, 0, 1), len = 12 + 10 * on;
            DrawLine(d * 46, d * (46 + len), Hud.Ink, 13); DrawLine(d * 48, d * (44 + len), on > 0 ? Hud.Lamp : Hud.Paper, 7);
        }
    }
}

/// 만화 효과음 말풍선. 뾰족뾰족한 폭발 모양이다.
public partial class Burst : Control
{
    private readonly string _text; private readonly int _size; private readonly bool _big; private readonly Vector2 _half; private readonly float[] _spike;
    public Burst(string text, bool big)
    {
        _text = text; _big = big; _size = big ? 68 : 32; MouseFilter = MouseFilterEnum.Ignore;
        _half = (big ? Fonts.Title : Fonts.Body).GetStringSize(text, HorizontalAlignment.Left, -1, _size) / 2;
        _spike = Enumerable.Range(0, 28).Select(i => (i % 2 == 0 ? 1.42f : 1.10f) + (float)GD.RandRange(-.06, .10)).ToArray();
    }
    public Vector2 Half => _half + (_big ? new Vector2(70, 40) : Vector2.One * 6);
    public override void _Draw()
    {
        var font = _big ? Fonts.Title : Fonts.Body; var at = new Vector2(-_half.X, font.GetAscent(_size) - _half.Y);
        if (!_big) { DrawStringOutline(font, at, _text, HorizontalAlignment.Left, -1, _size, 12, Hud.Paper); DrawString(font, at, _text, HorizontalAlignment.Left, -1, _size, Hud.Ink); return; }
        Vector2[] Ring(float grow) => Enumerable.Range(0, 28).Select(i => { var d = Vector2.FromAngle(i / 28f * Mathf.Tau); return d * _spike[i] * new Vector2(_half.X * 1.04f + 6, _half.Y * 1.25f + _half.X * .10f) + d * grow; }).ToArray();
        DrawColoredPolygon(Ring(18).Select(p => p + new Vector2(8, 10)).ToArray(), Hud.Ink); DrawColoredPolygon(Ring(16), Hud.Ink); DrawColoredPolygon(Ring(10), Hud.Lamp);
        DrawString(font, at, _text, HorizontalAlignment.Left, -1, _size, Hud.Ink);
    }
}

/// 필살기. 유리 퓨즈처럼 생겼고 다시 쓸 수 있을 때까지 아래에서 노랗게 찬다.
public partial class FuseSkill : BaseButton
{
    public Skill Skill { get; init; }
    private float _fill; private bool _open; private float _pop;
    public FuseSkill() { CustomMinimumSize = new Vector2(104, 136); FocusMode = FocusModeEnum.None; ActionMode = ActionModeEnum.Press; MouseDefaultCursorShape = CursorShape.PointingHand; }
    public void Set(bool open, float fill)
    {
        if (open && fill >= 1 && _fill < 1) _pop = 1;
        if (_open == open && Mathf.Abs(_fill - fill) < .004f) return;
        (_open, _fill) = (open, fill); Disabled = !open || fill < 1; QueueRedraw();
    }
    public override void _Process(double dt) { if (_pop > 0) { _pop = Mathf.Max(0, _pop - (float)dt * 3); QueueRedraw(); } }
    public override void _Draw()
    {
        Color ink = Hud.Ink, paper = Hud.Paper, lamp = Hud.Lamp; float w = Size.X, g = _pop * 6;
        DrawRect(new Rect2(14, 0, w - 28, 22), ink); DrawRect(new Rect2(14, 112, w - 28, 22), ink);
        var glass = new Rect2(4, 18, w - 8, 96).Grow(g); DrawRect(glass, ink); glass = glass.Grow(-5);
        DrawRect(glass, _open ? paper : ink.Lightened(.18f));
        if (!_open) { DrawRect(new Rect2(w / 2 - 13, 62, 26, 21), paper.Darkened(.3f)); DrawArc(new Vector2(w / 2, 62), 9, Mathf.Pi, Mathf.Tau, 12, paper.Darkened(.3f), 4); return; }
        float h = glass.Size.Y * Mathf.Min(1, _fill); DrawRect(new Rect2(glass.Position.X, glass.End.Y - h, glass.Size.X, h), _fill >= 1 ? lamp : lamp.Lightened(.45f));
        Icon(new Vector2(w / 2, 66), _fill >= 1 ? ink : Hud.Soft);
        var key = new[] { "Q", "W", "E", "R" }[(int)Skill]; DrawString(Fonts.Body, new Vector2(w / 2 - 7, 131), key, HorizontalAlignment.Left, -1, 20, paper);
    }
    private void Icon(Vector2 c, Color k)
    {
        Vector2 P(float x, float y) => c + new Vector2(x, y);
        switch (Skill)
        {
            case Skill.Lightning: DrawColoredPolygon([P(8, -34), P(-20, 6), P(-3, 6), P(-8, 34), P(20, -8), P(3, -8)], k); break;
            case Skill.Fever: for (int i = 0; i < 3; i++) DrawPolyline([P(-20, 24 - i * 17), P(0, 6 - i * 17), P(20, 24 - i * 17)], k, 8); break;
            case Skill.Emp: DrawCircle(c, 8, k); DrawArc(c, 19, 0, Mathf.Tau, 28, k, 5, true); DrawArc(c, 31, 0, Mathf.Tau, 36, k, 5, true); break;
            default: DrawColoredPolygon([P(-30, -8), P(-16, -8), P(4, -24), P(4, 24), P(-16, 8), P(-30, 8)], k); for (int i = 0; i < 2; i++) DrawArc(P(6, 0), 14 + i * 13, -.8f, .8f, 14, k, 5, true); break;
        }
    }
}

/// 새벽까지 남은 시간. 밤이 줄어들며 달이 왼쪽에서 오른쪽으로 진다.
public partial class NightClock : Control
{
    private float _left = 1, _sec = 60; private bool _hurry;
    public NightClock() { CustomMinimumSize = new Vector2(520, 92); MouseFilter = MouseFilterEnum.Ignore; }
    public void Set(float sec, float length) { _sec = Mathf.Max(0, sec); _left = Mathf.Clamp(sec / length, 0, 1); _hurry = sec < 8; QueueRedraw(); }
    public override void _Draw()
    {
        var bar = new Rect2(0, 60, Size.X, 26); DrawRect(bar.Grow(4), Hud.Paper); DrawRect(bar, Hud.Paper); float w = bar.Size.X * _left;
        DrawRect(new Rect2(bar.End.X - w, bar.Position.Y, w, bar.Size.Y), _hurry && _sec % .5f > .25f ? Hud.Lamp : Hud.Ink); DrawRect(bar, Hud.Ink, false, 5);
        var m = new Vector2(bar.End.X - w, bar.GetCenter().Y); DrawCircle(m, 21, Hud.Ink, true, -1, true); DrawCircle(m, 16, Hud.Lamp, true, -1, true); DrawCircle(m + new Vector2(8, -5), 13, Hud.Ink, true, -1, true);
        string t = _sec < 10 ? _sec.ToString("0.0") : Mathf.CeilToInt(_sec).ToString(); int fs = _hurry ? 60 : 50; float tw = Fonts.Title.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X; var at = new Vector2(Size.X / 2 - tw / 2, 46);
        DrawStringOutline(Fonts.Title, at, t, HorizontalAlignment.Left, -1, fs, 14, Hud.Paper); DrawString(Fonts.Title, at, t, HorizontalAlignment.Left, -1, fs, Hud.Ink);
    }
}

/// 동네 열 곳의 노선도. 끝낸 역은 먹색, 지금 역은 노란색, 종점은 내 방이다.
public partial class Route : Control
{
    private readonly int _stage; private readonly bool _dark;
    public Route(int stage, bool dark, float width) { _stage = stage; _dark = dark; CustomMinimumSize = new Vector2(width, 96); MouseFilter = MouseFilterEnum.Ignore; }
    public static string Station(int stage) => stage < Balance.Stages ? TranslationServer.Translate("S" + (stage + 1)).ToString() : string.Format(TranslationServer.Translate("S_ENDLESS").ToString(), stage - Balance.Stages + 1);
    public override void _Draw()
    {
        Color ink = _dark ? Hud.Paper : Hud.Ink, back = _dark ? Hud.Ink : Hud.Paper; int n = Balance.Stages; float x0 = 26, step = (Size.X - 52) / (n - 1), y = 30;
        DrawLine(new Vector2(x0, y), new Vector2(x0 + step * (n - 1), y), new Color(ink, .35f), 10); if (_stage > 0) DrawLine(new Vector2(x0, y), new Vector2(x0 + step * Mathf.Min(_stage, n - 1), y), ink, 10);
        for (int i = 0; i < n; i++)
        {
            var c = new Vector2(x0 + i * step, y); bool now = i == _stage; float r = now ? 21 : 14;
            DrawCircle(c, r + 5, ink, true, -1, true); DrawCircle(c, r, now ? Hud.Lamp : i < _stage ? ink : back, true, -1, true);
            if (i == n - 1 && !now) DrawRect(new Rect2(c - new Vector2(6, 7), new Vector2(12, 14)), i < _stage ? back : Hud.Lamp);
            if (!now) continue;
            string t = Station(i); float w = Fonts.Body.GetStringSize(t, HorizontalAlignment.Left, -1, 25).X; DrawString(Fonts.Body, new Vector2(Mathf.Clamp(c.X - w / 2, 0, Size.X - w), y + 58), t, HorizontalAlignment.Left, -1, 25, ink);
        }
    }
}

/// 제목 위에 매달린 전등. 천천히 흔들리고 이따금 깜빡인다. 제목은 이 불빛 안에 있다.
public partial class HangingLamp : Control
{
    private float _t;
    // 곱하기로 겹쳐서 건물의 먹선은 그대로 비치고, 아래로 갈수록 옅어진다
    private readonly Polygon2D _cone = new() { ShowBehindParent = true, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mul }, VertexColors = [new("ffd763"), new("ffd763"), new("fff3cf"), new("fff3cf")] };
    public HangingLamp() { MouseFilter = MouseFilterEnum.Ignore; AddChild(_cone); }
    public override void _Process(double dt) { if (!IsVisibleInTree()) return; _t += (float)dt; QueueRedraw(); }
    public override void _Draw()
    {
        float swing = Settings.Calm ? 0 : Mathf.Sin(_t * .9f) * .05f, beat = _t % 7.3f; bool on = Settings.Calm || !(beat > 6.6f && (beat < 6.72f || beat is > 6.8f and < 7.02f));
        var top = new Vector2(430, -20); Vector2 down = new(Mathf.Sin(swing), Mathf.Cos(swing)), side = new(down.Y, -down.X), b = top + down * 232;
        _cone.Visible = on; _cone.Polygon = [b - side * 74, b + side * 74, b + side * 520 + down * 1100, b - side * 520 + down * 1100];
        DrawLine(top, b - down * 60, Hud.Ink, 7, true);
        DrawColoredPolygon([b - down * 66 - side * 20, b - down * 66 + side * 20, b + side * 88, b - side * 88], Hud.Ink);
        DrawCircle(b + down * 4, 25, Hud.Ink, true, -1, true); DrawCircle(b + down * 4, 19, on ? Hud.Paper : Hud.Soft, true, -1, true);
    }
}

/// 도시 위에 그리는 만화 효과: 번개와 전자기파 고리
public partial class Effects : Control
{
    private readonly List<(Vector2[] Points, float Born)> _bolts = []; private readonly List<(Vector3 At, float Radius, float Born)> _rings = [];
    private float _t; private readonly Func<Vector3, Vector2> _to;
    public Effects(Func<Vector3, Vector2> project) { _to = project; MouseFilter = MouseFilterEnum.Ignore; }
    public void Bolt(IEnumerable<Vector3> path)
    {
        var at = path.Select(_to).ToArray(); if (at.Length == 0) return;
        var p = new List<Vector2> { new(at[0].X + 60, -40) };
        foreach (var to in at) { var from = p[^1]; var side = (to - from).Orthogonal().Normalized(); for (int i = 1; i < 6; i++) p.Add(from.Lerp(to, i / 6f) + side * (float)GD.RandRange(-26, 26)); p.Add(to); }
        _bolts.Add(([.. p], _t)); QueueRedraw();
    }
    public void Ring(Vector3 at, float radius) { _rings.Add((at, radius, _t)); QueueRedraw(); }
    public override void _Process(double dt)
    {
        _t += (float)dt; if (_bolts.Count + _rings.Count == 0) return;
        _bolts.RemoveAll(b => _t - b.Born > .5f); _rings.RemoveAll(r => _t - r.Born > .9f); QueueRedraw();
    }
    public override void _Draw()
    {
        foreach (var (pts, born) in _bolts)
        {
            float a = _t - born; int n = Mathf.Clamp((int)(a / .16f * pts.Length), 2, pts.Length); float w = Mathf.Clamp((.5f - a) / .3f, 0, 1); var p = pts[..n];
            DrawPolyline(p, Hud.Ink, 26 * w + 1); DrawPolyline(p, Hud.Lamp, 14 * w); DrawPolyline(p, Hud.Paper, 5 * w);
        }
        foreach (var (at, radius, born) in _rings)
        {
            float a = (_t - born) / .9f, r = radius * (1 - (1 - a) * (1 - a)); var p = Enumerable.Range(0, 49).Select(i => _to(at + new Vector3(Mathf.Cos(i / 48f * Mathf.Tau), 0, Mathf.Sin(i / 48f * Mathf.Tau)) * r)).ToArray();
            DrawPolyline(p, Hud.Ink, 30 * (1 - a) + 1, true); DrawPolyline(p, Hud.Lamp, 16 * (1 - a), true);
        }
    }
}
