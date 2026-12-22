using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 새벽하늘의 별자리. 끈 불만큼 배경에 별이 보이고, 별을 눌러 영구 강화를 산다.
public partial class SkyView : Control
{
    private readonly Game _g;
    private readonly StarNode[] _nodes = new StarNode[Constellation.Count];
    private readonly Vector2[] _dust; private readonly float[] _size;
    public Action<Star>? OnLight, OnLook;

    public SkyView(Game g)
    {
        _g = g; MouseFilter = MouseFilterEnum.Ignore;
        var r = new Rng(5); int n = Mathf.Clamp((int)(Math.Sqrt(g.TotalOff) * 1.6), 12, 900);
        _dust = Enumerable.Range(0, n).Select(_ => new Vector2(r.Next(), r.Next())).ToArray(); _size = Enumerable.Range(0, n).Select(_ => r.Range(1.2f, r.Next() < .08f ? 5 : 2.6f)).ToArray();
        foreach (var d in Constellation.All)
        {
            var s = _nodes[(int)d.Id] = new StarNode(g, d); AddChild(s);
            s.Pressed += () => OnLight?.Invoke(d.Id); s.MouseEntered += () => OnLook?.Invoke(d.Id); s.FocusEntered += () => OnLook?.Invoke(d.Id);
        }
        Resized += Place;
    }

    /// 별자리 좌표를 화면에 맞게 펼친다.
    private void Place()
    {
        float x0 = Constellation.All.Min(s => s.X), x1 = Constellation.All.Max(s => s.X), y0 = Constellation.All.Min(s => s.Y), y1 = Constellation.All.Max(s => s.Y);
        float kx = (Size.X - 200) / (x1 - x0), ky = (Size.Y - 190) / (y1 - y0);
        foreach (var s in Constellation.All) { var n = _nodes[(int)s.Id]; n.Position = new Vector2(100 + (s.X - x0) * kx, 70 + (s.Y - y0) * ky) - n.Size / 2; }
        QueueRedraw();
    }

    public Vector2 Center(Star s) { var n = _nodes[(int)s]; return n.Position + n.Size / 2; }
    public void Refresh() { foreach (var n in _nodes) { n.Visible = _g.CanSee(n.Def.Id) || n.Def.Parent is { } p && _g.CanSee(p); n.Disabled = !_g.CanSee(n.Def.Id); n.FocusMode = n.Disabled ? FocusModeEnum.None : FocusModeEnum.All; n.QueueRedraw(); } QueueRedraw(); }
    public void Flash(Star s) => _nodes[(int)s].Flash();
    public void Focus(Star s) => _nodes[(int)s].GrabFocus();

    public override void _Draw()
    {
        for (int i = 0; i < _dust.Length; i++) DrawCircle(_dust[i] * Size, _size[i], new Color(Hud.Paper, i % 3 == 0 ? .55f : .3f));
        foreach (var d in Constellation.All)
        {
            if (d.Parent is not { } p || !_nodes[(int)d.Id].Visible) continue;
            Vector2 a = Center(p), b = Center(d.Id), dir = (b - a).Normalized(); a += dir * 38; b -= dir * 38;
            if (_g.Stars[(int)d.Id] > 0) DrawLine(a, b, Hud.Lamp, 5, true);
            else if (_g.CanSee(d.Id)) DrawLine(a, b, new Color(Hud.Paper, .75f), 3, true);
            else DrawDashedLine(a, b, new Color(Hud.Paper, .3f), 2, 8);
        }
    }

    /// 별 모양 단추
    private partial class StarNode : BaseButton
    {
        public readonly StarDef Def; private readonly Game _g; private float _pop;
        public StarNode(Game g, StarDef d) { _g = g; Def = d; Size = CustomMinimumSize = new Vector2(76, 76); ActionMode = ActionModeEnum.Press; MouseDefaultCursorShape = CursorShape.PointingHand; MouseEntered += QueueRedraw; MouseExited += QueueRedraw; FocusEntered += QueueRedraw; FocusExited += QueueRedraw; }
        public void Flash() => _pop = 1;
        public override void _Process(double dt) { if (_pop > 0) { _pop = Mathf.Max(0, _pop - (float)dt * 2.2f); QueueRedraw(); } }

        private static Vector2[] Shape(Vector2 c, float r, float inner, float turn = 0) => Enumerable.Range(0, 10).Select(i => c + Vector2.FromAngle(i / 10f * Mathf.Tau - Mathf.Pi / 2 + turn) * (i % 2 == 0 ? r : r * inner)).ToArray();

        public override void _Draw()
        {
            var c = Size / 2; int lv = _g.Stars[(int)Def.Id]; bool max = lv >= Def.Max, look = IsHovered() || HasFocus();
            if (Disabled) { DrawArc(c, 11, 0, Mathf.Tau, 20, new Color(Hud.Paper, .45f), 2.5f, true); return; }
            int cost = Constellation.Cost(Def.Id, lv); bool can = !max && _g.StarBank >= cost;
            if (_pop > 0) for (int i = 0; i < 10; i++) { var d = Vector2.FromAngle(i / 10f * Mathf.Tau); DrawLine(c + d * (40 + 50 * (1 - _pop)), c + d * (40 + 50 * (1 - _pop) + 26 * _pop), Hud.Lamp, 5); }
            float r = (look ? 36 : 31) + _pop * 12;
            DrawColoredPolygon(Shape(c, r + 7, .56f, _pop), Hud.Ink); DrawColoredPolygon(Shape(c, r + 3, .54f, _pop), lv > 0 || can ? Hud.Lamp : Hud.Paper);
            if (lv == 0) DrawColoredPolygon(Shape(c, r - 5, .50f, _pop), Hud.Ink);
            if (look) DrawArc(c, 48, 0, Mathf.Tau, 40, Hud.Paper, 3, true);
            if (lv > 0) { string t = max ? "MAX" : lv.ToString(); int fs = max ? 14 : 22; var w = Fonts.Body.GetStringSize(t, HorizontalAlignment.Left, -1, fs).X; DrawString(Fonts.Body, c + new Vector2(-w / 2, fs * .42f), t, HorizontalAlignment.Left, -1, fs, Hud.Ink); }
            // 이름과 값
            string name = Tr("ST_" + Def.Id.ToString().ToUpperInvariant()); int size = 20; while (size > 15 && Fonts.Body.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > 178) size--;
            void Line(string s, float y, int fs, Color col) { float w = Fonts.Body.GetStringSize(s, HorizontalAlignment.Left, -1, fs).X; var at = new Vector2(c.X - w / 2, y); DrawStringOutline(Fonts.Body, at, s, HorizontalAlignment.Left, -1, fs, 9, Hud.Ink); DrawString(Fonts.Body, at, s, HorizontalAlignment.Left, -1, fs, col); }
            Line(name, 102, size, Hud.Paper);
            if (!max) Line("★ " + Num.Of(cost), 126, 19, can ? Hud.Lamp : new Color(Hud.Paper, .6f));
        }
    }
}
