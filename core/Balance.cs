namespace Sodeung.Core;

/// 게임 밸런스 숫자는 전부 여기 있다.
public static class Balance
{
    public const float MeterPerWindow = 0.0135f;
    public const float MeterDecay = 0.22f;
    public const float MeterGrace = 0.35f;
    public const float TripRatio = 0.34f;      // 건물 불이 이만큼만 남으면 차단기가 내려간다
    public const float FinaleRatio = 0.04f;    // 도시 불이 이만큼만 남으면 마지막 정전
    public const int TripPower = 2;
    public const float PeoplePerWindow = 1.15f;
    public const int Ambient = 420;
    public const int MaxDrones = 12;

    private static readonly float[] BaseCost = [110, 190, 260];
    private static readonly float[] CostGrowth = [2.2f, 2.4f, 2.1f];

    public static int Cost(Upgrade u, int level) => (int)MathF.Round(BaseCost[(int)u] * MathF.Pow(CostGrowth[(int)u], level));
    public static float Brush(int level) => 2.9f + level * 1.05f;
    public static float Reach(int level) => 22f + level * 7f;
    public static bool Maxed(Upgrade u, int level) => u == Upgrade.Drone && level >= MaxDrones;
}

public enum Upgrade { Brush, Reach, Drone }
