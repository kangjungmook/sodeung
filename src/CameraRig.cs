using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 아이소메트릭 카메라. 90도씩 돌고, 마지막 장면에서 내 방으로 다가간다.
public partial class CameraRig : Camera3D
{
    private const float Pitch = .56f, Distance = 320, Quarter = Mathf.Pi / 2, Base = .52f;
    private Vector3 _look = new(0, 4, 0);
    private float _yaw = Base, _yawTo = Base, _span = 43, _zoom = 1, _shake, _t, _dark, _pool = 90;
    private bool _first = true;

    public CameraRig() { Projection = ProjectionType.Orthogonal; Near = 1; Far = 900; Current = true; }

    /// 커서가 가리키는 쪽으로 도시가 따라 움직인다. -1..1
    public Vector2 Lean;
    private Vector2 _pan;
    public void Turn(int dir) => _yawTo += dir * Quarter;
    /// 촬영용 고정 시점
    public (Vector3 Look, float Span)? Shot;
    public void Zoom(float f) => _zoom = Mathf.Clamp(_zoom * f, .35f, 1.35f);
    public void Shake(float s) => _shake = Mathf.Min(1, _shake + s);

    public void Step(Game g, float dt)
    {
        _t += dt;
        var c = g.City; var size = GetViewport().GetVisibleRect().Size; float aspect = size.X / size.Y, wide = Mathf.Clamp(1.55f / aspect, 1, 1.75f);
        bool end = g.Mode is Mode.Home or Mode.LightsOut or Mode.KeepOn;
        Vector3 to; float span;
        if (end)
        {
            to = new Vector3(c.HomeX + 2, 0, c.HomeZ + 17); span = 33 * wide;
            _yawTo = Base + Mathf.Round((_yaw - Base) / Mathf.Tau) * Mathf.Tau;
        }
        else if (g.Mode == Mode.Title) { to = new Vector3(-22 + 10 * Mathf.Sin(_t * .05f), 8, 0); span = 46 * wide; }
        else
        {
            float grow = Mathf.Pow(c.Half / 106f, .3f), view = 63 * wide * _zoom * grow;
            // 도시 가장자리까지 볼 수 있을 만큼만 민다
            var room = new Vector2(Mathf.Max(0, c.Half * 1.3f - view * aspect + 40), Mathf.Max(0, c.Half * 1.3f - view / Mathf.Sin(Pitch) + 20)); _pan = _pan.Lerp(Lean * room, 1 - Mathf.Exp(-1.6f * dt));
            Vector3 right = new(Mathf.Cos(_yaw), 0, -Mathf.Sin(_yaw)), near = new(Mathf.Sin(_yaw), 0, Mathf.Cos(_yaw));
            to = new Vector3(0, 3, 0) + right * (7 * _zoom * grow * aspect / 1.78f + _pan.X) + near * _pan.Y; span = 63 * wide * _zoom * grow;
        }
        if (Shot is { } shot) (to, span) = shot;
        float k = _first || Shot != null ? 1 : 1 - Mathf.Exp(-(end ? 1.5f : 4.5f) * dt); _first = false;
        _look = _look.Lerp(to, k); _span = Mathf.Lerp(_span, span, k); _yaw = Mathf.Lerp(_yaw, _yawTo, 1 - Mathf.Exp(-7 * dt));
        _shake = Mathf.Max(0, _shake - dt * 1.6f);

        var back = new Vector3(Mathf.Sin(_yaw) * Mathf.Cos(Pitch), Mathf.Sin(Pitch), Mathf.Cos(_yaw) * Mathf.Cos(Pitch));
        LookAtFromPosition(_look + back * Distance, _look);
        float s = Settings.Calm ? 0 : _shake * _shake * 1.5f;
        HOffset = s * Mathf.Sin(_t * 61); VOffset = s * Mathf.Sin(_t * 73);
        Size = _span * 2;

        bool dark = end; float pool = g.Mode == Mode.LightsOut ? 0 : g.Mode == Mode.KeepOn ? 34 : 25;
        if (!dark) { _pool = 90; _dark = 0; }
        else { _dark = Mathf.Lerp(_dark, 1, 1 - Mathf.Exp(-3 * dt)); _pool = Mathf.Lerp(_pool, pool, 1 - Mathf.Exp(-2.4f * dt)); }
        RenderingServer.GlobalShaderParameterSet("g_dark", _dark);
        RenderingServer.GlobalShaderParameterSet("g_pool", new Vector3(c.HomeX, c.HomeZ + 15, pool == 0 && _pool < .4f ? -2 : _pool));
        RenderingServer.GlobalShaderParameterSet("g_right", new Vector3(Mathf.Cos(_yaw), 0, -Mathf.Sin(_yaw)));
        RenderingServer.GlobalShaderParameterSet("g_up", 1 / Mathf.Cos(Pitch));
    }
}
