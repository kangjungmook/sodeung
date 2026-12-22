using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 두꺼비집 스위치 하나. 살 수 있으면 노란 불이 들어오고, 누르면 레버가 딸깍 올라간다.
public partial class Breaker : BaseButton
{
    public Upgrade Upgrade { get; init; }
    public string Key { get; init; } = "";
    private int _level, _cost; private bool _max;
    private float _throw;

    public Breaker() { CustomMinimumSize = new Vector2(344, 132); FocusMode = FocusModeEnum.All; ActionMode = ActionModeEnum.Press; MouseDefaultCursorShape = CursorShape.PointingHand; }

    public void Set(int level, int cost, bool max, bool can)
    {
        if (level > _level) { _throw = 1; }
        if (_level == level && _cost == cost && _max == max && Disabled == !can) return;
        (_level, _cost, _max, Disabled) = (level, cost, max, !can); QueueRedraw();
    }

    public override void _Process(double dt) { if (_throw > 0) { _throw = Mathf.Max(0, _throw - (float)dt * 4); QueueRedraw(); } }

    public override void _Draw()
    {
        Color ink = Hud.Ink, paper = Hud.Paper, lamp = Hud.Lamp; bool can = !Disabled;
        DrawRect(new Rect2(0, 0, Size.X, Size.Y), IsHovered() && can ? new Color("fff0c2") : paper);
        DrawLine(new Vector2(0, Size.Y), Size, ink, 3);
        // 스위치 몸통과 레버
        var body = new Rect2(18, 16, 68, 100);
        DrawRect(body, ink);
        float up = can ? 1 : 0; if (_throw > 0) up = 1 - Mathf.Sin(_throw * Mathf.Pi);
        var lever = new Rect2(body.Position + new Vector2(10, Mathf.Lerp(50, 10, up)), new Vector2(48, 40));
        DrawRect(lever, can ? lamp : paper.Darkened(.25f));
        for (int i = 0; i < 3; i++) DrawLine(lever.Position + new Vector2(10, 12 + i * 8), lever.Position + new Vector2(38, 12 + i * 8), ink, 3);
        // 이름, 값
        float x = 106, w = Size.X - x - 12; string name = Tr(Key), cost = _max ? Tr("MAXED") : _cost.ToString("N0");
        int size = 27; while (size > 17 && Fonts.Body.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > w) size--;
        DrawString(Fonts.Body, new Vector2(x, 42), name, HorizontalAlignment.Left, w, size, ink);
        if (!_max) Bolt(new Vector2(x + 8, 68), can ? ink : Hud.Soft);
        DrawString(Fonts.Body, new Vector2(x + (_max ? 0 : 24), 77), cost, HorizontalAlignment.Left, w, 25, can ? ink : Hud.Soft);
        // 단계: 켜진 창문 칸
        for (int i = 0; i < 10; i++)
        {
            var r = new Rect2(x + i * 21, 92, 15, 20); int filled = _level <= 10 ? _level : 10;
            DrawRect(r, i < filled ? lamp : paper); DrawRect(r, ink, false, 2.5f);
        }
        if (_level > 10) DrawString(Fonts.Body, new Vector2(Size.X - 24, 42), "+", HorizontalAlignment.Left, -1, 25, ink);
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
