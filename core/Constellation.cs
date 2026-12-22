namespace Sodeung.Core;

public enum Star
{
    Hand, Brush, Time, Start, Pay, Cheap, Meter, Reach, Shock, Chain, Drone, DroneHand, DroneSpeed,
    Gold, Combo, Lightning, Fever, Emp, Siren, Cooldown, Harvest, Overtime, Fuse, Dark, Echo
}

/// 별자리의 별 하나. X, Y는 하늘에서의 자리, Parent를 먼저 켜야 보인다.
public readonly record struct StarDef(Star Id, Star? Parent, float X, float Y, int Max, float Cost, float Growth);

/// 별로 사는 영구 강화. 새벽이 와도 사라지지 않는다.
public static class Constellation
{
    public static readonly StarDef[] All =
    [
        new(Star.Hand, null, 0, 0, 24, 5, 1.62f),
        new(Star.Brush, Star.Hand, -2, -1.1f, 8, 8, 2.3f),
        new(Star.Time, Star.Hand, 0, -1.9f, 15, 10, 1.7f),
        new(Star.Start, Star.Hand, 2, -1.0f, 12, 8, 1.8f),
        new(Star.Pay, Star.Start, 3.6f, -.2f, 16, 16, 1.75f),
        new(Star.Cheap, Star.Pay, 5.3f, -1.1f, 8, 60, 2.2f),
        new(Star.Meter, Star.Hand, -1.6f, 1.2f, 8, 14, 2.1f),
        new(Star.Reach, Star.Meter, -3.2f, .5f, 8, 30, 2.1f),
        new(Star.Shock, Star.Reach, -4.7f, 1.3f, 14, 40, 1.85f),
        new(Star.Chain, Star.Reach, -4.6f, -.4f, 6, 70, 2.4f),
        new(Star.Drone, Star.Hand, 1.6f, 1.2f, 8, 25, 2.2f),
        new(Star.DroneHand, Star.Drone, 3.1f, 1.7f, 14, 40, 1.8f),
        new(Star.DroneSpeed, Star.DroneHand, 4.8f, 1.2f, 6, 90, 2.2f),
        new(Star.Gold, Star.Pay, 5.4f, .2f, 8, 80, 2.1f),
        new(Star.Combo, Star.Gold, 7.0f, -.4f, 8, 200, 2.1f),
        new(Star.Lightning, Star.Meter, -2.6f, 2.4f, 8, 35, 2.2f),
        new(Star.Fever, Star.Brush, -3.6f, -1.9f, 6, 120, 2.5f),
        new(Star.Emp, Star.Lightning, -4.3f, 2.9f, 6, 350, 2.4f),
        new(Star.Siren, Star.Emp, -6.0f, 2.4f, 5, 1600, 2.6f),
        new(Star.Cooldown, Star.Fever, -5.3f, -1.4f, 8, 260, 2.1f),
        new(Star.Harvest, Star.Time, 1.5f, -2.8f, 20, 20, 1.8f),
        new(Star.Overtime, Star.Harvest, 3.2f, -2.3f, 5, 300, 2.8f),
        new(Star.Fuse, Star.Shock, -6.4f, .7f, 6, 400, 2.4f),
        new(Star.Dark, Star.Time, -1.5f, -2.8f, 6, 60, 2.2f),
        new(Star.Echo, Star.Fuse, -7.4f, -.5f, 5, 1200, 2.6f),
    ];
    public static int Count => All.Length;
    public static int Cost(Star s, int level) => (int)MathF.Round(All[(int)s].Cost * MathF.Pow(All[(int)s].Growth, level));

    /// 단계별 효과 값. 화면에도 이 값을 그대로 보여준다.
    public static float Value(Star s, int lv) => s switch
    {
        Star.Hand => MathF.Pow(1.45f, lv),
        Star.Brush => 2.6f + lv * .45f,
        Star.Time => Balance.FirstNight + lv * 4,
        Star.Start => lv == 0 ? 0 : 60 * MathF.Pow(1.75f, lv),
        Star.Pay => MathF.Pow(1.3f, lv),
        Star.Cheap => MathF.Pow(.92f, lv),
        Star.Meter => 1 + lv * .25f,
        Star.Reach => 13 + lv * 2.5f,
        Star.Shock => 2 * MathF.Pow(1.45f, lv),
        Star.Chain => lv == 0 ? 0 : .12f + lv * .06f,
        Star.Drone => lv,
        Star.DroneHand => .4f * MathF.Pow(1.4f, lv),
        Star.DroneSpeed => 1 + lv * .2f,
        Star.Gold => lv == 0 ? 0 : .008f + lv * .003f,
        Star.Combo => 1.5f + lv * .5f,
        Star.Lightning => lv == 0 ? 0 : 3 + lv,
        Star.Fever => lv == 0 ? 0 : 5 + lv,
        Star.Emp => lv == 0 ? 0 : 26 + lv * 4,
        Star.Siren => lv == 0 ? 0 : .3f + lv * .08f,
        Star.Cooldown => MathF.Pow(.92f, lv),
        Star.Harvest => MathF.Pow(1.2f, lv),
        Star.Overtime => lv * .02f,
        Star.Fuse => Balance.TripRatio + lv * .035f,
        Star.Dark => MathF.Pow(.84f, lv),
        Star.Echo => lv * .1f,
        _ => 0,
    };
}

/// 업무 일지. 네 가지 기록이 목표를 넘을 때마다 별을 더 얻는다.
public static class Journal
{
    public const float Bonus = .08f;
    public static readonly int[][] Goals =
    [
        [5_000, 30_000, 120_000, 400_000, 1_000_000, 3_000_000],   // 끈 불
        [50, 500, 2_500, 8_000, 20_000, 60_000],                   // 정전된 건물
        [500, 2_000, 6_000, 12_000, 20_000, 40_000],               // 최고 콤보
        [3, 10, 20, 35, 50, 100],                                  // 근무한 밤
    ];
    public static int Done(int track, long value) => Goals[track].Count(g => value >= g);
}
