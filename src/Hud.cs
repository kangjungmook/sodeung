using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 화면 위의 글자와 버튼.
public partial class Hud : CanvasLayer
{
    public static readonly Color Ink = new("15161b"), Paper = new("faf8f4"), Lamp = new("ffc93c"), Soft = new("5c5f6b");
    private readonly Game _g;
    private readonly Control _root = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Control _title = null!, _play = null!, _end = null!, _pause = null!, _pops = null!;
    private Label _remain = null!, _power = null!, _hint = null!, _endText = null!, _intro = null!;
    private HBoxContainer _endButtons = null!;
    private PanelContainer _hintBox = null!;
    private Button _start = null!, _restart = null!;
    private readonly Button[] _shop = new Button[3];
    private readonly Label[] _cost = new Label[3], _level = new Label[3];
    private readonly Panel[] _badge = new Panel[3], _disc = new Panel[3];
    private readonly TextureRect[] _icon = new TextureRect[3];
    private ProgressBar _meter = null!;
    private Tween? _hintTween;
    private float _shown;
    private bool _endOpen;
    private Label _debug = null!;
    private Font _black = null!, _medium = null!;

    public Action? OnStart, OnRestart, OnTurn, OnPause, OnResume, OnQuit;
    public Action<Upgrade>? OnBuy;
    public Action<bool>? OnChoose;
    public Action? OnNext;
    public bool Paused => _pause.Visible;

    public Hud(Game g) { _g = g; _shown = g.Lit; ProcessMode = ProcessModeEnum.Always; }

    public override void _Ready()
    {
        _black = GD.Load<Font>("res://fonts/BlackHanSans-Regular.ttf"); _medium = GD.Load<Font>("res://fonts/IBMPlexSansKR-Medium.ttf");
        AddChild(_root); _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _pops = Fill(); _play = Fill(); _title = Fill(); _end = Fill(); _pause = Fill();
        BuildPlay(); BuildTitle(); BuildEnd(); BuildPause();
        _debug = Pin(_root, Text("", 24), Control.LayoutPreset.TopLeft, 280, 40); _debug.Visible = false; _debug.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _debug.AddThemeStyleboxOverride("normal", Box(Lamp, 8, 16, 8));
        _play.Visible = _end.Visible = _pause.Visible = false;
    }

    // ---------- 부품 ----------
    private Control Fill()
    {
        var c = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(c); c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c;
    }

    private static StyleBoxFlat Box(Color bg, int radius, int px = 0, int py = 0, bool border = true)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = Ink, AntiAliasingSize = .8f };
        s.SetCornerRadiusAll(radius); s.SetBorderWidthAll(border ? 3 : 0);
        s.ContentMarginLeft = s.ContentMarginRight = px; s.ContentMarginTop = s.ContentMarginBottom = py;
        return s;
    }

    private Label Text(string text, int size, Color? color = null, Font? font = null)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", color ?? Ink);
        if (font != null) l.AddThemeFontOverride("font", font);
        return l;
    }

    private static PanelContainer Card(int radius, int px, int py)
    {
        var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", Box(Paper, radius, px, py)); return p;
    }

    private static Button Pill(string text, bool main, Action click)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 72) };
        var bg = main ? Ink : Paper; var fg = main ? Paper : Ink;
        b.AddThemeFontSizeOverride("font_size", 25);
        foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, fg);
        b.AddThemeStyleboxOverride("normal", Box(bg, 36, 36, 8)); b.AddThemeStyleboxOverride("hover", Box(main ? new Color("2d2f39") : new Color("ffe9ab"), 36, 36, 8));
        b.AddThemeStyleboxOverride("pressed", Box(main ? new Color("2d2f39") : Lamp, 36, 36, 8)); b.AddThemeStyleboxOverride("focus", Ring(36));
        b.Pressed += click; return b;
    }

    private static StyleBoxFlat Ring(int radius)
    {
        var s = Box(Colors.Transparent, radius); s.DrawCenter = false; s.BorderColor = Lamp; s.SetBorderWidthAll(5); s.SetExpandMarginAll(6); s.SetCornerRadiusAll(radius + 6); return s;
    }

    private Button IconButton(string icon, string tip, Action click)
    {
        var b = Pill("", false, click); b.CustomMinimumSize = new Vector2(72, 72);
        foreach (var s in new[] { "normal", "hover", "pressed" }) b.AddThemeStyleboxOverride(s, Box(s == "normal" ? Paper : Lamp, 36));
        b.AddChild(Icon(icon, 34, Ink)); b.AccessibilityName = Tr(tip); return b;
    }

    private static TextureRect Icon(string name, int size, Color c)
    {
        var t = new TextureRect { Texture = GD.Load<Texture2D>($"res://icons/{name}.svg"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SelfModulate = c, MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(size, size) };
        t.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); t.OffsetLeft = t.OffsetTop = -size / 2f; t.OffsetRight = t.OffsetBottom = size / 2f; return t;
    }

    private static T Pin<T>(Control parent, T c, Control.LayoutPreset preset, float x, float y) where T : Control
    {
        parent.AddChild(c); c.SetAnchorsAndOffsetsPreset(preset);
        c.GrowHorizontal = preset is Control.LayoutPreset.TopRight ? Control.GrowDirection.Begin : preset is Control.LayoutPreset.CenterBottom or Control.LayoutPreset.CenterTop or Control.LayoutPreset.Center ? Control.GrowDirection.Both : Control.GrowDirection.End;
        c.GrowVertical = preset is Control.LayoutPreset.CenterBottom or Control.LayoutPreset.BottomLeft ? Control.GrowDirection.Begin : preset is Control.LayoutPreset.Center ? Control.GrowDirection.Both : Control.GrowDirection.End;
        c.OffsetLeft += x; c.OffsetRight += x; c.OffsetTop += y; c.OffsetBottom += y; return c;
    }

    private static VBoxContainer Col(int gap) { var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v; }
    private static HBoxContainer Row(int gap) { var v = new HBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v; }
    private static Panel Dot(Color c, int radius) { var p = new Panel { CustomMinimumSize = new Vector2(24, 24), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }; p.AddThemeStyleboxOverride("panel", Box(c, radius)); return p; }
    private string F(string key, object v) => string.Format(Tr(key), v is int n ? n.ToString("N0") : v);

    // ---------- 화면들 ----------
    private void BuildTitle()
    {
        var col = Pin(_title, Col(16), Control.LayoutPreset.BottomLeft, 96, -96);
        var h = Text("TITLE", 260, Ink, _black); h.AddThemeConstantOverride("outline_size", 40); h.AddThemeColorOverride("font_outline_color", Paper); h.AddThemeConstantOverride("line_spacing", -40);
        col.AddChild(h);
        var card = Card(32, 40, 36); card.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; col.AddChild(card);
        var inner = Col(24); card.AddChild(inner);
        inner.AddChild(_intro = Text("", 32, Ink, _medium)); _intro.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        var row = Row(16); inner.AddChild(row);
        row.AddChild(_start = Pill("START", true, () => OnStart?.Invoke())); row.AddChild(_restart = Pill("RESTART", false, () => OnRestart?.Invoke()));
        row.AddChild(Pill("QUIT", false, () => OnQuit?.Invoke()));
        _start.CallDeferred(Control.MethodName.GrabFocus);
        RefreshTitle();
    }

    public void RefreshTitle()
    {
        _intro.Text = F("INTRO", _g.City.TotalLit); _restart.Visible = _g.Night > 1;
        _start.AutoTranslateMode = AutoTranslateModeEnum.Disabled; _start.Text = _g.Night > 1 ? F("CONTINUE", _g.Night) : Tr("START");
    }

    private void BuildPlay()
    {
        var card = Pin(_play, Card(24, 24, 14), Control.LayoutPreset.TopLeft, 36, 36); var col = Col(0); card.AddChild(col);
        Label Stat(Panel dot, string name) { var r = Row(14); r.AddChild(dot); var l = Text("0", 34); l.AutoTranslateMode = AutoTranslateModeEnum.Disabled; r.AddChild(l); col.AddChild(r); col.AddChild(Text(name, 21, Soft, _medium)); return l; }
        _remain = Stat(Dot(Lamp, 0), "REMAIN"); _power = Stat(Dot(Ink, 12), "POWER");
        var top = Pin(_play, Row(12), Control.LayoutPreset.TopRight, -36, 36);
        top.AddChild(IconButton("turn", "TURN", () => OnTurn?.Invoke())); top.AddChild(IconButton("pause", "PAUSE", () => OnPause?.Invoke()));

        _hintBox = Pin(_play, new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent }, Control.LayoutPreset.CenterTop, 0, 156);
        _hintBox.AddThemeStyleboxOverride("panel", Box(Ink, 36, 36, 12)); _hintBox.AddChild(_hint = Text("", 27, Paper)); _hint.AutoTranslateMode = AutoTranslateModeEnum.Disabled;

        var dock = Pin(_play, Card(36, 28, 18), Control.LayoutPreset.CenterBottom, 0, -36); var row = Row(16); dock.AddChild(row);
        string[] icons = ["brush", "reach", "drone"], names = ["UP_BRUSH", "UP_REACH", "UP_DRONE"];
        for (int i = 0; i < 3; i++)
        {
            int id = i; var b = _shop[i] = new Button { CustomMinimumSize = new Vector2(152, 160), Flat = true, ActionMode = BaseButton.ActionModeEnum.Press }; row.AddChild(b);
            b.AddThemeStyleboxOverride("focus", Ring(20)); b.AddThemeStyleboxOverride("hover", Box(new Color("ffe9ab"), 20, 0, 0, false)); b.AddThemeStyleboxOverride("pressed", Box(Lamp, 20, 0, 0, false));
            b.Pressed += () => OnBuy?.Invoke((Upgrade)id); b.AccessibilityName = Tr(names[i]);
            var d = _disc[i] = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(34, 6), Size = new Vector2(84, 84) }; b.AddChild(d); d.AddChild(_icon[i] = Icon(icons[i], 42, Paper));
            var g = _badge[i] = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(94, 0), Size = new Vector2(38, 34), Visible = false }; g.AddThemeStyleboxOverride("panel", Box(Lamp, 17)); b.AddChild(g);
            _level[i] = Text("", 20); _level[i].HorizontalAlignment = HorizontalAlignment.Center; _level[i].VerticalAlignment = VerticalAlignment.Center; g.AddChild(_level[i]); _level[i].SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var n = Text(names[i], 21); n.HorizontalAlignment = HorizontalAlignment.Center; n.Position = new Vector2(-10, 94); n.Size = new Vector2(172, 30); b.AddChild(n);
            _cost[i] = Text("", 21, Soft, _medium); _cost[i].AutoTranslateMode = AutoTranslateModeEnum.Disabled; _cost[i].HorizontalAlignment = HorizontalAlignment.Center; _cost[i].Position = new Vector2(-10, 124); _cost[i].Size = new Vector2(172, 30); b.AddChild(_cost[i]);
        }
        _meter = new ProgressBar { ShowPercentage = false, MaxValue = 1, Step = 0, Size = new Vector2(108, 18), CustomMinimumSize = new Vector2(108, 18), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _meter.AddThemeStyleboxOverride("background", Box(Paper, 9)); _meter.AddThemeStyleboxOverride("fill", Box(Lamp, 9)); _play.AddChild(_meter);
    }

    private void BuildEnd()
    {
        var card = Pin(_end, Card(32, 44, 36), Control.LayoutPreset.CenterBottom, 0, -72); var col = Col(24); card.AddChild(col);
        col.AddChild(_endText = Text("", 33)); _endText.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(_endButtons = Row(16)); _endButtons.Alignment = BoxContainer.AlignmentMode.Center;
    }

    private void BuildPause()
    {
        var veil = new ColorRect { Color = new Color(Paper, .72f) }; _pause.AddChild(veil); veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = Pin(_pause, Card(32, 56, 44), Control.LayoutPreset.Center, 0, 0); var col = Col(20); card.AddChild(col); col.CustomMinimumSize = new Vector2(520, 0);
        col.AddChild(Text("PAUSED", 64, Ink, _black));
        var vol = Row(24); vol.AddChild(Text("VOLUME", 25)); var s = new HSlider { MinValue = 0, MaxValue = 1, Step = .05, Value = Settings.Volume, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(240, 66) };
        s.AddThemeStyleboxOverride("slider", Box(Paper, 8, 0, 7)); s.AddThemeStyleboxOverride("grabber_area", Box(Lamp, 8, 0, 7)); s.AddThemeStyleboxOverride("grabber_area_highlight", Box(Lamp, 8, 0, 7));
        s.ValueChanged += v => { Settings.Volume = (float)v; Settings.Store(); }; vol.AddChild(s); col.AddChild(vol);
        Button Check(string key, bool on, Action<bool> set)
        {
            var b = Pill("", false, () => { }); b.ToggleMode = true; b.ButtonPressed = on; b.Alignment = HorizontalAlignment.Left; b.Text = key; b.Toggled += v => { set(v); Settings.Store(); }; col.AddChild(b); return b;
        }
        Check("FULLSCREEN", Settings.Fullscreen, v => Settings.Fullscreen = v); Check("CALM", Settings.Calm, v => Settings.Calm = v);
        col.AddChild(Pill("LANGUAGE", false, () => { Settings.Locale = Settings.Locale == "ko" ? "en" : "ko"; Settings.Store(); RefreshTitle(); }));
        var resume = Pill("RESUME", true, () => OnResume?.Invoke()); col.AddChild(resume); col.AddChild(Pill("SAVE_QUIT", false, () => OnQuit?.Invoke()));
        _pause.VisibilityChanged += () => { if (_pause.Visible) resume.GrabFocus(); };
    }

    // ---------- 갱신 ----------
    public void ToggleDebug() => _debug.Visible = !_debug.Visible;
    public void ShowPause(bool on) => _pause.Visible = on;

    public void Hint(string key, int n)
    {
        _hint.Text = n > 0 ? F(key, n) : Tr(key); _hintTween?.Kill(); _hintTween = CreateTween();
        _hintTween.TweenProperty(_hintBox, "modulate:a", 1, .15); _hintTween.TweenInterval(key == "HINT_SWEEP" ? 30 : 4.2); _hintTween.TweenProperty(_hintBox, "modulate:a", 0, .25);
    }

    public void ModeChanged()
    {
        _title.Visible = _g.Mode == Mode.Title; _play.Visible = _g.Mode == Mode.Play; _end.Visible = _endOpen = false;
        if (_g.Mode != Mode.Play) { _hintTween?.Kill(); _hintBox.Modulate = Colors.Transparent; }
    }

    private void OpenEnd(string text, params (string, bool, Action)[] buttons)
    {
        _endOpen = _end.Visible = true; _endText.Text = text;
        foreach (var c in _endButtons.GetChildren()) c.QueueFree();
        foreach (var (t, main, act) in buttons) { var b = Pill(t, main, act); _endButtons.AddChild(b); if (main) b.GrabFocus(); }
        _end.Modulate = Colors.Transparent; CreateTween().TweenProperty(_end, "modulate:a", 1, .3);
    }

    public void Pop(Vector2 at, string text, bool big)
    {
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddThemeStyleboxOverride("panel", Box(big ? Ink : Paper, 12, big ? 28 : 14, big ? 4 : 2));
        var l = Text(text, big ? 52 : 25, big ? Paper : Ink); l.AutoTranslateMode = AutoTranslateModeEnum.Disabled; p.AddChild(l); _pops.AddChild(p); p.ResetSize();
        var view = _root.Size; at.X = Mathf.Clamp(at.X, p.Size.X / 2 + 24, view.X - p.Size.X / 2 - 24); at.Y = Mathf.Clamp(at.Y, 130, view.Y - 270);
        p.Position = at - p.Size / 2; p.PivotOffset = p.Size / 2; if (big && !Settings.Calm) p.RotationDegrees = -3;
        var t = CreateTween().SetParallel();
        if (!Settings.Calm) { p.Scale = Vector2.One * .6f; t.TweenProperty(p, "scale", Vector2.One, .22).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out); }
        t.TweenProperty(p, "position:y", p.Position.Y - 44, 1.5); t.TweenProperty(p, "modulate:a", 0, .2).SetDelay(1.3); t.Chain().TweenCallback(Callable.From(p.QueueFree));
    }

    public void Surge(Vector2 at, int n) => Pop(at, F("SURGE", n), true);

    public void Step(float dt, Vector2 mouse)
    {
        if (_debug.Visible) _debug.Text = $"{Engine.GetFramesPerSecond():0} FPS · {_g.Crowd.Count:N0}명 · 계산 {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0}ms";
        if (_g.Mode == Mode.Play)
        {
            _shown = Mathf.Abs(_shown - _g.Lit) < 3 ? _g.Lit : Mathf.Lerp(_shown, _g.Lit, 1 - Mathf.Exp(-9 * dt));
            _remain.Text = Mathf.RoundToInt(_shown).ToString("N0"); _power.Text = _g.Power.ToString("N0");
            for (int i = 0; i < 3; i++)
            {
                var u = (Upgrade)i; int lv = _g.Levels[i], c = Balance.Cost(u, lv); bool max = Balance.Maxed(u, lv), can = !max && _g.Power >= c;
                if (_shop[i].Disabled == can || _disc[i].HasMeta("new") == false)
                {
                    _disc[i].SetMeta("new", true); _shop[i].Disabled = !can; _disc[i].AddThemeStyleboxOverride("panel", Box(can ? Ink : Paper, 42)); _icon[i].SelfModulate = can ? Paper : Ink;
                }
                _cost[i].Text = max ? Tr("MAXED") : F("COST", c); _badge[i].Visible = lv > 0; _level[i].Text = lv.ToString();
            }
            _meter.Visible = _g.Meter > .01f; _meter.Value = _g.Meter; _meter.Position = mouse + new Vector2(-54, 42);
        }
        else if (!_endOpen)
        {
            if (_g.Mode == Mode.Home && _g.ModeTime > 5.2f) OpenEnd("END_HOME", ("END_OFF", true, () => OnChoose?.Invoke(true)), ("END_KEEP", false, () => OnChoose?.Invoke(false)));
            if (_g.Mode == Mode.LightsOut && _g.ModeTime > 5.6f) OpenEnd("END_PHONE", ("NEXT", true, () => OnNext?.Invoke()));
            if (_g.Mode == Mode.KeepOn && _g.ModeTime > 2.6f) OpenEnd("END_STAY", ("NEXT", true, () => OnNext?.Invoke()));
        }
    }
}
