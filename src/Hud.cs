using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 화면 위의 글자와 버튼.
public partial class Hud : CanvasLayer
{
    public static readonly Color Ink = new("15161b"), Paper = new("faf8f4"), Lamp = new("ffc93c"), Soft = new("70727c");
    private readonly Game _g;
    private readonly Control _root = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Control _title = null!, _play = null!, _end = null!, _pause = null!, _pops = null!;
    private Label _remain = null!, _power = null!, _hint = null!, _endText = null!, _intro = null!, _debug = null!;
    private HBoxContainer _endButtons = null!;
    private PanelContainer _hintBox = null!;
    private Button _start = null!, _restart = null!;
    private readonly Breaker[] _breakers = new Breaker[3];
    private WindowGauge _gauge = null!;
    private FuseRing _fuse = null!;
    private Tween? _hintTween;
    private float _shown;
    private bool _endOpen;

    public Action? OnStart, OnRestart, OnTurn, OnPause, OnResume, OnQuit;
    public Action<Upgrade>? OnBuy;
    public Action<bool>? OnChoose;
    public Action? OnNext;
    public bool Paused => _pause.Visible;

    public Hud(Game g) { _g = g; _shown = g.Lit; ProcessMode = ProcessModeEnum.Always; }

    public override void _Ready()
    {
        AddChild(_root); _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _root.Theme = new Theme { DefaultFont = Fonts.Body };
        _pops = Fill(); _play = Fill(); _title = Fill(); _end = Fill(); _pause = Fill();
        BuildPlay(); BuildTitle(); BuildEnd(); BuildPause();
        _debug = Pin(_root, Text("", 24), Control.LayoutPreset.TopLeft, 480, 40); _debug.Visible = false; _debug.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _debug.AddThemeStyleboxOverride("normal", Box(Lamp, 12, 4));
        _play.Visible = _end.Visible = _pause.Visible = false;
    }

    // ---------- 부품 ----------
    private Control Fill()
    {
        var c = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(c); c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c;
    }

    /// 만화 칸: 각진 모서리, 굵은 먹선, 오른쪽과 아래가 두껍다.
    private static StyleBoxFlat Box(Color bg, int px = 0, int py = 0, bool lift = true)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = Ink };
        s.SetBorderWidthAll(4); if (lift) { s.BorderWidthRight = 10; s.BorderWidthBottom = 10; }
        s.ContentMarginLeft = px + 4; s.ContentMarginRight = px + 10; s.ContentMarginTop = py + 4; s.ContentMarginBottom = py + 10;
        return s;
    }

    private Label Text(string text, int size, Color? color = null, Font? font = null)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", color ?? Ink);
        if (font != null) l.AddThemeFontOverride("font", font);
        return l;
    }

    private static PanelContainer Card(int px, int py)
    {
        var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", Box(Paper, px, py)); return p;
    }

    private static Button Slab(string text, bool main, Action click)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 80) };
        b.AddThemeFontSizeOverride("font_size", 27);
        foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, Ink);
        var down = Box(Lamp, 28, 6); down.BorderWidthRight = down.BorderWidthBottom = 4; down.SetExpandMarginAll(-3);
        b.AddThemeStyleboxOverride("normal", Box(main ? Lamp : Paper, 28, 6)); b.AddThemeStyleboxOverride("hover", Box(main ? new Color("ffdc7a") : new Color("fff0c2"), 28, 6));
        b.AddThemeStyleboxOverride("pressed", down); b.AddThemeStyleboxOverride("hover_pressed", down);
        var ring = new StyleBoxFlat { DrawCenter = false, BorderColor = Ink }; ring.SetBorderWidthAll(3); ring.SetExpandMarginAll(8); b.AddThemeStyleboxOverride("focus", ring);
        b.Pressed += click; return b;
    }

    private Button IconButton(string icon, string tip, Action click)
    {
        var b = Slab("", false, click); b.CustomMinimumSize = new Vector2(80, 80);
        var t = new TextureRect { Texture = GD.Load<Texture2D>($"res://icons/{icon}.svg"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, SelfModulate = Ink, MouseFilter = Control.MouseFilterEnum.Ignore };
        b.AddChild(t); t.Position = new Vector2(18, 18); t.Size = new Vector2(38, 38); b.AccessibilityName = Tr(tip); return b;
    }

    private static T Pin<T>(Control parent, T c, Control.LayoutPreset preset, float x, float y) where T : Control
    {
        parent.AddChild(c); c.SetAnchorsAndOffsetsPreset(preset);
        c.GrowHorizontal = preset is Control.LayoutPreset.TopRight or Control.LayoutPreset.CenterRight ? Control.GrowDirection.Begin : preset is Control.LayoutPreset.CenterBottom or Control.LayoutPreset.CenterTop or Control.LayoutPreset.Center ? Control.GrowDirection.Both : Control.GrowDirection.End;
        c.GrowVertical = preset is Control.LayoutPreset.CenterBottom or Control.LayoutPreset.BottomLeft ? Control.GrowDirection.Begin : preset is Control.LayoutPreset.Center or Control.LayoutPreset.CenterRight ? Control.GrowDirection.Both : Control.GrowDirection.End;
        c.OffsetLeft += x; c.OffsetRight += x; c.OffsetTop += y; c.OffsetBottom += y; return c;
    }

    private static VBoxContainer Col(int gap) { var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v; }
    private static HBoxContainer Row(int gap) { var v = new HBoxContainer(); v.AddThemeConstantOverride("separation", gap); return v; }
    private string F(string key, object v) => string.Format(Tr(key), v is int n ? n.ToString("N0") : v);

    // ---------- 화면들 ----------
    private Label Big(string text, int size)
    {
        var h = Text(text, size, Ink, Fonts.Title); h.AddThemeConstantOverride("outline_size", size / 6); h.AddThemeColorOverride("font_outline_color", Paper); return h;
    }

    private void BuildTitle()
    {
        var col = Pin(_title, Col(20), Control.LayoutPreset.BottomLeft, 88, -88);
        col.AddChild(Big("TITLE", 240));
        var card = Card(40, 32); card.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; col.AddChild(card);
        var inner = Col(24); card.AddChild(inner);
        inner.AddChild(_intro = Text("", 31)); _intro.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        var row = Row(16); inner.AddChild(row);
        row.AddChild(_start = Slab("START", true, () => OnStart?.Invoke())); row.AddChild(_restart = Slab("RESTART", false, () => OnRestart?.Invoke()));
        row.AddChild(Slab("QUIT", false, () => OnQuit?.Invoke()));
        Pin(_title, LanguagePicker(), Control.LayoutPreset.TopRight, -48, 48);
        _start.CallDeferred(Control.MethodName.GrabFocus);
        RefreshTitle();
    }

    private Control LanguagePicker()
    {
        var row = Row(8);
        void Step(int d) { int i = Array.IndexOf(Fonts.Locales, Settings.Locale); Settings.Locale = Fonts.Locales[(i + d + Fonts.Locales.Length) % Fonts.Locales.Length]; Settings.Store(); RefreshTitle(); }
        var back = Slab("<", false, () => Step(-1)); var next = Slab(">", false, () => Step(1)); back.AccessibilityName = next.AccessibilityName = Tr("LANGUAGE");
        var name = Text("LANG_NAME", 27); name.HorizontalAlignment = HorizontalAlignment.Center; name.VerticalAlignment = VerticalAlignment.Center; name.SizeFlagsVertical = Control.SizeFlags.Fill; name.CustomMinimumSize = new Vector2(280, 0);
        name.AddThemeStyleboxOverride("normal", Box(Paper, 12, 0));
        row.AddChild(back); row.AddChild(name); row.AddChild(next); return row;
    }

    public void RefreshTitle()
    {
        _intro.Text = F("INTRO", _g.City.TotalLit); _restart.Visible = _g.Night > 1;
        _start.AutoTranslateMode = AutoTranslateModeEnum.Disabled; _start.Text = _g.Night > 1 ? F("CONTINUE", _g.Night) : Tr("START");
    }

    private void BuildPlay()
    {
        var left = Pin(_play, Col(0), Control.LayoutPreset.TopLeft, 48, 28);
        _remain = Big("0", 104); _remain.AutoTranslateMode = AutoTranslateModeEnum.Disabled; left.AddChild(_remain);
        var unit = Text("REMAIN", 27); unit.AddThemeConstantOverride("outline_size", 12); unit.AddThemeColorOverride("font_outline_color", Paper); left.AddChild(unit);
        var pad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; pad.AddThemeConstantOverride("margin_top", 12); pad.AddThemeConstantOverride("margin_left", 3); pad.AddChild(_gauge = new WindowGauge()); left.AddChild(pad);

        var top = Pin(_play, Row(12), Control.LayoutPreset.TopRight, -48, 40);
        top.AddChild(IconButton("turn", "TURN", () => OnTurn?.Invoke())); top.AddChild(IconButton("pause", "PAUSE", () => OnPause?.Invoke()));

        _hintBox = Pin(_play, new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent }, Control.LayoutPreset.CenterBottom, 0, -56);
        _hintBox.AddThemeStyleboxOverride("panel", Box(Paper, 28, 12)); _hintBox.AddChild(_hint = Text("", 30)); _hint.AutoTranslateMode = AutoTranslateModeEnum.Disabled;

        // 두꺼비집: 오른쪽 벽에 달린 스위치 상자
        var box = Pin(_play, new PanelContainer(), Control.LayoutPreset.CenterRight, -48, 40); box.AddThemeStyleboxOverride("panel", Box(Ink, 6, 6));
        var col = Col(6); box.AddChild(col);
        var meter = new PanelContainer(); var plate = new StyleBoxFlat { BgColor = Ink, ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 10, ContentMarginBottom = 10 }; meter.AddThemeStyleboxOverride("panel", plate); col.AddChild(meter);
        var head = Row(12); meter.AddChild(head); var cap = Text("POWER", 23, Paper); cap.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; cap.VerticalAlignment = VerticalAlignment.Center; cap.SizeFlagsVertical = Control.SizeFlags.Fill; head.AddChild(cap);
        head.AddChild(_power = Text("0", 42, Lamp, Fonts.Title)); _power.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        string[] names = ["UP_BRUSH", "UP_REACH", "UP_DRONE"];
        for (int i = 0; i < 3; i++)
        {
            var b = _breakers[i] = new Breaker { Upgrade = (Upgrade)i, Key = names[i] }; col.AddChild(b); b.AccessibilityName = Tr(names[i]);
            b.Pressed += () => OnBuy?.Invoke(b.Upgrade); b.MouseEntered += b.QueueRedraw; b.MouseExited += b.QueueRedraw; b.FocusEntered += b.QueueRedraw; b.FocusExited += b.QueueRedraw;
        }
        _play.AddChild(_fuse = new FuseRing());
    }

    private void BuildEnd()
    {
        var card = Pin(_end, Card(44, 32), Control.LayoutPreset.CenterBottom, 0, -72); var col = Col(24); card.AddChild(col);
        col.AddChild(_endText = Text("", 33)); _endText.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(_endButtons = Row(16)); _endButtons.Alignment = BoxContainer.AlignmentMode.Center;
    }

    private void BuildPause()
    {
        var veil = new ColorRect { Color = new Color(Paper, .78f) }; _pause.AddChild(veil); veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card = Pin(_pause, Card(56, 40), Control.LayoutPreset.Center, 0, 0); var col = Col(20); card.AddChild(col); col.CustomMinimumSize = new Vector2(560, 0);
        col.AddChild(Text("PAUSED", 72, Ink, Fonts.Title));
        var vol = Row(24); vol.AddChild(Text("VOLUME", 27)); var s = new HSlider { MinValue = 0, MaxValue = 1, Step = .05, Value = Settings.Volume, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(240, 66) };
        StyleBoxFlat Bar(Color c) { var x = Box(c, 0, 0, false); x.ContentMarginTop = x.ContentMarginBottom = 13; return x; }
        s.AddThemeStyleboxOverride("slider", Bar(Paper)); s.AddThemeStyleboxOverride("grabber_area", Bar(Lamp)); s.AddThemeStyleboxOverride("grabber_area_highlight", Bar(Lamp));
        foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) s.AddThemeIconOverride(g, ImageTexture.CreateFromImage(Knob()));
        s.ValueChanged += v => { Settings.Volume = (float)v; Settings.Store(); }; vol.AddChild(s); col.AddChild(vol);
        void Check(string key, bool on, Action<bool> set)
        {
            var b = Slab(key, false, () => { }); b.ToggleMode = true; b.ButtonPressed = on; b.Alignment = HorizontalAlignment.Left;
            var lamp = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore }; b.AddChild(lamp); lamp.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterRight); lamp.OffsetLeft = -60; lamp.OffsetRight = -32; lamp.OffsetTop = -20; lamp.OffsetBottom = 14;
            void Show(bool v) => lamp.AddThemeStyleboxOverride("panel", Box(v ? Lamp : Ink, 0, 0, false)); Show(on);
            var flat = Box(Paper, 28, 6); b.AddThemeStyleboxOverride("pressed", flat); b.AddThemeStyleboxOverride("hover_pressed", Box(new Color("fff0c2"), 28, 6));
            b.Toggled += v => { Show(v); set(v); Settings.Store(); }; col.AddChild(b);
        }
        Check("FULLSCREEN", Settings.Fullscreen, v => Settings.Fullscreen = v); Check("CALM", Settings.Calm, v => Settings.Calm = v);
        var lang = LanguagePicker(); ((Label)lang.GetChild(1)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; col.AddChild(lang);
        var resume = Slab("RESUME", true, () => OnResume?.Invoke()); col.AddChild(resume); col.AddChild(Slab("SAVE_QUIT", false, () => OnQuit?.Invoke()));
        _pause.VisibilityChanged += () => { if (_pause.Visible) resume.GrabFocus(); };
    }

    private static Image Knob()
    {
        var i = Image.CreateEmpty(22, 52, false, Image.Format.Rgba8); i.Fill(Ink); i.FillRect(new Rect2I(5, 5, 12, 42), Paper); return i;
    }

    // ---------- 갱신 ----------
    public void Redraw() { foreach (var b in _breakers) b.QueueRedraw(); }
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
        foreach (var (t, main, act) in buttons) { var b = Slab(t, main, act); _endButtons.AddChild(b); if (main) b.GrabFocus(); }
        _end.Modulate = Colors.Transparent; CreateTween().TweenProperty(_end, "modulate:a", 1, .3);
    }

    public void Pop(Vector2 at, string text, bool big)
    {
        var p = new Burst(text, big); _pops.AddChild(p); var view = _root.Size; var h = p.Half * 1.35f;
        p.Position = new Vector2(Mathf.Clamp(at.X, h.X + (at.Y < 330 ? 440 : 20), view.X - h.X - (big ? 440 : 420)), Mathf.Clamp(at.Y, h.Y + 40, view.Y - h.Y - 60));
        if (big && !Settings.Calm) p.RotationDegrees = -5;
        var t = CreateTween().SetParallel();
        if (!Settings.Calm) { p.Scale = Vector2.One * .5f; t.TweenProperty(p, "scale", Vector2.One, .24).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out); }
        if (!big) t.TweenProperty(p, "position:y", p.Position.Y - 48, 1.1);
        t.TweenProperty(p, "modulate:a", 0, .15).SetDelay(big ? 1.1 : .95); t.Chain().TweenCallback(Callable.From(p.QueueFree));
    }

    public void Surge(Vector2 at, int n)
    {
        foreach (var c in _pops.GetChildren()) if (c is Burst b && b.Half.X > 120) b.QueueFree();   // 큰 효과음은 한 번에 하나만
        Pop(at, F("SURGE", n), true);
    }

    public void Step(float dt, Vector2 mouse)
    {
        if (_debug.Visible) _debug.Text = $"{Engine.GetFramesPerSecond():0} FPS · {_g.Crowd.Count:N0}명 · 계산 {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0}ms";
        if (_g.Mode == Mode.Play)
        {
            _shown = Mathf.Abs(_shown - _g.Lit) < 3 ? _g.Lit : Mathf.Lerp(_shown, _g.Lit, 1 - Mathf.Exp(-9 * dt));
            _remain.Text = Mathf.RoundToInt(_shown).ToString("N0"); _power.Text = _g.Power.ToString("N0");
            for (int i = 0; i < 3; i++)
            {
                var u = (Upgrade)i; int lv = _g.Levels[i], c = Balance.Cost(u, lv); bool max = Balance.Maxed(u, lv);
                _breakers[i].Set(lv, c, max, !max && _g.Power >= c);
            }
            _gauge.Set(_g.Lit / (float)_g.City.TotalLit); _fuse.Set(_g.Meter, mouse);
        }
        else if (!_endOpen)
        {
            if (_g.Mode == Mode.Home && _g.ModeTime > 5.2f) OpenEnd("END_HOME", ("END_OFF", true, () => OnChoose?.Invoke(true)), ("END_KEEP", false, () => OnChoose?.Invoke(false)));
            if (_g.Mode == Mode.LightsOut && _g.ModeTime > 5.6f) OpenEnd("END_PHONE", ("NEXT", true, () => OnNext?.Invoke()));
            if (_g.Mode == Mode.KeepOn && _g.ModeTime > 2.6f) OpenEnd("END_STAY", ("NEXT", true, () => OnNext?.Invoke()));
        }
    }
}
