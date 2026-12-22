namespace Sodeung.Core;

/// 전력으로 사는 강화. 그 밤에만 쓰고 새벽이 오면 사라진다.
public enum Upgrade { Hand, Brush, Reach, Drone, Chain, Gold }
public enum Skill { Lightning, Fever, Emp, Siren }
public enum Weather { Clear, Rain, Match, Heat, Meteor, Alert }

/// 게임 밸런스 숫자는 전부 여기 있다.
public static class Balance
{
    public const int Upgrades = 6, Skills = 4, Stages = 10;
    public const int MaxDrones = 24, MaxPeople = 20000;
    public const float FirstNight = 30;            // 첫 밤의 길이(초). 밤새 강화해도 이 시간엔 다 못 끈다
    public const float HitEvery = .09f;            // 한 창문을 다시 때리기까지의 간격
    public const float MeterPerWindow = .0055f, MeterDecay = .2f, MeterGrace = .4f;
    public const float TripRatio = .34f;
    public const float PeoplePerWindow = 1.1f, ComboWindow = .9f;
    public const float FeverBrush = 2, FeverMeter = 2, EmpSpeed = 60, SirenSpeed = 75, GoldMeter = .08f;

    private static readonly float[] BaseCost = [60, 90, 150, 180, 320, 260];
    private static readonly float[] CostGrowth = [1.42f, 1.8f, 1.8f, 1.5f, 1.75f, 1.75f];
    private static readonly float[] Cooldowns = [10, 32, 22, 60];

    // ---- 동네 열 곳 ----
    public const float FirstVolt = 20, VoltGrowth = 6.2f, StarGrowth = 1.47f, NightHand = 1.22f;
    /// 불이 이 비율만 남으면 대정전이 일어나 동네 전체가 꺼진다. 뒤로 갈수록 더 많이 꺼야 한다.
    public static float FinaleRatio(int stage) => MathF.Max(.1f, .36f - stage * .03f);
    private static readonly int[] Sizes = [7, 7, 7, 9, 9, 9, 9, 11, 11, 11];
    /// 창문 하나가 버티는 힘. 뒤로 갈수록 빠르게 커져서 별 없이는 못 끈다.
    public static float Volt(int stage) => stage == 0 ? 1 : FirstVolt * MathF.Pow(VoltGrowth, stage - 1);
    public static int CitySize(int stage) => Sizes[Math.Min(stage, Stages - 1)];
    public static int Seed(int stage) => 77123 + stage * 911;
    public static float GeneratorShare(int stage) => stage < 2 ? 0 : MathF.Min(.45f, .08f + (stage - 2) * .05f);
    public static float RelightSpeed(int stage) => MathF.Min(4, 1 + stage * .3f);
    public static int Ambient(int size) => 14 * size * size;

    public static float Cost(Upgrade u, int level) => MathF.Round(BaseCost[(int)u] * MathF.Pow(CostGrowth[(int)u], level) / 10) * 10;
    public static float Cooldown(Skill s) => Cooldowns[(int)s];

    /// 끈 불이 별이 된다. 센 불일수록 별이 많다.
    public static float Stars(int off, int stage) => 14 * MathF.Pow(off / 1000f, .9f) * MathF.Pow(StarGrowth, stage);
    public static float ClearStars(int stage) => 25 * MathF.Pow(StarGrowth, stage);
}
