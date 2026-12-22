using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 소리 전부. 효과음은 코드로 합성하고 음악은 tools/make_music.py가 만든 줄기를 상황에 맞춰 겹친다.
/// 장면을 새로 열어도 음악이 끊기지 않게 창 전체에 하나만 둔다.
public partial class Sfx : Node
{
    private const int Rate = 44100;
    private static readonly int[] Scale = [0, 3, 5, 7, 10];
    private const int Notes = 20;
    private readonly AudioStreamWav[] _ticks = new AudioStreamWav[Notes];
    private readonly AudioStreamPlayer _tick = new() { MaxPolyphony = 14 }, _soft = new() { MaxPolyphony = 6, VolumeDb = -13 }, _boom = new() { MaxPolyphony = 3 }, _fx = new() { MaxPolyphony = 8 }, _murmur = new();
    private readonly AudioStreamPlayer _night = new() { Bus = "Music" }, _dawn = new() { Bus = "Music" };
    private AudioStreamSynchronized _stems = null!;
    private readonly RandomNumberGenerator _r = new();
    private AudioStreamWav _boomWav = null!, _coin = null!, _star = null!, _switch = null!, _zap = null!, _rise = null!, _bell = null!;
    private float _last, _t, _tune, _drum; private int _n;

    public static Sfx Get(Node from)
    {
        var root = from.GetTree().Root; if (root.GetNodeOrNull<Sfx>("Sfx") is { } old) return old;
        var s = new Sfx { Name = "Sfx", ProcessMode = ProcessModeEnum.Always }; root.CallDeferred(Node.MethodName.AddChild, s); s.Build(); return s;
    }

    private void Build()
    {
        AudioServer.AddBusEffect(AudioServer.GetBusIndex("Master"), new AudioEffectHardLimiter { CeilingDb = -1 });
        for (int i = 0; i < Notes; i++)
        {
            // 딸깍 하는 스위치 + 나무 건반. 이어서 끌수록 한 음씩 올라간다
            float f = 220 * Mathf.Pow(2, (Scale[i % 5] + 12 * (i / 5)) / 12f), v = 1 - i * .022f;
            _ticks[i] = Tone(.30f, t => v * (.30f * Noise() * Mathf.Exp(-t * 420) + .36f * Sin(f * t) * Mathf.Exp(-t * 17) + .13f * Sin(f * 4 * t) * Mathf.Exp(-t * 48)) * Mathf.Min(1, t * 1500));
        }
        _boomWav = Boom();
        _coin = Tone(.5f, t => .26f * (Sin(1760 * t) * Mathf.Exp(-t * 14) + (t > .07f ? Sin(2637 * t) * Mathf.Exp(-(t - .07f) * 9) : 0)));
        _star = Tone(1.4f, t => { float x = 0; for (int i = 0; i < 4; i++) { float a = t - i * .06f; if (a > 0) x += Sin(880 * Mathf.Pow(2, new[] { 0, 7, 12, 19 }[i] / 12f) * a) * Mathf.Exp(-a * 5); } return x * .15f; });
        _switch = Tone(.12f, t => .5f * Noise() * Mathf.Exp(-t * 260) + .3f * Sin(180 * t) * Mathf.Exp(-t * 60) + (t > .045f ? .35f * Noise() * Mathf.Exp(-(t - .045f) * 340) : 0));
        float z = 0; _zap = Tone(.7f, t => { z += (Noise() - z) * .5f; return z * Mathf.Exp(-t * 7) * (Sin(47 * t) > 0 ? .9f : .25f); });
        _rise = Tone(.9f, t => .22f * Tri(220 * Mathf.Pow(2, t * 2.2f) * .45f * (1 + t * .1f)) * Mathf.Min(1, t * 6) * Mathf.Min(1, (.9f - t) * 8));
        _bell = Tone(3, t => .22f * (Sin(440 * t) + .5f * Sin(660 * t) + .3f * Sin(1318 * t) * Mathf.Exp(-t * 4)) * Mathf.Exp(-t * 1.6f));
        float lp = 0, lp2 = 0;
        _murmur.Stream = Tone(4, t => { lp += (Noise() - lp) * .05f; lp2 += (lp - lp2) * .01f; return (lp - lp2) * .9f * (.8f + .2f * Sin(t * .5f)); }, true);
        _stems = new AudioStreamSynchronized { StreamCount = 3 };
        for (int i = 0; i < 3; i++) { _stems.SetSyncStream(i, Music(new[] { "night_floor", "night_drum", "night_tune" }[i])); _stems.SetSyncStreamVolume(i, i == 0 ? 0 : -60); }
        _night.Stream = _stems; _dawn.Stream = Music("dawn");
        foreach (var p in new[] { _tick, _soft, _boom, _fx, _murmur, _night, _dawn }) AddChild(p);
        _murmur.VolumeDb = _night.VolumeDb = _dawn.VolumeDb = -80;
        Ready += () => { _murmur.Play(); _night.Play(); _dawn.Play(); };
    }

    private static AudioStreamOggVorbis Music(string name) { var s = GD.Load<AudioStreamOggVorbis>($"res://audio/{name}.ogg"); s.Loop = true; return s; }
    private float Noise() => _r.RandfRange(-1, 1);
    private static float Sin(float x) => Mathf.Sin(Mathf.Tau * x);
    private static float Tri(float x) => 4 * Mathf.Abs(x - Mathf.Floor(x + .5f)) - 1;

    private static AudioStreamWav Tone(float seconds, Func<float, float> f, bool loop = false)
    {
        int n = (int)(seconds * Rate); var data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            float x = f(i / (float)Rate); if (!loop && n - i < 400) x *= (n - i) / 400f;
            short v = (short)(Mathf.Clamp(x, -1, 1) * 32000); data[i * 2] = (byte)v; data[i * 2 + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data, LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled, LoopEnd = n };
    }

    private AudioStreamWav Boom()
    {
        float a = 0, b = 0, lp = 0;
        return Tone(1.8f, t =>
        {
            a += Mathf.Max(30, 120 * Mathf.Pow(.25f, t / .7f)) / Rate; b += Mathf.Max(26, 210 * Mathf.Pow(.124f, t / 1.5f)) / Rate;
            float saw = 2 * (b - Mathf.Floor(b + .5f)); lp += (saw - lp) * Mathf.Lerp(.2f, .02f, Mathf.Min(1, t));
            return .62f * Sin(a) * Mathf.Exp(-t * 4.5f) + .24f * lp * Mathf.Exp(-t * 2.6f);
        });
    }

    private void Fx(AudioStreamWav w, float db = 0, float pitch = 1) { if (!IsInsideTree()) return; _fx.Stream = w; _fx.VolumeDb = db; _fx.PitchScale = pitch; _fx.Play(); }
    private void Note(AudioStreamPlayer p, int i) { if (!IsInsideTree()) return; p.Stream = _ticks[i]; p.PitchScale = 1; p.Play(); }

    /// 끊기지 않고 끄면 음이 올라가고, 꼭대기에서는 위쪽 다섯 음을 오르내린다.
    public void Tick()
    {
        if (_t - _last < .045f) return;
        if (_t - _last > .8f) _n = 0;
        _last = _t; int top = Notes - 1; Note(_tick, _n < top ? _n : top - Mathf.PosMod(_n * 2, 7)); _n++;
    }
    public void SoftTick() { Note(_soft, 10 + _r.RandiRange(0, 7)); }
    public void Coin() => Fx(_coin, -3);
    public void Star(int level) => Fx(_star, 0, Mathf.Pow(2, Scale[level % 5] / 12f));
    public void Switch() => Fx(_switch);
    public void Zap() => Fx(_zap, 2);
    public void Rise() => Fx(_rise);
    public void Bell() => Fx(_bell);
    public void Boom(float power) { if (!IsInsideTree()) return; _boom.Stream = _boomWav; _boom.VolumeDb = Mathf.LinearToDb(Mathf.Clamp(power, .1f, 1)); _boom.PitchScale = _r.RandfRange(.95f, 1.05f); _boom.Play(); }

    private static void Fade(AudioStreamPlayer p, float to, float k) => p.VolumeDb = Mathf.LinearToDb(Mathf.Max(.0001f, Mathf.Lerp(Mathf.DbToLinear(p.VolumeDb), to, k)));

    public void Step(Game g, float dt)
    {
        _t += dt; float k = 1 - Mathf.Exp(-3 * dt), slow = 1 - Mathf.Exp(-1.4f * dt);
        Fade(_murmur, g.Mode is Mode.Dawn or Mode.Title ? 0 : Mathf.Min(.55f, g.Crowd.Count / 9000f), k);
        // 낮은 박자부터 시작해 콤보가 쌓이면 북과 가락이 더해진다. 정전 직후와 마지막 장면은 조용하다
        bool play = g.Mode == Mode.Play, quiet = g.Mode is Mode.Blackout or Mode.Home or Mode.LightsOut or Mode.KeepOn;
        Fade(_night, play ? .62f : g.Mode == Mode.Title ? .42f : 0, quiet ? k * 2 : slow); Fade(_dawn, g.Mode == Mode.Dawn || g.Mode is Mode.LightsOut or Mode.KeepOn ? .6f : 0, slow);
        _drum = Mathf.Lerp(_drum, play ? .75f + .25f * Mathf.Min(1, g.Combo / 300f) : 0, slow); _tune = Mathf.Lerp(_tune, play && (g.Combo > 120 || g.Fever || g.TimeLeft < 10) ? 1 : g.Mode == Mode.Title ? .5f : .12f, slow);
        _stems.SetSyncStreamVolume(1, Mathf.LinearToDb(Mathf.Max(.001f, _drum))); _stems.SetSyncStreamVolume(2, Mathf.LinearToDb(Mathf.Max(.001f, _tune)));
        _night.PitchScale = Mathf.Lerp((float)_night.PitchScale, g.Fever ? 1.12f : 1, slow);
    }
}
