using System.Diagnostics;
using Sodeung.Core;
using Xunit;
using Xunit.Abstractions;

public class GameTests(ITestOutputHelper log)
{
    private const float Dt = 1 / 60f;
    [ThreadStatic] private static int _stuck;

    /// 사람처럼 건물 하나씩 훑는 자동 플레이어. every가 작을수록 손이 빠르다.
    private static void Sweep(Game g, ref int cursor)
    {
        for (int skip = 0; skip < 400; skip++, cursor++)
        {
            var b = g.City.Buildings[cursor % g.City.Buildings.Count];
            if (b.Lit == 0) continue;
            foreach (int id in b.Windows)
            {
                var w = g.City.Windows[id];
                if (!w.On) continue;
                int before = g.Lit;
                g.SweepRay(w.X + w.Nx * .25f, w.Y, w.Z + w.Nz * .25f, -w.Nx, 0, -w.Nz);
                // 센 불이라 안 꺼지면 다음 건물로 넘어갔다가 돌아온다
                if (g.Lit == before && ++_stuck > 6) { _stuck = 0; cursor++; } else if (g.Lit != before) _stuck = 0;
                return;
            }
        }
    }

    private static Game Play(Game g, int every = 5)
    {
        g.Start(); int c = 0, frame = 0;
        while (g.Mode == Mode.Play)
        {
            if (frame++ % every == 0) Sweep(g, ref c);
            if (frame % 20 == 0) foreach (var u in Enum.GetValues<Upgrade>()) g.Buy(u);
            foreach (var k in Enum.GetValues<Skill>()) g.Use(k, 0, 0);
            g.Step(Dt); g.Events.Clear();
        }
        Assert.Equal(g.City.Windows.Where((w, i) => i != g.City.Home).Count(w => w.On), g.Lit);
        for (int i = 0; i < 200 && g.Mode == Mode.Blackout; i++) g.Step(Dt);
        return g;
    }

    /// 살 수 있는 별 가운데 가장 싼 것부터 산다.
    private static void Shop(Game g)
    {
        while (true)
        {
            var pick = Constellation.All.Where(s => g.CanSee(s.Id) && g.Stars[(int)s.Id] < s.Max).OrderBy(s => Constellation.Cost(s.Id, g.Stars[(int)s.Id]) * (s.Id == Star.Hand ? .45f : 1)).FirstOrDefault();
            if (pick.Cost == 0 || !g.Light(pick.Id)) return;
        }
    }

    /// 엔딩까지 자동으로 해 보며 몇 번째 밤에 끝나는지 잰다.
    private (int Nights, List<int> Clears) Campaign(int every, int limit)
    {
        Progress? p = null; var clears = new List<int>();
        for (int n = 1; n <= limit; n++)
        {
            var g = Play(Game.From(p, 60, n), every); int stage = g.Stage;
            log.WriteLine($"{n,3}  동네 {stage + 1,2}  {(g.Cleared ? "끝" : "  ")} 끈 불 {g.NightOff,6}/{g.City.TotalLit}  정전 {g.NightTrips,4}  콤보 {g.NightCombo,6}  밤 {g.NightLength:0}s  별 +{g.NightStars}  강화 {string.Join('/', g.Levels)}  손 {g.Hand:0.0}/{g.Volt:0.0} {g.Weather}");
            if (g.Mode == Mode.Home) { clears.Add(n); return (n, clears); }
            if (g.Cleared) clears.Add(n);
            Shop(g); p = g.SaveNext();
        }
        return (limit + 1, clears);
    }

    [Fact] public void SameSeedMakesSameCity()
    {
        var a = new City(7, 1); var b = new City(7, 1);
        Assert.Equal(a.Windows.Length, b.Windows.Length); Assert.Equal(a.TotalLit, b.TotalLit); Assert.NotEqual(a.TotalLit, new City(7, 2).TotalLit);
    }

    [Fact] public void SweepTurnsOffWindowsAndPays()
    {
        var g = new Game(new City()); g.Start(); int before = g.Lit, c = 0;
        Sweep(g, ref c);
        Assert.True(g.Lit < before); Assert.True(g.Power >= before - g.Lit);
    }

    [Fact] public void NothingHappensBeforeStart()
    {
        var g = new Game(new City()); int before = g.Lit, c = 0; Sweep(g, ref c);
        Assert.Equal(before, g.Lit); Assert.False(g.Buy(Upgrade.Brush)); Assert.False(g.Light(Star.Hand));
    }

    /// 손이 아주 빨라도(초당 30번) 별 없이는 첫 동네를 못 끝낸다.
    [Fact] public void FirstNightCannotBeWon()
    {
        var g = Play(Game.From(null, 60), 2);
        log.WriteLine($"끈 불 {g.NightOff}/{g.City.TotalLit}, 남은 불 {g.Lit}, 별 {g.NightStars}");
        Assert.Equal(Mode.Dawn, g.Mode); Assert.False(g.Cleared); Assert.True(g.NightStars >= 5);
    }

    [Fact] public void EndingTakesDozensOfNights()
    {
        var (n, clears) = Campaign(5, 90);
        log.WriteLine($"엔딩 {n}번째 밤, 동네별 {string.Join(',', clears)}");
        Assert.InRange(n, 30, 60); Assert.Equal(Balance.Stages, clears.Count);
    }

    [Fact] public void EndingLeavesOnlyHomeLit()
    {
        var all = Constellation.All.Select(s => s.Max).ToArray();
        var g = Play(Game.From(new Progress(Balance.Stages - 1, 40, 0, all), 4000));
        Assert.Equal(Mode.Home, g.Mode); Assert.Equal(0, g.Lit); Assert.True(g.City.Windows[g.City.Home].On);
        g.Choose(true); for (int i = 0; i < 200; i++) g.Step(Dt);
        Assert.False(g.City.Windows[g.City.Home].On); Assert.True(g.PhoneTime > 0);
        g.Leave(); Assert.Equal(Mode.Dawn, g.Mode); var p = g.SaveNext(); Assert.Equal(Balance.Stages, p.Stage); Assert.True(p.Ended);
        Assert.Equal(Mode.Title, Game.From(p, 60).Mode);
    }

    [Fact] public void NewNightKeepsStarsAndResetsPower()
    {
        var g = Play(Game.From(new Progress(0, 3, 500), 60), 6); Assert.False(g.Cleared);
        Assert.True(g.Light(Star.Hand)); Assert.False(g.Light(Star.Pay));   // 앞 별을 켜야 다음 별이 보인다
        g.Start(); Assert.Equal(Mode.Play, g.Mode); Assert.Equal(g.City.TotalLit, g.Lit); Assert.All(g.Levels, l => Assert.Equal(0, l)); Assert.Equal(1, g.Stars[0]);
    }

    [Fact] public void SkillsNeedTheirStar()
    {
        var g = Game.From(null, 60); g.Start(); Assert.False(g.Use(Skill.Lightning, 0, 0));
        g = Game.From(new Progress(0, 1, 0, Constellation.All.Select(s => 3).ToArray()), 60); g.Start();
        foreach (var k in Enum.GetValues<Skill>()) { int lit = g.Lit; Assert.True(g.Use(k, 0, 0)); Assert.False(g.Use(k, 0, 0)); if (k != Skill.Fever) Assert.True(g.Lit < lit); }
        Assert.True(g.Fever); Assert.True(g.Combo > 0);
    }

    [Fact] public void GeneratorBringsLightsBackOnce()
    {
        var g = Game.From(new Progress(6, 1, 0, Constellation.All.Select(s => s.Id is Star.Lightning ? 1 : s.Id == Star.Hand ? 24 : 0).ToArray()), 60); g.Start();
        Assert.Contains(g.City.Buildings, b => b.Generator);
        var b = g.City.Buildings.First(b => b.Generator); g.Use(Skill.Lightning, b.X, b.Z); Assert.Equal(0, b.Lit); Assert.False(b.Tripped);
        for (int i = 0; i < 240; i++) g.Step(Dt);
        Assert.True(b.Lit > 0); Assert.False(b.Generator);
    }

    [Fact] public void EveryStarIsReachable()
    {
        foreach (var s in Constellation.All) { Assert.Equal(s, Constellation.All[(int)s.Id]); if (s.Parent is { } p) Assert.True((int)p != (int)s.Id); Assert.NotEqual(Constellation.Value(s.Id, 0), Constellation.Value(s.Id, 1)); Assert.True(Constellation.Cost(s.Id, s.Max) > 0); }
    }

    [Fact] public void PeopleNeverEnterBuildingsAndDoNotStack()
    {
        var g = Play(Game.From(new Progress(0, 9, 0, Constellation.All.Select(s => 8 > s.Max ? s.Max : 8).ToArray())));
        for (int i = 0; i < 900; i++) g.Step(Dt);
        var c = g.Crowd; int inside = 0, close = 0;
        for (int i = 0; i < c.Count; i++) if (!c.IsFree(c.X[i], c.Z[i])) inside++;
        for (int i = 0; i < c.Count; i += 7) for (int j = 0; j < c.Count; j++) if (i != j && MathF.Pow(c.X[i] - c.X[j], 2) + MathF.Pow(c.Z[i] - c.Z[j], 2) < .09f) { close++; break; }
        log.WriteLine($"people {c.Count}, inside {inside}, overlapping {close * 7}");
        Assert.True(inside < c.Count * .002f); Assert.True(close * 7 < c.Count * .15f);
    }

    [Theory, InlineData(5000), InlineData(20000)] public void CrowdSpeed(int n)
    {
        var city = new City(11); var c = new Crowd(city, n); c.Scatter(n); c.Retarget(false);
        for (int i = 0; i < 60; i++) c.Step(Dt, false);
        var t = Stopwatch.StartNew(); for (int i = 0; i < 120; i++) c.Step(Dt, false);
        log.WriteLine($"{c.Count} people: {t.Elapsed.TotalMilliseconds / 120:0.00} ms/frame");
    }
}
