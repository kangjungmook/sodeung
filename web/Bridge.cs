using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Sodeung.Core;

/// 규칙(C#)과 화면(JS)을 잇는다. 규칙은 계산하지 않고 그대로 전달만 한다.
public static partial class Bridge
{
    private static Game _g = null!;
    private static float[] _win = [], _gold = [], _box = [], _tank = [], _people = [], _drone = [], _badge = [];
    private static readonly StringBuilder _events = new();
    private static float _goldShown = -1;

    public static void Main() { }

    [JSImport("batch", "view")] private static partial void Batch(string name, int stride, [JSMarshalAs<JSType.MemoryView>] Span<byte> data);
    private static void Send(string name, int stride, float[] data, int count = -1) => Batch(name, stride, MemoryMarshal.AsBytes(data.AsSpan(0, count < 0 ? data.Length : count * stride)));

    /// 진행에 맞는 도시를 만들고 움직이지 않는 그림을 보낸다.
    [JSExport] public static void Open(string save, int maxPeople, int seed)
    {
        Progress? p = null;
        try { if (save.Length > 0) p = JsonSerializer.Deserialize(save, SaveContext.Default.Progress); } catch (JsonException) { }
        _g = Game.From(p, maxPeople, seed); var c = _g.City; _goldShown = -1;
        Send("road", 6, c.Flats.SelectMany(f => new[] { f.X, f.Z, f.W, f.D, 0, 0 }).ToArray());
        Send("shadow", 6, c.Boxes.Where(b => b.Building >= 0).SelectMany(Shape).ToArray());
        Send("box", 6, c.Boxes.SelectMany(Shape).ToArray());
        Send("tank", 6, c.Tanks.SelectMany(t => new[] { t.X, t.Y + t.Height / 2, t.Z, t.Radius, t.Height, t.Radius }).ToArray());
        Send("tree", 6, c.Trees.SelectMany(t => new[] { t.X, t.Z, t.Size, t.Seed, 0, 0 }).ToArray());
        _win = new float[c.Windows.Length * 6]; _gold = new float[c.Windows.Length * 6]; _box = new float[c.Boxes.Count * 6]; _tank = new float[c.Tanks.Count * 6];
        _people = new float[maxPeople * 6]; _drone = new float[Balance.MaxDrones * 6]; _badge = new float[c.Buildings.Count * 6]; _g.WallsDirty = _g.WindowsDirty = true;
    }
    private static float[] Shape(Box b) => [b.X, b.Y, b.Z, b.W, b.H, b.D];

    [JSExport] public static string Info() => FormattableString.Invariant($"[{_g.City.Half},{_g.City.HomeX},{_g.City.HomeY},{_g.City.HomeZ},{_g.City.TotalLit}]");
    [JSExport] public static string Stars()
    {
        var s = new StringBuilder("[");
        foreach (var d in Constellation.All) s.Append(s.Length > 1 ? "," : "").Append(FormattableString.Invariant($"[\"{d.Id}\",{(d.Parent is { } p ? (int)p : -1)},{d.X},{d.Y},{d.Max}]"));
        return s.Append(']').ToString();
    }
    [JSExport] public static double[] StarAt(int i) { var s = (Star)i; int lv = _g.Stars[i]; return [lv, Constellation.Cost(s, lv), Constellation.Value(s, lv), Constellation.Value(s, lv + 1), _g.CanSee(s) ? 1 : 0]; }
    /// 업무 일지: 기록, 달성 수, 다음 목표, 칸 수
    [JSExport] public static double[] JournalAt(int i) { long v = _g.Records[i]; int n = Journal.Done(i, v); return [v, n, n < Journal.Goals[i].Length ? Journal.Goals[i][n] : 0, Journal.Goals[i].Length, _g.GoalsDone * Journal.Bonus]; }
    [JSExport] public static double[] ShopAt(int i) { var u = (Upgrade)i; return [_g.Levels[i], _g.Cost(u), _g.Unlocked(u) ? 1 : 0, u == Upgrade.Drone && _g.Drones.Count >= Balance.MaxDrones ? 1 : 0]; }
    [JSExport] public static double[] SkillAt(int i) { var k = (Skill)i; return [_g.Unlocked(k) ? 1 : 0, 1 - _g.Cooldown[i] / _g.CooldownOf(k)]; }

    [JSExport] public static double[] State() =>
    [
        (int)_g.Mode, _g.ModeTime, _g.Now, _g.Lit, _g.Goal, _g.City.TotalLit, _g.Power, _g.Meter, _g.Combo, _g.ComboPay, _g.TimeLeft, _g.NightLength, _g.Fever ? 1 : 0, _g.PhoneTime,
        _g.Stage, _g.Nights, _g.StarBank, _g.NightOff, _g.NightTrips, _g.NightCombo, _g.NightStars, _g.Cleared ? 1 : 0, _g.Crowd.Count, _g.TotalOff, _g.Val(Star.Emp), _g.BrushSize, Balance.Stages,
    ];

    [JSExport] public static string Step(float dt)
    {
        _g.Step(dt); Draw(); _events.Clear();
        foreach (var e in _g.Events) _events.Append(FormattableString.Invariant($"{e.Kind}|{e.X:0.##}|{e.Y:0.##}|{e.Z:0.##}|{e.Amount}|{e.Text}\n"));
        _g.Events.Clear(); return _events.ToString();
    }
    [JSExport] public static string Bolt() => string.Join('|', _g.BoltPath.Select(b => FormattableString.Invariant($"{b.X:0.#},{b.Y:0.#},{b.Z:0.#}")));
    [JSExport] public static bool Sweep(float ox, float oy, float oz, float dx, float dy, float dz) => _g.SweepRay(ox, oy, oz, dx, dy, dz);
    [JSExport] public static void Stir(float x, float z, float vx, float vz, float r) { var c = _g.Crowd; (c.StirX, c.StirZ, c.StirVx, c.StirVz, c.StirRadius) = (x, z, vx, vz, r); }
    [JSExport] public static void Start() => _g.Start();
    [JSExport] public static void OpenSky() => _g.OpenSky();
    [JSExport] public static void Choose(bool off) => _g.Choose(off);
    [JSExport] public static void Leave() => _g.Leave();
    [JSExport] public static bool Buy(int i) => _g.Buy((Upgrade)i);
    [JSExport] public static bool Use(int i, float x, float z) => _g.Use((Skill)i, x, z);
    [JSExport] public static bool Light(int i) => _g.Light((Star)i);
    [JSExport] public static string Save() => JsonSerializer.Serialize(_g.SaveNext(), SaveContext.Default.Progress);

    /// 바뀐 그림만 다시 보낸다. 배치는 src/CityView.cs와 같다.
    private static void Draw()
    {
        var c = _g.City;
        if (_g.WallsDirty)
        {
            for (int i = 0; i < c.Boxes.Count; i++) { var x = c.Boxes[i]; int b = x.Building, o = i * 6; _box[o] = _g.BoxT[i * 2]; _box[o + 1] = _g.BoxT[i * 2 + 1]; _box[o + 2] = b < 0 ? 0 : c.Buildings[b].Top; _box[o + 3] = b < 0 ? 0 : c.Buildings[b].Tone; _box[o + 4] = (int)x.Part; _box[o + 5] = x.Seed; }
            for (int i = 0; i < c.Tanks.Count; i++) { var b = c.Buildings[c.Tanks[i].Building]; int k = b.Boxes[0] * 2, o = i * 6; _tank[o] = _g.BoxT[k]; _tank[o + 1] = _g.BoxT[k + 1]; _tank[o + 2] = b.Top; }
            Send("box+", 6, _box); Send("tank+", 6, _tank); _g.WallsDirty = false;
        }
        float gold = _g.Mode == Mode.Play ? _g.GoldChance : 0;
        if (gold != _goldShown)
        {
            _goldShown = gold;
            for (int i = 0; i < c.Windows.Length; i++) { var w = c.Windows[i]; int o = i * 6; _gold[o] = w.X; _gold[o + 1] = w.Y; _gold[o + 2] = w.Z; _gold[o + 3] = (w.Nz == 1 ? 0 : w.Nz == -1 ? 1 : w.Nx == 1 ? 2 : 3) + (w.Door ? 4 : 0) + (gold > 0 && !w.Door && i != c.Home && _g.IsGold(i) ? 8 : 0); _gold[o + 4] = w.W; _gold[o + 5] = w.H; }
            Send("window", 6, _gold);
        }
        if (_g.WindowsDirty)
        {
            for (int i = 0; i < c.Windows.Length; i++) { int o = i * 6; _win[o] = c.Windows[i].Seed; _win[o + 1] = _g.WindowT[i * 2]; _win[o + 2] = _g.WindowT[i * 2 + 1]; _win[o + 3] = _g.WallT[i * 2]; _win[o + 4] = _g.WallT[i * 2 + 1]; }
            Send("window+", 6, _win); _g.WindowsDirty = false;
        }
        var p = _g.Crowd;
        for (int i = 0; i < p.Count; i++) { int o = i * 6; _people[o] = p.X[i]; _people[o + 1] = p.Z[i]; _people[o + 2] = p.Hop[i]; _people[o + 3] = p.Phase[i]; _people[o + 4] = p.Seed[i]; _people[o + 5] = p.Size[i]; }
        Send("person", 6, _people, p.Count);
        int n = 0;
        if (_g.Mode == Mode.Play) foreach (var d in _g.Drones) { int o = n * 6; _drone[o] = d.X; _drone[o + 1] = d.Y + MathF.Sin(_g.Now * 4 + n) * .3f; _drone[o + 2] = d.Z; n++; }
        Send("drone", 6, _drone, n); n = 0;
        if (_g.Mode == Mode.Play) foreach (var b in c.Buildings) { if (!b.Generator && b.ReviveAt <= 0) continue; int o = n++ * 6; _badge[o] = b.X; _badge[o + 1] = b.Top + 4.5f; _badge[o + 2] = b.Z; _badge[o + 3] = b.ReviveAt > 0 ? 1 : 0; _badge[o + 4] = 1.5f; }
        Send("badge", 6, _badge, n);
    }
}

[JsonSerializable(typeof(Progress))] internal partial class SaveContext : JsonSerializerContext;
