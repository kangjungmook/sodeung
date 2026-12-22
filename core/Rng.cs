namespace Sodeung.Core;

/// 시드가 같으면 항상 같은 수열이 나오는 난수. 도시 모양과 플레이 재현에 쓴다.
public sealed class Rng(int seed)
{
    private uint _s = (uint)seed;

    public float Next()
    {
        _s += 0x6D2B79F5;
        uint t = (_s ^ (_s >> 15)) * (1 | _s);
        t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;
        return ((t ^ (t >> 14)) >> 8) / 16777216f;
    }

    public float Range(float a, float b) => a + (b - a) * Next();
    public int Int(int n) => Math.Min(n - 1, (int)(Next() * n));
}
