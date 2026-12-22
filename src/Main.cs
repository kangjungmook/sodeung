using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 게임, 화면, 소리, 입력을 잇는다.
public partial class Main : Node3D
{
    private const int MaxPeople = 20000;
    private Game _g = null!;
    private CityView _view = null!;
    private CameraRig _cam = null!;
    private Hud _hud = null!;
    private Sfx _sfx = null!;
    private Vector2 _mouse, _swept;
    private Vector3? _floor;
    private bool _inside;
    public Game Game => _g;
    public Hud Hud => _hud;
    public CameraRig Rig => _cam;

    public override void _Ready()
    {
        Settings.Load();
        GetTree().AutoAcceptQuit = false;
        var demo = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--autoplay="));
        Build(demo == null ? Settings.LoadProgress() : null);
        if (demo != null) AddChild(new Autoplay(this, demo["--autoplay=".Length..]));
    }

    private void Build(Progress? p)
    {
        _g = new Game(new City(), MaxPeople);
        if (p != null) _g.Load(p);
        AddChild(_view = new CityView(_g)); AddChild(_cam = new CameraRig()); AddChild(_sfx = new Sfx()); AddChild(_hud = new Hud(_g));
        _hud.OnStart = _g.Start; _hud.OnTurn = () => _cam.Turn(1); _hud.OnPause = () => Pause(true); _hud.OnResume = () => Pause(false);
        _hud.OnQuit = Quit; _hud.OnChoose = _g.Choose; _hud.OnNext = () => { _g.NextNight(); Save(); };
        _hud.OnBuy = u => { if (_g.Buy(u)) _sfx.SoftTick(); };
        _hud.OnRestart = () => { Settings.SaveProgress(new Progress(1, 0, [0, 0, 0])); GetTree().ReloadCurrentScene(); };
    }

    private void Save() { if (_g.Mode != Mode.Title && !Settings.SaveProgress(_g.Save())) GD.PushError("진행을 저장하지 못했습니다."); }
    private void Quit() { Save(); GetTree().Quit(); }
    private void Pause(bool on) { GetTree().Paused = on; _hud.ShowPause(on); if (on) Save(); }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Quit();
        if (what == NotificationWMWindowFocusOut && _g is { Mode: Mode.Play } && !OS.HasFeature("editor") && GetNodeOrNull("Autoplay") == null) Pause(true);
        if (what == NotificationWMMouseExit) { _inside = false; _floor = null; if (_g != null) _g.Crowd.StirRadius = 0; }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) Move(m.Position);
        else if (e is InputEventMouseButton { Pressed: true } b)
        {
            if (b.ButtonIndex == MouseButton.WheelUp) _cam.Zoom(.9f);
            else if (b.ButtonIndex == MouseButton.WheelDown) _cam.Zoom(1.11f);
            else if (b.ButtonIndex == MouseButton.Right) _cam.Turn(1);
        }
        else if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (k.IsActionPressed("ui_cancel") && _g.Mode == Mode.Play) Pause(true);
            else if (k.IsActionPressed("turn_right")) _cam.Turn(1);
            else if (k.IsActionPressed("turn_left")) _cam.Turn(-1);
            else if (k.PhysicalKeycode == Key.F3) _hud.ToggleDebug();
            else if (k.PhysicalKeycode == Key.F4 && OS.IsDebugBuild()) _g.Crowd.Scatter(MaxPeople);
            else if (k.PhysicalKeycode is >= Key.Key1 and <= Key.Key3) _hud.OnBuy?.Invoke((Upgrade)(k.PhysicalKeycode - Key.Key1));
        }
    }

    /// 지난 위치에서 지금 위치까지 촘촘히 훑어서 빨리 움직여도 창문을 놓치지 않는다.
    private void Move(Vector2 to)
    {
        var from = _inside ? _swept : to; _inside = true; _mouse = _swept = to;
        if (_g.Mode == Mode.Title) return;
        int n = Mathf.Clamp(Mathf.CeilToInt(from.DistanceTo(to) / 18), 1, 24);
        for (int i = 1; i <= n; i++)
        {
            var p = from.Lerp(to, i / (float)n); var o = _cam.ProjectRayOrigin(p); var d = _cam.ProjectRayNormal(p);
            if (_g.SweepRay(o.X, o.Y, o.Z, d.X, d.Y, d.Z)) { _g.Crowd.StirRadius = 0; _floor = null; continue; }
            var hit = o + d * ((.3f - o.Y) / d.Y); var c = _g.Crowd;
            if (_floor is { } f) { c.StirVx = (hit.X - f.X) * 18; c.StirVz = (hit.Z - f.Z) * 18; }
            _floor = hit; c.StirX = hit.X; c.StirZ = hit.Z; c.StirRadius = 5 + _g.Levels[0] * .4f;
        }
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, .04f);
        _g.Step(dt); _cam.Step(_g, dt); _view.Sync(); _sfx.Step(_g, dt);
        foreach (var e in _g.Events)
            switch (e.Kind)
            {
                case EventKind.Tick: _sfx.Tick(); break;
                case EventKind.SoftTick: _sfx.SoftTick(); break;
                case EventKind.Boom: _sfx.Boom(.55f + e.Amount / 500f); _cam.Shake(.6f); break;
                case EventKind.SmallBoom: _sfx.Boom(.3f); _cam.Shake(.2f); break;
                case EventKind.Trip: _hud.Pop(_cam.UnprojectPosition(new Vector3(e.X, e.Y, e.Z)), "+" + e.Amount.ToString("N0"), false); break;
                case EventKind.Surge: _hud.Surge(_cam.UnprojectPosition(new Vector3(e.X, e.Y, e.Z)), e.Amount); break;
                case EventKind.Hint: _hud.Hint(e.Text, e.Amount); break;
                case EventKind.ModeChanged: _hud.ModeChanged(); if (_g.Mode == Mode.Home) Save(); break;
            }
        _g.Events.Clear();
        _hud.Step(dt, _mouse);
    }
}
