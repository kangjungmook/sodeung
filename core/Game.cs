namespace Sodeung.Core;

public enum Mode { Title, Play, Blackout, Home, LightsOut, KeepOn }
public enum EventKind { Tick, SoftTick, Boom, SmallBoom, Trip, Surge, Hint, ModeChanged }
public readonly record struct GameEvent(EventKind Kind, float X = 0, float Y = 0, float Z = 0, int Amount = 0, string Text = "");

public sealed class Drone { public float X, Y, Z, Cooldown; public int Target = -1; }

public sealed record Progress(int Night, int Power, int[] Levels);

/// 게임 규칙 전부. 화면은 이 상태를 읽기만 하고 Events를 받아 연출한다.
public sealed class Game
{
    public readonly City City;
    public readonly Crowd Crowd;
    public readonly List<GameEvent> Events = [];
    public readonly List<Drone> Drones = [];
    public readonly int[] Levels = new int[3];

    public Mode Mode { get; private set; } = Mode.Title;
    public float Now { get; private set; }
    public float ModeTime { get; private set; }
    public int Lit { get; private set; }
    public int Power { get; private set; }
    public int Night { get; private set; } = 1;
    public int Surges { get; private set; }
    public float Meter { get; private set; }
    public float PhoneTime { get; private set; } = -1;

    // 셰이더로 보내는 [바뀐 시각, 상태] 쌍
    public readonly float[] WindowT, WallT, BoxT;
    public bool WindowsDirty = true, WallsDirty = true;

    private readonly Rng _r;
    private float _lastSweep, _relight, _flowAt;
    private bool _flowDirty = true, _hinted;

    public Game(City city, int maxPeople = 20000, int seed = 11)
    {
        City = city; Crowd = new Crowd(city, maxPeople); _r = new Rng(seed);
        WindowT = new float[city.Windows.Length * 2]; WallT = new float[city.Windows.Length * 2]; BoxT = new float[city.Boxes.Count * 2];
        for (int i = 0; i < city.Windows.Length; i++) { WindowT[i * 2] = WallT[i * 2] = -99; WindowT[i * 2 + 1] = city.Windows[i].On ? 1 : 0; WallT[i * 2 + 1] = 1; }
        for (int i = 0; i < city.Boxes.Count; i++) { BoxT[i * 2] = -99; BoxT[i * 2 + 1] = 1; }
        Lit = city.TotalLit;
        Crowd.Scatter(Balance.Ambient);
    }

    public Progress Save() => new(Night, Power, [.. Levels]);
    public void Load(Progress p)
    {
        Night = Math.Max(1, p.Night); Power = Math.Max(0, p.Power);
        for (int i = 0; i < 3 && i < p.Levels.Length; i++) Levels[i] = Math.Clamp(p.Levels[i], 0, 60);
        while (Drones.Count < Math.Min(Levels[2], Balance.MaxDrones)) AddDrone();
    }

    public void Start() { if (Mode != Mode.Title) return; SetMode(Mode.Play); Events.Add(new(EventKind.Hint, Text: "HINT_SWEEP")); }

    private void SetMode(Mode m) { Mode = m; ModeTime = 0; _flowDirty = true; Events.Add(new(EventKind.ModeChanged)); }

    // ---------- 플레이어 행동 ----------

    /// 광선이 맞은 건물의 창문을 끈다. 맞은 건물이 있으면 true.
    public bool SweepRay(float ox, float oy, float oz, float dx, float dy, float dz)
    {
        Building? best = null; float bt = float.MaxValue; int nx = 0, nz = 0;
        foreach (var b in City.Buildings)
        {
            float lo = 0, hi = float.MaxValue; int ax = -1;
            if (!Slab(ox, dx, b.X - b.W / 2, b.X + b.W / 2, 0, ref lo, ref hi, ref ax) || !Slab(oy, dy, b.Base, b.Top, 1, ref lo, ref hi, ref ax) || !Slab(oz, dz, b.Z - b.D / 2, b.Z + b.D / 2, 2, ref lo, ref hi, ref ax)) continue;
            if (lo >= bt) continue;
            bt = lo; best = b; nx = ax == 0 ? -MathF.Sign(dx) : 0; nz = ax == 2 ? -MathF.Sign(dz) : 0;
        }
        if (best == null) return false;
        if (Mode == Mode.Play && (nx != 0 || nz != 0)) Sweep(ox + dx * bt, oy + dy * bt, oz + dz * bt, nx, nz, best);
        return true;
    }

    private static bool Slab(float o, float d, float a, float b, int axis, ref float lo, ref float hi, ref int hit)
    {
        if (MathF.Abs(d) < 1e-7f) return o >= a && o <= b;
        float t0 = (a - o) / d, t1 = (b - o) / d;
        if (t0 > t1) (t0, t1) = (t1, t0);
        if (t0 > lo) { lo = t0; hit = axis; }
        hi = MathF.Min(hi, t1);
        return lo <= hi;
    }

    private void Sweep(float x, float y, float z, int nx, int nz, Building b)
    {
        int k = Erase(b, x, y, z, nx, nz, Balance.Brush(Levels[0]));
        if (k == 0) return;
        Events.Add(new(EventKind.Tick));
        Power += k; _lastSweep = Now; Meter = MathF.Min(1, Meter + k * Balance.MeterPerWindow);
        if (_r.Next() < .35f) Crowd.SpawnFrom(b);
        if (Meter >= 1) Surge(b); else TryTrip(b, true);
        if (!_hinted && Surges == 0 && City.TotalLit - Lit > 25) { _hinted = true; Events.Add(new(EventKind.Hint, Text: "HINT_KEEP")); }
    }

    public bool Buy(Upgrade u)
    {
        int i = (int)u, c = Balance.Cost(u, Levels[i]);
        if (Mode != Mode.Play || Power < c || Balance.Maxed(u, Levels[i])) return false;
        Power -= c; Levels[i]++;
        if (u == Upgrade.Drone) AddDrone();
        return true;
    }

    public void Choose(bool lightsOut)
    {
        if (Mode != Mode.Home) return;
        if (lightsOut) { Set(City.Home, false, 0); Events.Add(new(EventKind.Boom, Amount: 300)); SetMode(Mode.LightsOut); }
        else SetMode(Mode.KeepOn);
    }

    public void NextNight()
    {
        if (Mode != Mode.LightsOut && Mode != Mode.KeepOn) return;
        Night++; Meter = 0; PhoneTime = -1;
        for (int i = 0; i < City.Windows.Length; i++)
            if (City.Windows[i].Start) Set(i, true, Dist(City.Windows[i].X, City.Windows[i].Z) / 80 + City.Windows[i].Seed * .7f);
        foreach (var b in City.Buildings) { b.Tripped = false; b.Waiting = 0; Paint(b, true, Now + Dist(b.X, b.Z) / 80); }
        Crowd.Clear(); Crowd.Scatter(Balance.Ambient);
        SetMode(Mode.Play);
        Events.Add(new(EventKind.Hint, Amount: Night, Text: "HINT_NIGHT"));
    }

    private static float Dist(float x, float z) => MathF.Sqrt(x * x + z * z);

    // ---------- 규칙 ----------

    private int Erase(Building b, float x, float y, float z, int nx, int nz, float radius)
    {
        int k = 0; float r2 = radius * radius;
        foreach (int id in b.Windows)
        {
            ref var w = ref City.Windows[id];
            if (!w.On || w.Nx != nx || w.Nz != nz) continue;
            float d = (w.X - x) * (w.X - x) + (w.Y - y) * (w.Y - y) + (w.Z - z) * (w.Z - z);
            if (d < r2 && Set(id, false, MathF.Sqrt(d) * .014f)) k++;
        }
        return k;
    }

    private bool Set(int id, bool on, float delay)
    {
        ref var w = ref City.Windows[id];
        if (w.On == on) return false;
        w.On = on; WindowT[id * 2] = Now + delay; WindowT[id * 2 + 1] = on ? 1 : 0; WindowsDirty = true;
        if (w.Building >= 0) { int d = on ? 1 : -1; Lit += d; City.Buildings[w.Building].Lit += d; }
        return true;
    }

    private void Paint(Building b, bool day, float t)
    {
        float s = day ? 1 : 0;
        foreach (int i in b.Boxes) { BoxT[i * 2] = t; BoxT[i * 2 + 1] = s; }
        void Wall(int i) { WallT[i * 2] = day ? t + City.Windows[i].Y / 60 : t + (b.Top - City.Windows[i].Y) / 85; WallT[i * 2 + 1] = s; }
        foreach (int i in b.Windows) Wall(i);
        foreach (int i in b.Doors) Wall(i);
        if (b.Id == City.HomeBuilding) Wall(City.Home);
        WallsDirty = WindowsDirty = true;
    }

    private int Trip(Building b, float delay)
    {
        if (b.Tripped) return 0;
        b.Tripped = true; int n = 0;
        foreach (int id in b.Windows) if (Set(id, false, delay + (b.Top - City.Windows[id].Y) / 85)) n++;
        Paint(b, false, Now + delay);
        b.Waiting = (int)MathF.Round(b.StartLit * Balance.PeoplePerWindow); b.EmitAt = Now + delay + .12f; _flowDirty = true;
        return n;
    }

    private void TryTrip(Building b, bool loud)
    {
        if (b.Tripped || b.Lit > b.StartLit * Balance.TripRatio) return;
        int m = Trip(b, 0) * Balance.TripPower;
        if (m == 0) return;
        Power += m; Events.Add(new(EventKind.Trip, b.X, b.Top + 4, b.Z, m));
        if (loud) Events.Add(new(EventKind.SmallBoom));
    }

    private void Surge(Building b)
    {
        Surges++; Meter = 0;
        int n = Trip(b, .05f); float r = Balance.Reach(Levels[1]);
        foreach (var o in City.Buildings) { float d = Dist(o.X - b.X, o.Z - b.Z); if (o != b && d < r) n += Trip(o, .1f + d / 52); }
        Power += n * Balance.TripPower;
        Events.Add(new(EventKind.Surge, b.X, b.Top + 6, b.Z, n)); Events.Add(new(EventKind.Boom, Amount: n));
        if (Surges == 1) Events.Add(new(EventKind.Hint, Text: "HINT_CROWD"));
    }

    private void Finale()
    {
        var c = City.Buildings[0];
        foreach (var o in City.Buildings) if (o.Lit > c.Lit) c = o;
        foreach (var o in City.Buildings) Trip(o, .15f + Dist(o.X - c.X, o.Z - c.Z) / 60);
        Events.Add(new(EventKind.Boom, Amount: 999)); SetMode(Mode.Blackout);
    }

    private void AddDrone() => Drones.Add(new Drone { X = _r.Range(-40, 40), Y = 50, Z = _r.Range(-40, 40) });

    // ---------- 매 프레임 ----------

    public void Step(float dt)
    {
        Now += dt; ModeTime += dt;
        if (_flowDirty && Now - _flowAt > .25f) { _flowDirty = false; _flowAt = Now; Crowd.Retarget(Mode is not (Mode.Play or Mode.Title)); }
        foreach (var b in City.Buildings)
        {
            if (b.Waiting <= 0 || Now < b.EmitAt) continue;
            int n = Math.Min(b.Waiting, (int)MathF.Ceiling(b.StartLit * 1.4f * dt + _r.Next()));
            b.Waiting -= n;
            while (n-- > 0) Crowd.SpawnFrom(b);
        }
        if (Mode == Mode.Play)
        {
            if (Now - _lastSweep > Balance.MeterGrace) Meter = MathF.Max(0, Meter - dt * Balance.MeterDecay);
            Relight(dt);
            foreach (var d in Drones) Fly(d, dt);
            if (Lit <= City.TotalLit * Balance.FinaleRatio) Finale();
        }
        else if (Mode == Mode.Blackout && ModeTime > 1.8f) SetMode(Mode.Home);
        else if (Mode == Mode.LightsOut && ModeTime > 1.3f && PhoneTime < 0) PhoneTime = Now;
        Crowd.Step(dt, Mode is not (Mode.Play or Mode.Title));
    }

    private void Relight(float dt)
    {
        if ((_relight -= dt) > 0) return;
        _relight = .8f / Night;
        var b = City.Buildings[_r.Int(City.Buildings.Count)];
        if (b.Tripped || b.Lit >= b.StartLit) return;
        for (int tries = 0, done = 0; tries < 24 && done <= Night; tries++)
        {
            int id = b.Windows[_r.Int(b.Windows.Count)];
            if (City.Windows[id].Start && Set(id, true, 0)) done++;
        }
    }

    private void Fly(Drone d, float dt)
    {
        d.Cooldown -= dt;
        if (d.Target < 0 || !City.Windows[d.Target].On)
        {
            d.Target = -1; float bd = float.MaxValue;
            for (int i = 0; i < 60; i++)
            {
                int j = _r.Int(City.Windows.Length); ref var w = ref City.Windows[j];
                if (j == City.Home || !w.On) continue;
                float q = (w.X - d.X) * (w.X - d.X) + (w.Y - d.Y) * (w.Y - d.Y) + (w.Z - d.Z) * (w.Z - d.Z);
                if (q < bd) { bd = q; d.Target = j; }
            }
        }
        if (d.Target < 0) return;
        var t = City.Windows[d.Target];
        float x = t.X + t.Nx * 2.5f - d.X, y = t.Y - d.Y, z = t.Z + t.Nz * 2.5f - d.Z, l = MathF.Sqrt(x * x + y * y + z * z), s = MathF.Min(1, dt * 36 / MathF.Max(l, .01f));
        d.X += x * s; d.Y += y * s; d.Z += z * s;
        if (l > 2.5f || d.Cooldown > 0) return;
        d.Cooldown = .14f;
        var b = City.Buildings[t.Building];
        Power += Erase(b, t.X, t.Y, t.Z, t.Nx, t.Nz, 4); Events.Add(new(EventKind.SoftTick)); TryTrip(b, false);
    }
}
