using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 임시 효과음. 전부 코드로 합성하며, 정식 음원이 생기면 이 클래스만 바꾸면 된다.
public partial class Sfx : Node
{
    private const int Rate = 44100;
    private static readonly int[] Scale = [0, 3, 5, 7, 10];
    private readonly AudioStreamWav[] _ticks = new AudioStreamWav[15];
    private readonly AudioStreamPlayer _tick = new() { MaxPolyphony = 10 }, _soft = new() { MaxPolyphony = 6, VolumeDb = -10 }, _boom = new() { MaxPolyphony = 3 }, _hum = new(), _murmur = new();
    private readonly RandomNumberGenerator _r = new();
    private AudioStreamWav _boomWav = null!;
    private float _last, _t; private int _n;

    public override void _Ready()
    {
        var limit = new AudioEffectHardLimiter { CeilingDb = -1 };
        AudioServer.AddBusEffect(AudioServer.GetBusIndex("Master"), limit);
        for (int i = 0; i < 15; i++) { float f = 330 * Mathf.Pow(2, (Scale[i % 5] + 12 * (i / 5)) / 12f); _ticks[i] = Tone(.12f, t => .42f * Noise() * Mathf.Exp(-t * 160) + .13f * Tri(f * t) * Mathf.Exp(-t * 38)); }
        _boomWav = Boom();
        float lp = 0, lp2 = 0;
        _hum.Stream = Tone(2, t => .10f * Sin(60 * t) + .05f * Sin(120 * t) + .018f * Sin(180 * t), true);
        _murmur.Stream = Tone(4, t => { lp += (Noise() - lp) * .05f; lp2 += (lp - lp2) * .01f; return (lp - lp2) * .9f * (.8f + .2f * Sin(t * .5f)); }, true);
        foreach (var p in new[] { _tick, _soft, _boom, _hum, _murmur }) AddChild(p);
        _hum.VolumeDb = _murmur.VolumeDb = -80; _hum.Play(); _murmur.Play();
    }

    private float Noise() => _r.RandfRange(-1, 1);
    private static float Sin(float x) => Mathf.Sin(Mathf.Tau * x);
    private static float Tri(float x) => 4 * Mathf.Abs(x - Mathf.Floor(x + .5f)) - 1;

    private static AudioStreamWav Tone(float seconds, Func<float, float> f, bool loop = false)
    {
        int n = (int)(seconds * Rate); var data = new byte[n * 2];
        for (int i = 0; i < n; i++) { short v = (short)(Mathf.Clamp(f(i / (float)Rate), -1, 1) * 32000); data[i * 2] = (byte)v; data[i * 2 + 1] = (byte)(v >> 8); }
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

    public void Tick() { if (_t - _last < .026f) return; _last = _t; Play(_tick); }
    public void SoftTick() => Play(_soft);
    private void Play(AudioStreamPlayer p) { p.Stream = _ticks[_n++ % 15]; p.PitchScale = _r.RandfRange(.98f, 1.02f); p.Play(); }
    public void Boom(float power) { _boom.Stream = _boomWav; _boom.VolumeDb = Mathf.LinearToDb(Mathf.Clamp(power, .1f, 1)); _boom.PitchScale = _r.RandfRange(.95f, 1.05f); _boom.Play(); }

    public void Step(Game g, float dt)
    {
        _t += dt; float k = 1 - Mathf.Exp(-3 * dt);
        float hum = g.Mode == Mode.Title ? 0 : .4f * g.Lit / g.City.TotalLit, crowd = Mathf.Min(.6f, g.Crowd.Count / 9000f);
        _hum.VolumeDb = Mathf.LinearToDb(Mathf.Max(.0001f, Mathf.Lerp(Mathf.DbToLinear(_hum.VolumeDb), hum, k)));
        _murmur.VolumeDb = Mathf.LinearToDb(Mathf.Max(.0001f, Mathf.Lerp(Mathf.DbToLinear(_murmur.VolumeDb), crowd, k)));
    }
}
