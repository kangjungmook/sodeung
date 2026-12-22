using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 화면 위의 글자와 버튼.
public partial class Hud : CanvasLayer
{
    public static readonly Color Ink = new("15161b"), Paper = new("faf8f4"), Lamp = new("ffc93c"), Soft = new("70727c");
    private readonly Game _g;
    private readonly Control _root = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private Control _title = null!, _play = null!, _end = null!, _pause = null!, _pops = null!, _dawn = null!, _overlay = null!;
    private Control? _titleBody;
    private Label _remain = null!, _power = null!, _hint = null!, _endText = null!, _debug = null!, _combo = null!, _where = null!, _bank = null!, _starInfo = null!;
    private HBoxContainer _endButtons = null!;
    private PanelContainer _hintBox = null!;
    private Button _start = null!;
    private bool _sure;
    private readonly FuseSkill[] _skills = new FuseSkill[Balance.Skills];
    private NightClock _clock = null!;
    private SkyView? _sky;
    private Star _look;
    private readonly Breaker[] _breakers = new Breaker[Balance.Upgrades];
    private WindowGauge _gauge = null!;
    private FuseRing _fuse = null!;
    private Tween? _hintTween;
    private float _shown;
    private bool _endOpen;

    public Action? OnStart, OnRestart, OnTurn, OnPause, OnResume, OnQuit;
    public Action<Upgrade>? OnBuy;
    public Action<Skill>? OnSkill;
    public Action<Star>? OnLight;
    public Action<bool>? OnChoose;
    public Action? OnNext, OnLeave, OnSky;
    public Effects Fx { get; }
    public bool Paused => _pause.Visible;

    public Hud(Game g, Func<Vector3, Vector2> project) { _g = g; Fx = new Effects(project); _shown = g.Lit; ProcessMode = ProcessModeEnum.Always; }

    public override void _Ready()
    {
        AddChild(_root); _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _root.Theme = new Theme { DefaultFont = Fonts.Body };
        _overlay = Fill(); _overlay.AddChild(Fx); _pops = Fill(); _play = Fill(); _title = Fill(); _end = Fill(); _dawn = Fill(); _pause = Fill();
        BuildPlay(); BuildTitle(); BuildEnd(); BuildPause();
        _debug = Pin(_root, Text("", 24), Control.LayoutPreset.TopLeft, 480, 40); _debug.Visible = false; _debug.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _debug.AddThemeStyleboxOverride("normal", Box(Lamp, 12, 4));
        _play.Visible = _end.Visible = _pause.Visible = _dawn.Visible = false;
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
        c.GrowHorizontal = preset is Control.LayoutPreset.TopRight or Control.LayoutPreset.CenterRight or Control.LayoutPreset.BottomRight ? Control.GrowDirection.Begin : preset is Control.LayoutPreset.CenterBottom or Control.LayoutPreset.CenterTop or Control.LayoutPreset.Center ? Control.GrowDirection.Both : Control.GrowDirection.End;
        c.GrowVertical = preset is Control.LayoutPreset.CenterBottom or Control.LayoutPreset.BottomLeft or Control.LayoutPreset.BottomRight ? Control.GrowDirection.Begin : preset is Control.LayoutPreset.Center or Control.LayoutPreset.CenterRight ? Control.GrowDirection.Both : Control.GrowDirection.End;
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

    /// 언어를 바꾸면 통째로 다시 만든다.
    private void BuildTitle()
    {
        if (_titleBody != null) { _title.RemoveChild(_titleBody); _titleBody.QueueFree(); }
        _titleBody = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; _title.AddChild(_titleBody); _titleBody.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _sure = false;
        _titleBody.AddChild(new HangingLamp());

        // 전등 아래: 제목과 할 일
        var col = Pin(_titleBody, Col(12), Control.LayoutPreset.TopLeft, 96, _g.Nights > 0 ? 244 : 268);
        string name = Tr("TITLE"); int fs = _g.Nights > 0 ? 220 : 250; while (Fonts.Title.GetStringSize(name, HorizontalAlignment.Left, -1, fs).X > 670) fs -= 6;
        var big = Big("TITLE", fs); big.AddThemeConstantOverride("outline_size", fs / 4); big.CustomMinimumSize = new Vector2(670, 0); big.HorizontalAlignment = HorizontalAlignment.Center; col.AddChild(big);
        var card = Card(32, 24); col.AddChild(card); var inner = Col(16); card.AddChild(inner);
        var intro = Text("INTRO", 27); intro.AutowrapMode = TextServer.AutowrapMode.WordSmart; intro.CustomMinimumSize = new Vector2(590, 0); inner.AddChild(intro);
        inner.AddChild(_start = Slab("START", true, () => OnStart?.Invoke())); _start.CustomMinimumSize = new Vector2(0, 92); _start.AddThemeFontSizeOverride("font_size", 34); _start.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _start.Text = _g.Nights > 0 ? F("CONTINUE", _g.Nights + 1) : Tr("START");
        if (_g.Nights > 0)
        {
            var row = Row(12); inner.AddChild(row); var sky = Slab("OPEN_SKY", false, () => OnSky?.Invoke()); sky.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; row.AddChild(sky);
            var quit = Slab("QUIT", false, () => OnQuit?.Invoke()); quit.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; row.AddChild(quit);
            Button wipe = null!; wipe = Slab("RESTART", false, () => { if (_sure) OnRestart?.Invoke(); else { _sure = true; wipe.Text = "RESTART_SURE"; } }); wipe.AddThemeFontSizeOverride("font_size", 21); wipe.CustomMinimumSize = new Vector2(0, 60); inner.AddChild(wipe);
        }
        else inner.AddChild(Slab("QUIT", false, () => OnQuit?.Invoke()));

        // 오른쪽 위: 언어, 업무 일지
        var side = Pin(_titleBody, Col(20), Control.LayoutPreset.TopRight, -48, 48); var lang = LanguagePicker(); lang.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; side.AddChild(lang);
        if (_g.Nights > 0) { var log = Card(28, 20); side.AddChild(log); log.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; log.AddChild(JournalList(Ink)); }

        // 아래: 동네 노선도
        var line = Card(36, 18); line.AddChild(new Route(_g.Stage, false, 960)); Pin(_titleBody, line, Control.LayoutPreset.BottomRight, -48, -44); line.GrowHorizontal = Control.GrowDirection.Begin; line.GrowVertical = Control.GrowDirection.Begin;
        _start.CallDeferred(Control.MethodName.GrabFocus);
    }
    public void RefreshTitle() { if (_g.Mode == Mode.Title) BuildTitle(); }

    /// 업무 일지: 네 기록과 다음 목표. 목표를 넘길 때마다 별을 더 얻는다.
    private Control JournalList(Color ink)
    {
        var col = Col(8); var head = Text(F("JOURNAL", (int)Math.Round(_g.GoalsDone * Journal.Bonus * 100)), 25, ink); head.AutoTranslateMode = AutoTranslateModeEnum.Disabled; col.AddChild(head);
        string[] keys = ["R_OFF", "R_TRIPS", "R_COMBO", "R_NIGHTS"]; var v = _g.Records;
        for (int i = 0; i < 4; i++)
        {
            int done = Journal.Done(i, v[i]), n = Journal.Goals[i].Length; var row = Row(16); col.AddChild(row);
            var k = Text(keys[i], 21, ink); k.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; row.AddChild(k);
            var t = Text(Num.Of(v[i]) + (done < n ? " / " + Num.Of(Journal.Goals[i][done]) : ""), 21, ink); t.AutoTranslateMode = AutoTranslateModeEnum.Disabled; row.AddChild(t);
            var dots = Row(4); row.AddChild(dots);
            for (int j = 0; j < n; j++) { var d = new Panel { CustomMinimumSize = new Vector2(14, 18), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }; var b = new StyleBoxFlat { BgColor = j < done ? Lamp : Colors.Transparent, BorderColor = ink }; b.SetBorderWidthAll(3); d.AddThemeStyleboxOverride("panel", b); dots.AddChild(d); }
        }
        return col;
    }

    private Control LanguagePicker()
    {
        var row = Row(8);
        void Step(int d) { int i = Array.IndexOf(Fonts.Locales, Settings.Locale); Settings.Locale = Fonts.Locales[(i + d + Fonts.Locales.Length) % Fonts.Locales.Length]; Settings.Store(); RefreshTitle(); Redraw(); }
        var back = Slab("<", false, () => Step(-1)); var next = Slab(">", false, () => Step(1)); back.AccessibilityName = next.AccessibilityName = Tr("LANGUAGE");
        var name = Text("LANG_NAME", 27); name.HorizontalAlignment = HorizontalAlignment.Center; name.VerticalAlignment = VerticalAlignment.Center; name.SizeFlagsVertical = Control.SizeFlags.Fill; name.CustomMinimumSize = new Vector2(280, 0);
        name.AddThemeStyleboxOverride("normal", Box(Paper, 12, 0));
        row.AddChild(back); row.AddChild(name); row.AddChild(next); return row;
    }

    private void BuildPlay()
    {
        var plaque = Pin(_play, Card(20, 8), Control.LayoutPreset.TopLeft, 48, 32); plaque.MouseFilter = Control.MouseFilterEnum.Ignore; var left = Col(0); plaque.AddChild(left);
        _remain = Big("0", 88); _remain.AutoTranslateMode = AutoTranslateModeEnum.Disabled; left.AddChild(_remain);
        var unit = Text("REMAIN", 27); unit.AddThemeConstantOverride("outline_size", 12); unit.AddThemeColorOverride("font_outline_color", Paper); left.AddChild(unit);
        _combo = Pin(_play, Big("", 46), Control.LayoutPreset.TopLeft, 52, 316); _combo.AutoTranslateMode = AutoTranslateModeEnum.Disabled; 
        var pad = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; pad.AddThemeConstantOverride("margin_top", 12); pad.AddThemeConstantOverride("margin_left", 3); pad.AddChild(_gauge = new WindowGauge()); left.AddChild(pad);

        var top = Pin(_play, Row(12), Control.LayoutPreset.TopRight, -48, 40);
        top.AddChild(IconButton("turn", "TURN", () => OnTurn?.Invoke())); top.AddChild(IconButton("pause", "PAUSE", () => OnPause?.Invoke()));

        var face = Pin(_play, Card(24, 6), Control.LayoutPreset.CenterTop, 0, 32); face.MouseFilter = Control.MouseFilterEnum.Ignore; var mid = Col(8); face.AddChild(mid); mid.AddChild(_clock = new NightClock());
        _where = Text("", 23); _where.HorizontalAlignment = HorizontalAlignment.Center; _where.AutoTranslateMode = AutoTranslateModeEnum.Disabled; _where.AddThemeConstantOverride("outline_size", 12); _where.AddThemeColorOverride("font_outline_color", Paper); mid.AddChild(_where);
        var fuses = Pin(_play, Row(12), Control.LayoutPreset.CenterBottom, 0, -36);
        for (int i = 0; i < Balance.Skills; i++) { var f = _skills[i] = new FuseSkill { Skill = (Skill)i }; f.AccessibilityName = Tr("SK_" + ((Skill)i).ToString().ToUpperInvariant()); f.Pressed += () => OnSkill?.Invoke(f.Skill); fuses.AddChild(f); }

        _hintBox = Pin(_play, new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent }, Control.LayoutPreset.CenterBottom, -170, -196);
        _hintBox.AddThemeStyleboxOverride("panel", Box(Paper, 28, 12)); _hintBox.AddChild(_hint = Text("", 30)); _hint.AutoTranslateMode = AutoTranslateModeEnum.Disabled;

        // 두꺼비집: 오른쪽 벽에 달린 스위치 상자
        var box = Pin(_play, new PanelContainer(), Control.LayoutPreset.CenterRight, -48, 48); box.AddThemeStyleboxOverride("panel", Box(Ink, 6, 6));
        var col = Col(6); box.AddChild(col);
        var meter = new PanelContainer(); var plate = new StyleBoxFlat { BgColor = Ink, ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 10, ContentMarginBottom = 10 }; meter.AddThemeStyleboxOverride("panel", plate); col.AddChild(meter);
        var head = Row(12); meter.AddChild(head); var cap = Text("POWER", 23, Paper); cap.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; cap.VerticalAlignment = VerticalAlignment.Center; cap.SizeFlagsVertical = Control.SizeFlags.Fill; head.AddChild(cap);
        head.AddChild(_power = Text("0", 42, Lamp, Fonts.Title)); _power.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        string[] names = ["UP_HAND", "UP_BRUSH", "UP_REACH", "UP_DRONE", "UP_CHAIN", "UP_GOLD"];
        for (int i = 0; i < _breakers.Length; i++)
        {
            var b = _breakers[i] = new Breaker { Upgrade = (Upgrade)i, Key = names[i] }; col.AddChild(b); b.AccessibilityName = Tr(names[i]);
            b.Pressed += () => OnBuy?.Invoke(b.Upgrade); b.MouseEntered += b.QueueRedraw; b.MouseExited += b.QueueRedraw; b.FocusEntered += b.QueueRedraw; b.FocusExited += b.QueueRedraw;
        }
        _play.AddChild(_fuse = new FuseRing());
    }

    // ---------- 새벽: 별자리 ----------
    private void BuildDawn(bool settled)
    {
        foreach (var c in _dawn.GetChildren()) c.QueueFree();
        var sky = new ColorRect { Color = Ink }; _dawn.AddChild(sky); sky.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _sky = new SkyView(_g); _dawn.AddChild(_sky); _sky.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _sky.OffsetLeft = 500; _sky.OffsetRight = -24; _sky.OffsetTop = 96; _sky.OffsetBottom = -168;
        _sky.OnLight = s => { _look = s; OnLight?.Invoke(s); }; _sky.OnLook = s => { _look = s; ShowStar(); };

        var col = Pin(_dawn, Col(16), Control.LayoutPreset.TopLeft, 56, 48); col.CustomMinimumSize = new Vector2(440, 0);
        Label Line(string t, int size, Color c, bool wrap = false) { var l = Text(t, size, c); l.AutoTranslateMode = AutoTranslateModeEnum.Disabled; if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(440, 0); } return l; }
        var head = Line(settled && _g.Cleared ? F("DAWN_CLEAR", Route.Station(_g.Stage)) : Tr(settled ? "DAWN" : "OPEN_SKY"), 42, Paper, true); head.AddThemeFontOverride("font", Fonts.Title); col.AddChild(head);
        if (settled && _g.Cleared && _g.Stage < Balance.Stages - 1) col.AddChild(Line(Tr("DAWN_LEFT"), 23, Lamp, true));
        if (settled)
            foreach (var (k, v) in new[] { ("R_OFF", (long)_g.NightOff), ("R_TRIPS", _g.NightTrips), ("R_COMBO", _g.NightCombo), ("R_STARS", _g.NightStars) })
            {
                var row = Row(12); var a = Text(k, 25, k == "R_STARS" ? Lamp : Paper); a.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; row.AddChild(a);
                var n = Line(k == "R_STARS" ? "★ +0" : "0", 27, k == "R_STARS" ? Lamp : Paper); row.AddChild(n); col.AddChild(row);
                string pre = k == "R_STARS" ? "★ +" : ""; n.CreateTween().TweenMethod(Callable.From<float>(x => n.Text = pre + Num.Of(x)), 0f, (float)v, .9).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            }
        col.AddChild(new HSeparator { CustomMinimumSize = new Vector2(0, 12), SelfModulate = new Color(Paper, .4f) }); col.AddChild(JournalList(Paper));
        col.AddChild(Line(Tr("DAWN_SUB"), 20, new Color(Paper, .72f), true));

        // 아래: 노선도, 고른 별 설명, 다음 밤
        _bank = Pin(_dawn, Line("", 48, Lamp), Control.LayoutPreset.TopRight, -56, 40); _bank.AddThemeFontOverride("font", Fonts.Title);
        int stage = settled && _g.Cleared ? _g.Stage + 1 : _g.Stage;
        Pin(_dawn, new Route(stage, true, 660), Control.LayoutPreset.BottomLeft, 56, -36);
        _starInfo = Pin(_dawn, Line("", 27, Paper), Control.LayoutPreset.BottomRight, -520, -76); _starInfo.HorizontalAlignment = HorizontalAlignment.Right; _starInfo.GrowHorizontal = Control.GrowDirection.Begin; _starInfo.GrowVertical = Control.GrowDirection.Begin;
        var go = Slab("", true, () => OnNext?.Invoke()); go.AutoTranslateMode = AutoTranslateModeEnum.Disabled; go.Text = settled && _g.Cleared ? F("NEXT_AREA", Route.Station(stage)) : settled ? Tr("NEXT") : F("CONTINUE", _g.Nights + 1);
        go.CustomMinimumSize = new Vector2(400, 100); go.AddThemeFontSizeOverride("font_size", 31); Pin(_dawn, go, Control.LayoutPreset.BottomRight, -56, -44); go.GrowHorizontal = Control.GrowDirection.Begin; go.GrowVertical = Control.GrowDirection.Begin;
        _look = Star.Hand; _starInfo.Text = Tr("STAR_PICK"); _shownBank = settled ? Math.Max(0, _g.StarBank - _g.NightStars) : _g.StarBank; _sky.Refresh(); go.CallDeferred(Control.MethodName.GrabFocus);
        _dawn.Visible = true; _dawn.Modulate = Colors.Transparent; CreateTween().TweenProperty(_dawn, "modulate:a", 1, .45);
    }
    private double _shownBank;

    private void ShowStar()
    {
        int lv = _g.Stars[(int)_look]; bool max = lv >= Constellation.All[(int)_look].Max;
        _starInfo.Text = Tr("ST_" + _look.ToString().ToUpperInvariant()) + "\n" + (max ? Num.Effect(_look, lv) : string.Format(Tr("STAR_NEXT"), Num.Effect(_look, lv), Num.Effect(_look, lv + 1)));
    }
    public void StarLit(Star s) { _sky?.Flash(s); _sky?.Refresh(); ShowStar(); }
    public void OpenSky() { _title.Visible = false; BuildDawn(false); }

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
        var mus = (Control)vol.Duplicate(); col.AddChild(mus); ((Label)mus.GetChild(0)).Text = "MUSIC"; var ms = (HSlider)mus.GetChild(1); ms.Value = Settings.Music; ms.ValueChanged += v => { Settings.Music = (float)v; Settings.Store(); };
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
        if (_g.Mode == Mode.Dawn) { foreach (var c in _pops.GetChildren()) c.QueueFree(); BuildDawn(true); } else { _dawn.Visible = false; _sky = null; }
        if (_g.Mode == Mode.Play) { _shown = _g.Lit; _where.Text = string.Format(Tr("NIGHT_AT"), _g.Nights, Route.Station(_g.Stage)); }
    }

    private void OpenEnd(string text, params (string, bool, Action)[] buttons)
    {
        _endOpen = _end.Visible = true; _endText.Text = text;
        foreach (var c in _endButtons.GetChildren()) c.QueueFree();
        foreach (var (t, main, act) in buttons) { var b = Slab(t, main, act); _endButtons.AddChild(b); if (main) b.GrabFocus(); }
        _end.Modulate = Colors.Transparent; CreateTween().TweenProperty(_end, "modulate:a", 1, .3);
    }

    /// 촬영용: 말풍선과 효과만 남기고 화면 글자를 숨긴다.
    public void Clean() { _clean = true; foreach (var c in new[] { _play, _title, _end, _dawn }) c.Scale = Vector2.Zero; }
    private bool _clean;

    public void Pop(Vector2 at, string text, bool big)
    {
        if (!big && _pops.GetChildCount() > 7) return;   // 숫자가 도시를 덮지 않게 한다
        var p = new Burst(text, big); _pops.AddChild(p); var view = _root.Size; var h = p.Half * 1.35f;
        if (_clean) p.Position = new Vector2(Mathf.Clamp(at.X, h.X + 20, view.X - h.X - 20), Mathf.Clamp(at.Y, h.Y + 800, view.Y - h.Y - 330));
        else p.Position = new Vector2(Mathf.Clamp(at.X, h.X + (at.Y < 480 ? 520 : 20), view.X - h.X - (big ? 440 : 420)), Mathf.Clamp(at.Y, h.Y + 170, view.Y - h.Y - 200));
        if (big && !Settings.Calm) p.RotationDegrees = -5;
        var t = CreateTween().SetParallel();
        if (!Settings.Calm) { p.Scale = Vector2.One * .5f; t.TweenProperty(p, "scale", Vector2.One, .24).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out); }
        if (!big) t.TweenProperty(p, "position:y", p.Position.Y - 48, 1.1);
        t.TweenProperty(p, "modulate:a", 0, .15).SetDelay(big ? 1.1 : .95); t.Chain().TweenCallback(Callable.From(p.QueueFree));
    }

    public void Shout(Vector2 at, string text)
    {
        foreach (var c in _pops.GetChildren()) if (c is Burst b && b.Half.X > 120) b.QueueFree();
        Pop(at, text, true);
    }

    public void Surge(Vector2 at, int n)
    {
        foreach (var c in _pops.GetChildren()) if (c is Burst b && b.Half.X > 120) b.QueueFree();   // 큰 효과음은 한 번에 하나만
        Pop(at, F("SURGE", n), true);
    }

    public void Step(float dt, Vector2 mouse)
    {
        if (_debug.Visible) _debug.Text = $"{Engine.GetFramesPerSecond():0} FPS · {_g.Crowd.Count:N0}명 · 계산 {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0}ms";
        if (_dawn.Visible && IsInstanceValid(_bank)) { _shownBank = Math.Abs(_shownBank - _g.StarBank) < 1 ? _g.StarBank : Mathf.Lerp(_shownBank, _g.StarBank, 1 - Math.Exp(-7 * dt)); _bank.Text = "★ " + Num.Of(_shownBank); }
        if (_g.Mode == Mode.Play)
        {
            _shown = Mathf.Abs(_shown - _g.Lit) < 3 ? _g.Lit : Mathf.Lerp(_shown, _g.Lit, 1 - Mathf.Exp(-9 * dt));
            _remain.Text = Mathf.Max(0, Mathf.RoundToInt(_shown) - _g.Goal).ToString("N0"); _power.Text = Num.Of(_g.Power); _clock.Set(_g.TimeLeft, _g.NightLength);
            _combo.Text = _g.Combo < 30 ? " " : string.Format(Tr("COMBO"), Num.Of(_g.Combo)) + $"  ×{_g.ComboPay:0.0}"; _combo.PivotOffset = new Vector2(0, 30); _combo.Scale = Vector2.One * (1 + Mathf.Min(.35f, _g.Combo / 6000f));
            for (int i = 0; i < _breakers.Length; i++)
            {
                var u = (Upgrade)i; float c = _g.Cost(u); bool max = u == Upgrade.Drone && _g.Drones.Count >= Balance.MaxDrones, open = _g.Unlocked(u);
                _breakers[i].Set(_g.Levels[i], c, max, open && !max && _g.Power >= c, open);
            }
            for (int i = 0; i < _skills.Length; i++) { var k = (Skill)i; _skills[i].Set(_g.Unlocked(k), 1 - _g.Cooldown[i] / _g.CooldownOf(k)); }
            _gauge.Set(Mathf.Max(0, _g.Lit - _g.Goal) / (float)(_g.City.TotalLit - _g.Goal)); _fuse.Set(_g.Meter, mouse);
        }
        else if (!_endOpen)
        {
            if (_g.Mode == Mode.Home && _g.ModeTime > 5.2f) OpenEnd("END_HOME", ("END_OFF", true, () => OnChoose?.Invoke(true)), ("END_KEEP", false, () => OnChoose?.Invoke(false)));
            if (_g.Mode == Mode.LightsOut && _g.ModeTime > 5.6f) OpenEnd("END_PHONE", ("OPEN_SKY", true, () => OnLeave?.Invoke()));
            if (_g.Mode == Mode.KeepOn && _g.ModeTime > 2.6f) OpenEnd("END_STAY", ("OPEN_SKY", true, () => OnLeave?.Invoke()));
        }
    }
}
