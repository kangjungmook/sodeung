namespace Sodeung.Core;

public enum Mode { Title, Play, Blackout, Dawn, Home, LightsOut, KeepOn }
public enum EventKind { Tick, SoftTick, Boom, SmallBoom, Trip, Surge, Hint, ModeChanged, Gold, Bolt, Emp, Siren, Fever, Revive, Comet }
public readonly record struct GameEvent(EventKind Kind, float X = 0, float Y = 0, float Z = 0, int Amount = 0, string Text = "");

public sealed class Drone { public float X, Y, Z, Cooldown; public int Target = -1; }

public sealed record Progress(int Stage = 0, int Nights = 0, long Stars = 0, int[]? Sky = null, long Off = 0, long Trips = 0, int BestCombo = 0, int BestSurge = 0, bool Ended = false, float PlayTime = 0);

/// 게임 규칙 전부. 화면은 이 상태를 읽기만 하고 Events를 받아 연출한다.
public sealed class Game
{
    public readonly City City;
    public readonly Crowd Crowd;
    public readonly List<GameEvent> Events = [];
    public readonly List<Drone> Drones = [];
    public readonly int[] Levels = new int[Balance.Upgrades];
    public readonly float[] Cooldown = new float[Balance.Skills];
    public readonly List<(float X, float Y, float Z)> BoltPath = [];

    public Mode Mode { get; private set; } = Mode.Title;
    public float Now { get; private set; }
    public float ModeTime { get; private set; }
    public int Lit { get; private set; }
    public float Power { get; private set; }
    public int Surges { get; private set; }
    public float Meter { get; private set; }
    public float PhoneTime { get; private set; } = -1;
    public int Combo { get; private set; }
    public float FeverLeft { get; private set; }
    public bool Fever => FeverLeft > 0;

    // 이번 밤
    public int Stage { get; private set; }
    public Weather Weather { get; private set; }
    public float TimeLeft { get; private set; }
    public float NightLength { get; private set; }
    public int NightOff { get; private set; }
    public int NightTrips { get; private set; }
    public int NightCombo { get; private set; }
    public int NightSurge { get; private set; }
    public long NightStars { get; private set; }
    public bool Cleared { get; private set; }

    // 영구 기록
    public readonly int[] Stars = new int[Constellation.Count];
    public long StarBank { get; private set; }
    public int Nights { get; private set; }
    public long TotalOff { get; private set; }
    public long TotalTrips { get; private set; }
    public int BestCombo { get; private set; }
    public int BestSurge { get; private set; }
    public float PlayTime { get; private set; }
    public bool Ended { get; private set; }

    public float Val(Star s) => Constellation.Value(s, Stars[(int)s]);
    /// 남은 불이 이만큼이면 대정전이 일어난다.
    public int Goal => (int)(City.TotalLit * Balance.FinaleRatio(Stage));
    public float Volt => Balance.Volt(Stage);
    public float Hand => Val(Star.Hand) * MathF.Pow(Balance.NightHand, Levels[(int)Upgrade.Hand]) * (Fever ? 2 : 1);
    public float BrushSize => (Val(Star.Brush) + Levels[(int)Upgrade.Brush] * .55f) * (Fever ? Balance.FeverBrush : 1);
    public float Reach => Val(Star.Reach) + Levels[(int)Upgrade.Reach] * 3;
    public float ChainChance => Stars[(int)Star.Chain] == 0 ? 0 : MathF.Min(.85f, Val(Star.Chain) + Levels[(int)Upgrade.Chain] * .06f);
    public float ComboPay => MathF.Min(Val(Star.Combo), 1 + Combo / 500f) * (Fever ? 2 : 1);
    public float GoldChance => MathF.Min(.08f, (Val(Star.Gold) + (Stars[(int)Star.Gold] > 0 ? Levels[(int)Upgrade.Gold] * .003f : 0)) * (Weather == Weather.Heat ? 3 : 1) + (Weather == Weather.Heat ? .012f : 0));
    public bool IsGold(int id) => City.Windows[id].Seed * 977.13f % 1 < GoldChance;
    public float PayRate => Val(Star.Pay) * ComboPay * (Weather == Weather.Match ? 2 : 1);
    public float Cost(Upgrade u) => Balance.Cost(u, Levels[(int)u]) * Val(Star.Cheap);
    public float CooldownOf(Skill k) => Balance.Cooldown(k) * Val(Star.Cooldown);
    public bool Unlocked(Upgrade u) => u switch { Upgrade.Drone => Stars[(int)Star.Drone] > 0, Upgrade.Chain => Stars[(int)Star.Chain] > 0, Upgrade.Gold => Stars[(int)Star.Gold] > 0, _ => true };
    public bool Unlocked(Skill k) => Stars[(int)Of(k)] > 0;
    public static Star Of(Skill k) => k switch { Skill.Lightning => Star.Lightning, Skill.Fever => Star.Fever, Skill.Emp => Star.Emp, _ => Star.Siren };
    public long[] Records => [TotalOff, TotalTrips, BestCombo, Nights];
    public int GoalsDone { get { int n = 0; var v = Records; for (int i = 0; i < v.Length; i++) n += Journal.Done(i, v[i]); return n; } }

    /// 지금 새벽이 오면 받을 별
    public long StarsNow => (long)(Balance.Stars(NightOff, Stage) * StarRate);
    private float StarRate => Val(Star.Harvest) * (1 + GoalsDone * Journal.Bonus) * (Weather == Weather.Meteor ? 2 : 1);

    // 셰이더로 보내는 [바뀐 시각, 상태] 쌍
    public readonly float[] WindowT, WallT, BoxT;
    public bool WindowsDirty = true, WallsDirty = true;

    private readonly Rng _r;
    private readonly float[] _hp, _hitAt;
    private float _lastSweep, _lastCombo, _relight, _flowAt, _rain;
    private bool _flowDirty = true, _hinted;

    public Game(City city, int maxPeople = Balance.MaxPeople, int seed = 11)
    {
        City = city; Crowd = new Crowd(city, maxPeople); _r = new Rng(seed);
        int n = city.Windows.Length;
        WindowT = new float[n * 2]; WallT = new float[n * 2]; BoxT = new float[city.Boxes.Count * 2]; _hp = new float[n]; _hitAt = new float[n];
        for (int i = 0; i < n; i++) { WindowT[i * 2] = WallT[i * 2] = -99; WindowT[i * 2 + 1] = city.Windows[i].On ? 1 : 0; WallT[i * 2 + 1] = 1; _hp[i] = 1; }
        for (int i = 0; i < city.Boxes.Count; i++) { BoxT[i * 2] = -99; BoxT[i * 2 + 1] = 1; }
        Lit = city.TotalLit;
        Crowd.Scatter(Balance.Ambient(City.N));
    }

    /// 저장된 진행에 맞는 도시로 게임을 만든다.
    public static Game From(Progress? p, int maxPeople = Balance.MaxPeople, int seed = 11)
    {
        p ??= new Progress(); int stage = Math.Max(0, p.Stage);
        var g = new Game(new City(Balance.CitySize(stage), Balance.Seed(stage)), maxPeople, seed); g.Load(p); return g;
    }

    public Progress Save() => new(Stage, Nights, StarBank, [.. Stars], TotalOff, TotalTrips, BestCombo, BestSurge, Ended, PlayTime);
    /// 다음 근무에 쓸 진행. 동네를 끝냈으면 다음 동네다.
    public Progress SaveNext() => Save() with { Stage = Cleared ? Stage + 1 : Stage };
    private void Load(Progress p)
    {
        Stage = Math.Max(0, p.Stage); Nights = Math.Max(0, p.Nights); StarBank = Math.Max(0, p.Stars);
        (TotalOff, TotalTrips, BestCombo, BestSurge, Ended, PlayTime) = (p.Off, p.Trips, p.BestCombo, p.BestSurge, p.Ended, p.PlayTime);
        for (int i = 0; p.Sky != null && i < Stars.Length && i < p.Sky.Length; i++) Stars[i] = Math.Clamp(p.Sky[i], 0, Constellation.All[i].Max);
    }

    /// 밤 근무를 시작한다. 전력과 그 밤의 강화는 처음부터, 별은 그대로.
    public void Start()
    {
        if (Mode is not (Mode.Title or Mode.Dawn) || Cleared) return;
        bool again = Mode == Mode.Dawn; Nights++;
        Array.Clear(Levels); Array.Clear(Cooldown); Drones.Clear();
        Power = Val(Star.Start); Meter = 0; Combo = NightOff = NightTrips = NightCombo = NightSurge = Surges = 0; NightStars = 0; FeverLeft = 0; PhoneTime = -1; _rain = 4;
        Weather = Nights < 4 || _r.Next() < .45f ? Weather.Clear : (Weather)(1 + _r.Int(5));
        TimeLeft = NightLength = Val(Star.Time);
        for (int i = 0; i < _hp.Length; i++) { _hp[i] = Volt; _hitAt[i] = 0; }
        for (int i = 0; i < City.Windows.Length; i++)
            if (City.Windows[i].Start) Set(i, true, again ? Dist(City.Windows[i].X, City.Windows[i].Z) / 110 + City.Windows[i].Seed * .4f : 0);
        foreach (var b in City.Buildings)
        {
            if (b.Tripped) Paint(b, true, Now + Dist(b.X, b.Z) / 110);
            b.Tripped = false; b.Waiting = 0; b.ReviveAt = 0; b.Generator = b.StartLit > 0 && b.Roll < Balance.GeneratorShare(Stage);
        }
        if (again) { Crowd.Clear(); Crowd.Scatter(Balance.Ambient(City.N)); }
        for (int i = 0; i < Stars[(int)Star.Drone]; i++) AddDrone();
        WindowsDirty = true; SetMode(Mode.Play);
        if (Weather != Weather.Clear) Events.Add(new(EventKind.Hint, Text: "W_" + Weather.ToString().ToUpperInvariant()));
        else if (Nights == 1) Events.Add(new(EventKind.Hint, Text: "HINT_SWEEP"));
        else if (Stage == 2 && NightOff == 0) Events.Add(new(EventKind.Hint, Text: "HINT_GEN"));
    }

    /// 시작 화면에서 별자리를 연다. 밤 결과는 없다.
    public void OpenSky() { if (Mode == Mode.Title) { Mode = Mode.Dawn; ModeTime = 0; } }

    /// 별 하나를 더 밝힌다.
    public bool Light(Star s)
    {
        if (Mode != Mode.Dawn || !CanSee(s)) return false;
        int lv = Stars[(int)s]; if (lv >= Constellation.All[(int)s].Max) return false;
        int c = Constellation.Cost(s, lv); if (StarBank < c) return false;
        StarBank -= c; Stars[(int)s]++; return true;
    }
    public bool CanSee(Star s) => Constellation.All[(int)s].Parent is not { } p || Stars[(int)p] > 0;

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
        int k = Erase(b, x, y, z, nx, nz, BrushSize, Hand);
        if (k == 0) return;
        Events.Add(new(EventKind.Tick, Amount: k));
        _lastSweep = Now; Charge(k);
        if (_r.Next() < .35f) Crowd.SpawnFrom(b);
        if (Meter >= 1) Surge(b); else TryTrip(b, true);
        if (!_hinted && Nights == 1 && Surges == 0 && City.TotalLit - Lit > 25) { _hinted = true; Events.Add(new(EventKind.Hint, Text: "HINT_KEEP")); }
    }

    private void Charge(int k) => Meter = MathF.Min(1, Meter + k * Balance.MeterPerWindow * Val(Star.Meter) * (Fever ? Balance.FeverMeter : 1) * (Weather == Weather.Alert ? 2 : 1));

    public bool Buy(Upgrade u)
    {
        float c = Cost(u);
        if (Mode != Mode.Play || !Unlocked(u) || Power < c || u == Upgrade.Drone && Drones.Count >= Balance.MaxDrones) return false;
        Power -= c; Levels[(int)u]++;
        if (u == Upgrade.Drone) AddDrone();
        if (u == Upgrade.Gold) WindowsDirty = true;
        return true;
    }

    /// 필살기. x, z는 커서가 가리키는 땅의 위치.
    public bool Use(Skill k, float x, float z)
    {
        int i = (int)k;
        if (Mode != Mode.Play || !Unlocked(k) || Cooldown[i] > 0) return false;
        float force = ShockForce * 4;
        switch (k)
        {
            case Skill.Lightning: if (!Lightning(x, z, (int)Val(Star.Lightning))) return false; break;
            case Skill.Fever: FeverLeft = Val(Star.Fever); Events.Add(new(EventKind.Fever)); Events.Add(new(EventKind.Boom, Amount: 300)); break;
            case Skill.Emp:
                int e = 0; float r = Val(Star.Emp);
                foreach (var b in City.Buildings) { float d = Dist(b.X - x, b.Z - z); if (d < r) e += Shock(b, force, .15f + d / Balance.EmpSpeed); }
                Report(e, x, 14, z, EventKind.Emp); break;
            case Skill.Siren:
                int n = 0; float left = -City.Half, share = Val(Star.Siren);
                foreach (var b in City.Buildings)
                {
                    if (b.Tripped) continue;
                    float delay = .4f + (b.X - left) / Balance.SirenSpeed;
                    n += Shock(b, force * 2, delay, share);
                }
                Report(n, 0, 10, 0, EventKind.Siren); break;
        }
        Cooldown[i] = CooldownOf(k);
        return true;
    }

    /// 과부하와 필살기가 창문에 주는 힘
    private float ShockForce => Hand * Val(Star.Shock);

    /// 건물 전체에 충격을 준다. 버틴 창문은 깜빡이기만 한다.
    private int Shock(Building b, float force, float delay, float share = 1)
    {
        if (b.Tripped || b.Lit == 0) return 0;
        int n = 0;
        foreach (int id in b.Windows)
        {
            if (!City.Windows[id].On || share < 1 && _r.Next() > share) continue;
            float at = delay + (b.Top - City.Windows[id].Y) / 85;
            if ((_hp[id] -= force) <= 0) { if (Set(id, false, at)) n++; } else Flicker(id, at);
        }
        return n + TripIfLow(b, delay);
    }
    private int TripIfLow(Building b, float delay) => b.Tripped || b.Lit > b.StartLit * Val(Star.Fuse) ? 0 : Trip(b, delay);
    private void Flicker(int id, float delay) { WindowT[id * 2] = Now + delay; WindowsDirty = true; }

    private void Report(int n, float x, float y, float z, EventKind kind)
    {
        if (n == 0) return;
        Pay(n); NightSurge = Math.Max(NightSurge, n);
        Events.Add(new(kind, x, y, z, n)); Events.Add(new(EventKind.Boom, Amount: n)); Events.Add(new(EventKind.Surge, x, y, z, n));
    }

    private bool Lightning(float x, float z, int jumps)
    {
        BoltPath.Clear(); int n = 0;
        for (int j = 0; j < jumps; j++)
        {
            Building? next = null; float best = j == 0 ? 60 : 44;
            foreach (var b in City.Buildings) { if (b.Tripped || b.Lit == 0 || b.ReviveAt > 0) continue; float d = Dist(b.X - x, b.Z - z); if (d < best) { best = d; next = b; } }
            if (next == null) break;
            BoltPath.Add((next.X, next.Top, next.Z)); n += Shock(next, ShockForce * 6, .05f + j * .07f); (x, z) = (next.X, next.Z);
        }
        if (BoltPath.Count == 0) return false;
        if (n == 0) Events.Add(new(EventKind.SmallBoom));
        var (px, py, pz) = BoltPath[0]; Report(n, px, py + 6, pz, EventKind.Bolt);
        return true;
    }

    /// 끈 불만큼 전력을 받고 콤보를 잇는다.
    private void Pay(int n)
    {
        if (n <= 0) return;
        Combo += n; NightCombo = Math.Max(NightCombo, Combo); _lastCombo = Now; NightOff += n;
        Power += n * PayRate;
    }

    public void Choose(bool lightsOut)
    {
        if (Mode != Mode.Home) return;
        if (lightsOut) { Set(City.Home, false, 0); Events.Add(new(EventKind.Boom, Amount: 300)); SetMode(Mode.LightsOut); }
        else SetMode(Mode.KeepOn);
    }

    /// 엔딩을 본 뒤 새벽 화면으로 간다.
    public void Leave() { if (Mode is Mode.LightsOut or Mode.KeepOn) SetMode(Mode.Dawn); }

    /// 밤이 끝났다. 끈 불을 별로 바꾸고 기록을 남긴다.
    private void Settle(bool cleared)
    {
        Cleared = cleared; NightStars = StarsNow + (cleared ? (long)(Balance.ClearStars(Stage) * StarRate) : 0);
        StarBank += NightStars; TotalOff += NightOff; TotalTrips += NightTrips; FeverLeft = 0; Combo = 0;
        BestCombo = Math.Max(BestCombo, NightCombo); BestSurge = Math.Max(BestSurge, NightSurge);
    }

    private static float Dist(float x, float z) => MathF.Sqrt(x * x + z * z);

    // ---------- 규칙 ----------

    private int Erase(Building b, float x, float y, float z, int nx, int nz, float radius, float force)
    {
        int k = 0; float r2 = radius * radius;
        foreach (int id in b.Windows)
        {
            ref var w = ref City.Windows[id];
            if (!w.On || w.Nx != nx || w.Nz != nz) continue;
            float d = (w.X - x) * (w.X - x) + (w.Y - y) * (w.Y - y) + (w.Z - z) * (w.Z - z);
            if (d >= r2 || Now < _hitAt[id]) continue;
            _hitAt[id] = Now + Balance.HitEvery;
            if ((_hp[id] -= force) > 0) { Flicker(id, 0); continue; }
            if (!Set(id, false, MathF.Sqrt(d) * .014f)) continue;
            k++;
            if (!IsGold(id)) continue;
            int v = (int)((20 + 12 * Levels[(int)Upgrade.Gold]) * PayRate);
            Power += v; Meter = MathF.Min(1, Meter + Balance.GoldMeter); Events.Add(new(EventKind.Gold, w.X, w.Y + 2, w.Z, v));
        }
        Pay(k);
        return k;
    }

    private bool Set(int id, bool on, float delay)
    {
        ref var w = ref City.Windows[id];
        if (w.On == on) return false;
        w.On = on; if (on) _hp[id] = Volt; WindowT[id * 2] = Now + delay; WindowT[id * 2 + 1] = on ? 1 : 0; WindowsDirty = true;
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
        if (b.Tripped || b.ReviveAt > 0) return 0;
        int n = 0;
        foreach (int id in b.Windows) if (Set(id, false, delay + (b.Top - City.Windows[id].Y) / 85)) n++;
        NightTrips++; if (TimeLeft > 0) TimeLeft += Val(Star.Overtime);
        if (b.Generator) { b.Generator = false; b.ReviveAt = Now + delay + 2.2f; WallsDirty = true; return n; }   // 비상발전기가 한 번 버틴다
        b.Tripped = true; Paint(b, false, Now + delay);
        b.Waiting = (int)MathF.Round(b.StartLit * Balance.PeoplePerWindow); b.EmitAt = Now + delay + .12f; _flowDirty = true;
        return n;
    }

    private void Revive(Building b)
    {
        b.ReviveAt = 0; int k = 0;
        foreach (int id in b.Windows) if (City.Windows[id].Start && City.Windows[id].Seed < .7f && Set(id, true, City.Windows[id].Seed * .4f)) k++;
        if (k > 0) Events.Add(new(EventKind.Revive, b.X, b.Top + 4, b.Z));
    }

    private void TryTrip(Building b, bool loud)
    {
        int m = TripIfLow(b, 0); if (m == 0) return;
        // 연쇄: 이웃 건물로 계속 번진다
        float x = b.X, z = b.Z, delay = .15f;
        for (int j = 0; j < 12 && _r.Next() < ChainChance; j++, delay += .13f)
        {
            Building? next = null; float best = 34;
            foreach (var o in City.Buildings) { float d = Dist(o.X - x, o.Z - z); if (!o.Tripped && o.ReviveAt <= 0 && o.Lit > 0 && d < best) { best = d; next = o; } }
            if (next == null) break;
            m += Shock(next, ShockForce * 3, delay); (x, z) = (next.X, next.Z);
        }
        float before = Power; Pay(m); Events.Add(new(EventKind.Trip, b.X, b.Top + 4, b.Z, (int)(Power - before)));
        if (loud) Events.Add(new(EventKind.SmallBoom));
    }

    private void Surge(Building b)
    {
        Surges++; Meter = 0;
        int n = Burst(b.X, b.Z, .05f);
        if (_r.Next() < Val(Star.Echo)) n += Burst(b.X + _r.Range(-25, 25), b.Z + _r.Range(-25, 25), .5f);   // 메아리
        Report(n, b.X, b.Top + 6, b.Z, EventKind.SmallBoom);
        if (Surges == 1 && Nights == 1) Events.Add(new(EventKind.Hint, Text: "HINT_CROWD"));
    }
    private int Burst(float x, float z, float delay)
    {
        int n = 0; float r = Reach, force = ShockForce;
        foreach (var o in City.Buildings) { float d = Dist(o.X - x, o.Z - z); if (d < r) n += Shock(o, force, delay + d / 52); }
        return n;
    }

    /// 촬영용: 곧 일어날 대정전을 정한 박자에 일으킨다.
    public void ForceFinale() { if (Mode == Mode.Play) Finale(130, City.Buildings[City.HomeBuilding]); }

    private void Finale(float speed = 60, Building? from = null)
    {
        var c = from ?? City.Buildings[0]; int n = 0;
        if (from == null) foreach (var o in City.Buildings) if (o.Lit > c.Lit) c = o;
        foreach (var o in City.Buildings) { o.Generator = false; o.ReviveAt = 0; n += Trip(o, .15f + Dist(o.X - c.X, o.Z - c.Z) / speed); }
        Pay(n); Settle(true);
        Events.Add(new(EventKind.Boom, Amount: 999)); SetMode(Mode.Blackout);
    }

    private void AddDrone() => Drones.Add(new Drone { X = _r.Range(-40, 40), Y = 50, Z = _r.Range(-40, 40) });

    // ---------- 매 프레임 ----------

    public void Step(float dt)
    {
        Now += dt; ModeTime += dt;
        if (_flowDirty && Now - _flowAt > .25f) { _flowDirty = false; _flowAt = Now; Crowd.Retarget(Mode is not (Mode.Play or Mode.Title or Mode.Dawn) || Mode == Mode.Dawn && Cleared); }
        foreach (var b in City.Buildings)
        {
            if (b.ReviveAt > 0 && Now >= b.ReviveAt && Mode == Mode.Play) Revive(b);
            if (b.Waiting <= 0 || Now < b.EmitAt) continue;
            int n = Math.Min(b.Waiting, (int)MathF.Ceiling(b.StartLit * 1.4f * dt + _r.Next()));
            b.Waiting -= n;
            while (n-- > 0) Crowd.SpawnFrom(b);
        }
        if (Mode == Mode.Title) Attract(dt);
        else if (Mode == Mode.Play)
        {
            TimeLeft -= dt; PlayTime += dt; FeverLeft = MathF.Max(0, FeverLeft - dt);
            for (int i = 0; i < Cooldown.Length; i++) Cooldown[i] = MathF.Max(0, Cooldown[i] - dt);
            if (Now - _lastCombo > Balance.ComboWindow) Combo = 0;
            if (Now - _lastSweep > Balance.MeterGrace && !Fever) Meter = MathF.Max(0, Meter - dt * Balance.MeterDecay);
            if (Weather == Weather.Rain && (_rain -= dt) < 0) { _rain = 4.5f; var b = City.Buildings[_r.Int(City.Buildings.Count)]; Lightning(b.X, b.Z, 2 + Stage / 3); }
            Relight(dt);
            foreach (var d in Drones) Fly(d, dt);
            if (Lit <= Goal) Finale();
            else if (TimeLeft <= 0) { TimeLeft = 0; Settle(false); SetMode(Mode.Dawn); }
        }
        else if (Mode == Mode.Blackout && ModeTime > 2.4f)
        {
            // 마지막 동네의 마지막 불빛만 내 방으로 이어진다
            if (Stage == Balance.Stages - 1 && !Ended) { Ended = true; SetMode(Mode.Home); } else SetMode(Mode.Dawn);
        }
        else if (Mode == Mode.LightsOut && ModeTime > 1.3f && PhoneTime < 0) PhoneTime = Now;
        Crowd.Step(dt, Mode is not (Mode.Play or Mode.Title or Mode.Dawn) || Mode == Mode.Dawn && Cleared);
    }

    /// 시작 화면: 건물이 저절로 꺼졌다 켜진다.
    private readonly List<(Building B, float At)> _napping = [];
    private float _nap = 1.2f;
    private void Attract(float dt)
    {
        for (int i = _napping.Count - 1; i >= 0; i--)
        {
            var (b, at) = _napping[i]; if (Now < at) continue;
            _napping.RemoveAt(i); b.Tripped = false; Paint(b, true, Now);
            foreach (int id in b.Windows) if (City.Windows[id].Start) Set(id, true, City.Windows[id].Seed * .8f);
        }
        if ((_nap -= dt) > 0) return;
        _nap = _r.Range(.5f, 1.1f); var c = City.Buildings[_r.Int(City.Buildings.Count)]; if (c.Tripped) return;
        c.Tripped = true; Paint(c, false, Now); _napping.Add((c, Now + _r.Range(4, 8)));
        foreach (int id in c.Windows) Set(id, false, (c.Top - City.Windows[id].Y) / 85);
    }

    private void Relight(float dt)
    {
        if ((_relight -= dt) > 0) return;
        _relight = 24f / City.Buildings.Count / Balance.RelightSpeed(Stage) / Val(Star.Dark) / (Weather == Weather.Match ? 2 : 1);
        var b = City.Buildings[_r.Int(City.Buildings.Count)];
        if (b.Tripped || b.ReviveAt > 0 || b.Lit >= b.StartLit) return;
        for (int tries = 0, done = 0; tries < 24 && done <= Math.Min(1 + Stage, 5); tries++)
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
            for (int i = 0; i < 90; i++)
            {
                int j = _r.Int(City.Windows.Length); ref var w = ref City.Windows[j];
                if (j == City.Home || !w.On) continue;
                float q = (w.X - d.X) * (w.X - d.X) + (w.Y - d.Y) * (w.Y - d.Y) + (w.Z - d.Z) * (w.Z - d.Z);
                if (q < bd) { bd = q; d.Target = j; }
            }
        }
        if (d.Target < 0) return;
        var t = City.Windows[d.Target];
        float x = t.X + t.Nx * 2.5f - d.X, y = t.Y - d.Y, z = t.Z + t.Nz * 2.5f - d.Z, l = MathF.Sqrt(x * x + y * y + z * z), s = MathF.Min(1, dt * 36 * Val(Star.DroneSpeed) / MathF.Max(l, .01f));
        d.X += x * s; d.Y += y * s; d.Z += z * s;
        if (l > 2.5f || d.Cooldown > 0) return;
        d.Cooldown = .14f / Val(Star.DroneSpeed);
        var b = City.Buildings[t.Building];
        if (Erase(b, t.X, t.Y, t.Z, t.Nx, t.Nz, 4, Hand * Val(Star.DroneHand)) == 0) return;
        Events.Add(new(EventKind.SoftTick)); TryTrip(b, false);
    }
}
