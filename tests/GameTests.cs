using System.Diagnostics;
using Sodeung.Core;
using Xunit;
using Xunit.Abstractions;

public class GameTests(ITestOutputHelper log)
{
    private const float Dt = 1 / 60f;

    /// 사람처럼 건물 하나씩 훑는 자동 플레이어
    private static void Sweep(Game g, ref int cursor)
    {
        var b = g.City.Buildings[cursor % g.City.Buildings.Count];
        if (b.Lit == 0) { cursor++; return; }
        foreach (int id in b.Windows)
        {
            var w = g.City.Windows[id];
            if (!w.On) continue;
            g.SweepRay(w.X + w.Nx * 1f, w.Y, w.Z + w.Nz * 1f, -w.Nx, 0, -w.Nz);
            return;
        }
    }

    private static Game Play(Game g, float seconds, bool buy = true)
    {
        int c = 0, frame = 0;
        for (float t = 0; t < seconds && g.Mode == Mode.Play; t += Dt)
        {
            if (frame++ % 6 == 0) Sweep(g, ref c);
            if (buy) foreach (var u in Enum.GetValues<Upgrade>()) g.Buy(u);
            g.Step(Dt); g.Events.Clear();
            Assert.Equal(g.City.Windows.Where((w, i) => i != g.City.Home).Count(w => w.On), g.Lit);
        }
        return g;
    }

    [Fact] public void SameSeedMakesSameCity()
    {
        var a = new City(1); var b = new City(1);
        Assert.Equal(a.Windows.Length, b.Windows.Length); Assert.Equal(a.TotalLit, b.TotalLit); Assert.NotEqual(a.TotalLit, new City(2).TotalLit);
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
        Assert.Equal(before, g.Lit); Assert.False(g.Buy(Upgrade.Brush));
    }

    [Fact] public void WholeNightEndsWithOnlyHomeLit()
    {
        var g = new Game(new City()); g.Start(); Play(g, 600);
        Assert.Equal(Mode.Blackout, g.Mode);
        log.WriteLine($"night: {g.Now:0}s, surges {g.Surges}, power {g.Power}, levels {string.Join('/', g.Levels)}");
        for (int i = 0; i < 600; i++) g.Step(Dt);
        Assert.Equal(Mode.Home, g.Mode); Assert.Equal(0, g.Lit); Assert.True(g.City.Windows[g.City.Home].On);
        g.Choose(true); for (int i = 0; i < 200; i++) g.Step(Dt);
        Assert.False(g.City.Windows[g.City.Home].On); Assert.True(g.PhoneTime > 0);
        g.NextNight(); Assert.Equal(g.City.TotalLit, g.Lit); Assert.Equal(2, g.Night); Assert.True(g.City.Windows[g.City.Home].On);
    }

    [Fact] public void NightCanBeFinishedWithoutUpgrades()
    {
        var g = new Game(new City()); g.Start(); Play(g, 1200, false);
        log.WriteLine($"no upgrades: {g.Now:0}s"); Assert.Equal(Mode.Blackout, g.Mode);
    }

    [Fact] public void SaveRoundTrips()
    {
        var g = new Game(new City()); g.Load(new Progress(4, 777, [3, 2, 5]));
        var p = g.Save(); Assert.Equal((4, 777), (p.Night, p.Power)); Assert.Equal([3, 2, 5], p.Levels); Assert.Equal(5, g.Drones.Count);
    }

    [Fact] public void PeopleNeverEnterBuildingsAndDoNotStack()
    {
        var g = new Game(new City()); g.Start(); Play(g, 600);
        for (int i = 0; i < 1800; i++) g.Step(Dt);
        var c = g.Crowd; int inside = 0, close = 0;
        for (int i = 0; i < c.Count; i++) if (!c.IsFree(c.X[i], c.Z[i])) inside++;
        for (int i = 0; i < c.Count; i += 7) for (int j = 0; j < c.Count; j++) if (i != j && MathF.Pow(c.X[i] - c.X[j], 2) + MathF.Pow(c.Z[i] - c.Z[j], 2) < .09f) { close++; break; }
        log.WriteLine($"people {c.Count}, inside {inside}, overlapping {close * 7}");
        Assert.True(inside < c.Count * .002f); Assert.True(close * 7 < c.Count * .1f);
    }

    [Theory, InlineData(5000), InlineData(20000), InlineData(30000)] public void CrowdSpeed(int n)
    {
        var city = new City(); var c = new Crowd(city, n); c.Scatter(n); c.Retarget(false);
        for (int i = 0; i < 60; i++) c.Step(Dt, false);
        var t = Stopwatch.StartNew(); for (int i = 0; i < 120; i++) c.Step(Dt, false);
        log.WriteLine($"{c.Count} people: {t.Elapsed.TotalMilliseconds / 120:0.00} ms/frame");
        t.Restart(); for (int i = 0; i < 20; i++) c.Retarget(false); log.WriteLine($"retarget {t.Elapsed.TotalMilliseconds / 20:0.00} ms");
    }
}
