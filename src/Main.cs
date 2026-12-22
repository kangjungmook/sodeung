using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 게임, 화면, 소리, 입력을 잇는다.
public partial class Main : Node3D
{
    private const int MaxPeople = Balance.MaxPeople;
    /// 다음 장면이 이어받을 진행. 동네가 바뀌면 도시를 새로 지어야 해서 장면을 다시 연다.
    public static Progress? Carry; public static bool StartNow;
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
        var film = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--trailer="));
        if (film != null) { int n = film[^1] - '0'; GetWindow().ContentScaleSize = new Vector2I(1080, 1920); Settings.Locale = "ko"; Fonts.Use("ko"); TranslationServer.SetLocale("ko"); Build(Trailer.For(n)); AddChild(new Trailer(this, n, OS.GetCmdlineUserArgs().Contains("--still"))); return; }
        var p = Carry ?? (demo == null ? Settings.LoadProgress() : null); bool go = StartNow; Carry = null; StartNow = false;
        Build(p); if (go) Begin();
        if (demo != null) AddChild(new Autoplay(this, demo["--autoplay=".Length..]));
    }

    private void Build(Progress? p)
    {
        _g = Game.From(p, MaxPeople, (int)(Time.GetTicksUsec() & 0xffff) + 1);
        AddChild(_view = new CityView(_g)); AddChild(_cam = new CameraRig()); _sfx = Sfx.Get(this); AddChild(_hud = new Hud(_g, v => _cam.UnprojectPosition(v)));
        _hud.OnStart = _hud.OnNext = Begin; _hud.OnTurn = () => _cam.Turn(1); _hud.OnPause = () => Pause(true); _hud.OnResume = () => Pause(false);
        _hud.OnQuit = Quit; _hud.OnChoose = _g.Choose; _hud.OnLeave = _g.Leave; _hud.OnSky = () => { _g.OpenSky(); _hud.OpenSky(); };
        _hud.OnBuy = u => { if (_g.Buy(u)) _sfx.Switch(); }; _hud.OnSkill = UseSkill;
        _hud.OnLight = s => { if (!_g.Light(s)) return; _sfx.Star(_g.Stars[(int)s]); _hud.StarLit(s); Save(); };
        _hud.OnRestart = () => { Settings.SaveProgress(new Progress()); Reload(null, false); };
    }

    public void Reload(Progress? p, bool start) { Carry = p; StartNow = start; GetTree().Paused = false; GetTree().ReloadCurrentScene(); }
    private void Begin()
    {
        if (_g.Cleared) { Reload(_g.SaveNext(), true); return; }
        _g.Start(); _sfx.Bell();
    }
    private void UseSkill(Skill k)
    {
        var o = _cam.ProjectRayOrigin(_mouse); var d = _cam.ProjectRayNormal(_mouse); var at = o + d * ((6 - o.Y) / d.Y);
        if (!_g.Use(k, at.X, at.Z)) return;
        string name = Tr("SK_" + k.ToString().ToUpperInvariant()) + "!"; if (k == Skill.Fever) _hud.Shout(GetViewport().GetVisibleRect().Size / 2, name);
        if (k == Skill.Siren) for (int i = 0; i < 3; i++) _hud.Fx.Ring(Vector3.Zero, 90 + i * 60);
    }

    private void Save() { if (!Settings.SaveProgress(_g.SaveNext())) GD.PushError("진행을 저장하지 못했습니다."); }
    private void Quit() { if (_g.Mode != Mode.Title) Save(); GetTree().Quit(); }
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
            else if (Array.IndexOf(SkillKeys, k.PhysicalKeycode) is >= 0 and var i) UseSkill((Skill)i);
            else if (k.PhysicalKeycode is >= Key.Key1 and <= Key.Key6) _hud.OnBuy?.Invoke((Upgrade)(k.PhysicalKeycode - Key.Key1));
        }
    }

    private static readonly Key[] SkillKeys = [Key.Q, Key.W, Key.E, Key.R];

    /// 지난 위치에서 지금 위치까지 촘촘히 훑어서 빨리 움직여도 창문을 놓치지 않는다.
    private void Move(Vector2 to)
    {
        var from = _inside ? _swept : to; _inside = true; _mouse = _swept = to;
        if (_g.Mode is Mode.Title or Mode.Dawn) return;
        int n = Mathf.Clamp(Mathf.CeilToInt(from.DistanceTo(to) / 18), 1, 24);
        for (int i = 1; i <= n; i++)
        {
            var p = from.Lerp(to, i / (float)n); var o = _cam.ProjectRayOrigin(p); var d = _cam.ProjectRayNormal(p);
            if (_g.SweepRay(o.X, o.Y, o.Z, d.X, d.Y, d.Z)) { _g.Crowd.StirRadius = 0; _floor = null; continue; }
            var hit = o + d * ((.3f - o.Y) / d.Y); var c = _g.Crowd;
            if (_floor is { } f) { c.StirVx = (hit.X - f.X) * 18; c.StirVz = (hit.Z - f.Z) * 18; }
            _floor = hit; c.StirX = hit.X; c.StirZ = hit.Z; c.StirRadius = 4 + _g.BrushSize * .5f;
        }
    }

    public override void _Process(double delta)
    {
        float dt = Mathf.Min((float)delta, .04f);
        // 가운데 가까이에서는 가만히 있고 가장자리로 갈수록 움직인다. 오른쪽 스위치 상자 위에서는 멈춘다
        var view = GetViewport().GetVisibleRect().Size; var off = (_mouse / view * 2 - Vector2.One).Clamp(-Vector2.One, Vector2.One);
        if (_g.Mode == Mode.Play && _inside && _mouse.X < view.X - 400) _cam.Lean = new Vector2(Mathf.Sign(off.X) * off.X * off.X, Mathf.Sign(off.Y) * off.Y * off.Y);
        _g.Step(dt); _cam.Step(_g, dt); _view.Sync(); _sfx.Step(_g, dt);
        foreach (var e in _g.Events)
            switch (e.Kind)
            {
                case EventKind.Tick: _sfx.Tick(); break;
                case EventKind.SoftTick: _sfx.SoftTick(); break;
                case EventKind.Boom: _sfx.Boom(.55f + e.Amount / 500f); _cam.Shake(.6f); break;
                case EventKind.SmallBoom: _sfx.Boom(.3f); _cam.Shake(.2f); break;
                case EventKind.Trip: _hud.Pop(_cam.UnprojectPosition(new Vector3(e.X, e.Y, e.Z)), "+" + Num.Of(e.Amount), false); break;
                case EventKind.Gold: _hud.Pop(_cam.UnprojectPosition(new Vector3(e.X, e.Y, e.Z)), "+" + Num.Of(e.Amount), false); _sfx.Coin(); break;
                case EventKind.Bolt: _hud.Fx.Bolt(_g.BoltPath.Select(b => new Vector3(b.X, b.Y, b.Z))); _sfx.Zap(); break;
                case EventKind.Emp: _hud.Fx.Ring(new Vector3(e.X, 4, e.Z), _g.Val(Star.Emp) * 1.4f); _sfx.Zap(); break;
                case EventKind.Siren or EventKind.Fever: _sfx.Rise(); break;
                case EventKind.Revive: _hud.Pop(_cam.UnprojectPosition(new Vector3(e.X, e.Y, e.Z)), Tr("REVIVE"), false); break;
                case EventKind.Surge: _hud.Surge(_cam.UnprojectPosition(new Vector3(e.X, e.Y, e.Z)), e.Amount); break;
                case EventKind.Hint: _hud.Hint(e.Text, e.Amount); break;
                case EventKind.ModeChanged: _hud.ModeChanged(); if (_g.Mode is Mode.Home or Mode.Dawn) Save(); if (_g.Mode is Mode.Dawn or Mode.Blackout) _sfx.Bell(); break;
            }
        _g.Events.Clear();
        _hud.Step(dt, _mouse);
        if (_g.Mode is Mode.Dawn != _view.Hidden) _view.Hidden = _g.Mode is Mode.Dawn;
    }
}
