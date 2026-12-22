namespace Sodeung.Core;

/// 수만 명의 군중. 이전 프레임 위치만 읽어 속도를 병렬로 구한 뒤 이동시킨다.
public sealed class Crowd
{
    public readonly int Half, Grid;
    private readonly int Cells;
    private const int NearLimit = 14;
    private const float Spacing = 1.05f;

    public readonly int Max;
    public int Count { get; private set; }
    public readonly float[] X, Z, Hop, Phase, Seed, Size;
    private readonly float[] _vx, _vz, _hv, _ax, _az;
    private readonly int[] _start, _order, _cell;
    private readonly bool[] _free;
    private readonly int[] _dist, _queue;
    private readonly float[] _fx, _fz;
    private readonly Rng _r;
    private readonly City _city;
    private float _time;

    // 마우스로 휘젓기
    public float StirX, StirZ, StirVx, StirVz, StirRadius;

    public Crowd(City city, int max, int seed = 5)
    {
        _city = city; Max = max; _r = new Rng(seed); Half = city.Half; Grid = Half * 2; Cells = Grid * Grid;
        _start = new int[Cells + 1]; _free = new bool[Cells]; _dist = new int[Cells]; _queue = new int[Cells]; _fx = new float[Cells]; _fz = new float[Cells];
        X = new float[max]; Z = new float[max]; Hop = new float[max]; Phase = new float[max]; Seed = new float[max]; Size = new float[max];
        _vx = new float[max]; _vz = new float[max]; _hv = new float[max]; _ax = new float[max]; _az = new float[max];
        _order = new int[max]; _cell = new int[max];
        for (int i = 0; i < max; i++) { Seed[i] = _r.Next(); Size[i] = _r.Range(1.12f, 1.42f); }
        Array.Fill(_free, true);
        foreach (var b in city.Buildings)
            for (int x = (int)MathF.Floor(b.X - b.W / 2 - .35f); x < b.X + b.W / 2 + .35f; x++)
                for (int z = (int)MathF.Floor(b.Z - b.D / 2 - .35f); z < b.Z + b.D / 2 + .35f; z++) _free[Cell(x, z)] = false;
    }

    /// 브라우저는 스레드가 하나라서 차례로 돈다.
    private static void Loop(int from, int to, Action<int> body) { if (OperatingSystem.IsBrowser()) for (int i = from; i < to; i++) body(i); else Parallel.For(from, to, body); }

    private int Cell(float x, float z) =>
        Math.Clamp((int)MathF.Floor(x) + Half, 0, Grid - 1) + Math.Clamp((int)MathF.Floor(z) + Half, 0, Grid - 1) * Grid;

    public bool IsFree(float x, float z) => _free[Cell(x, z)];
    public void Clear() => Count = 0;

    public void Scatter(int n)
    {
        for (int i = 0; i < n * 9 && Count < n; i++)
        {
            float x = _r.Range(10 - Half, Half - 10), z = _r.Range(10 - Half, Half - 10);
            if (IsFree(x, z)) Spawn(x, z, false);
        }
    }

    public void Spawn(float x, float z, bool burst)
    {
        if (Count >= Max) return;
        int i = Count++;
        float a = _r.Next() * MathF.Tau;
        X[i] = x; Z[i] = z; Hop[i] = 0; Phase[i] = _r.Next() * 6;
        _vx[i] = burst ? MathF.Cos(a) * 5 : 0; _vz[i] = burst ? MathF.Sin(a) * 5 : 0; _hv[i] = burst ? 3 + _r.Next() * 6 : 0;
    }

    public void SpawnFrom(Building b)
    {
        int s = _r.Int(4); float o = _r.Next() - .5f;
        float x = b.X + (s < 2 ? (s * 2 - 1) * (b.W / 2 + 1) : o * b.W), z = b.Z + (s > 1 ? ((s - 2) * 2 - 1) * (b.D / 2 + 1) : o * b.D);
        if (IsFree(x, z)) Spawn(x, z, true); else Spawn(b.X, b.Z + b.D / 2 + 1.5f, true);
    }

    /// 목적지까지의 거리 지도를 다시 만든다. 불 켜진 건물이 없으면 내 집 앞이 목적지다.
    public void Retarget(bool toHome)
    {
        Array.Fill(_dist, -1);
        int tail = 0;
        void Source(float x, float z) { int i = Cell(x, z); if (_free[i] && _dist[i] < 0) { _dist[i] = 0; _queue[tail++] = i; } }
        if (!toHome)
            foreach (var b in _city.Buildings)
            {
                if (b.Tripped || b.Lit <= b.StartLit * .3f) continue;
                float l = b.X - b.W / 2 - 1.6f, r = b.X + b.W / 2 + 1.6f, n = b.Z - b.D / 2 - 1.6f, f = b.Z + b.D / 2 + 1.6f;
                for (float x = l; x <= r; x++) { Source(x, n); Source(x, f); }
                for (float z = n; z <= f; z++) { Source(l, z); Source(r, z); }
            }
        if (tail == 0) for (int x = -7; x <= 7; x++) Source(_city.HomeX + x, _city.HomeZ + 13);

        Span<int> step = [1, -1, Grid, -Grid];
        for (int head = 0; head < tail; head++)
        {
            int i = _queue[head], x = i % Grid, z = i / Grid;
            if (x < 1 || z < 1 || x > Grid - 2 || z > Grid - 2) continue;
            foreach (int d in step) { int j = i + d; if (_free[j] && _dist[j] < 0) { _dist[j] = _dist[i] + 1; _queue[tail++] = j; } }
        }
        Loop(0, Grid, z =>
        {
            for (int x = 0; x < Grid; x++)
            {
                int c = x + z * Grid;
                if (_dist[c] < 0) { _fx[c] = _fz[c] = 0; continue; }
                if (x < 1 || z < 1 || x > Grid - 2 || z > Grid - 2) { _fx[c] = x < 1 ? 1 : x > Grid - 2 ? -1 : 0; _fz[c] = z < 1 ? 1 : z > Grid - 2 ? -1 : 0; continue; }
                float gx = 0, gz = 0;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        int j = c + dx + dz * Grid;
                        if (_dist[j] < 0 || (dx != 0 && dz != 0 && (!_free[c + dx] || !_free[c + dz * Grid]))) continue;
                        int k = _dist[c] - _dist[j];
                        if (k > 0) { gx += dx * k; gz += dz * k; }
                    }
                float len = MathF.Sqrt(gx * gx + gz * gz);
                _fx[c] = len > 0 ? gx / len : 0; _fz[c] = len > 0 ? gz / len : 0;
            }
        });
    }

    public void Step(float dt, bool gatherHome)
    {
        if (Count == 0) return;
        _time += dt;
        Sort();
        float arrive = gatherHome ? MathF.Min(26, MathF.Sqrt(Count) * .33f) : 3;
        const int chunk = 512;
        Loop(0, (Count + chunk - 1) / chunk, c =>
        {
            int end = Math.Min(Count, (c + 1) * chunk);
            for (int k = c * chunk; k < end; k++) Steer(_order[k], arrive);
        });
        float drag = MathF.Exp(-7 * dt);
        for (int i = 0; i < Count; i++) Move(i, dt, drag);
        StirVx *= .8f; StirVz *= .8f;
    }

    private void Sort()
    {
        Array.Clear(_start);
        for (int i = 0; i < Count; i++) { _cell[i] = Cell(X[i], Z[i]); _start[_cell[i] + 1]++; }
        for (int c = 0; c < Cells; c++) _start[c + 1] += _start[c];
        for (int i = Count - 1; i >= 0; i--) _order[--_start[_cell[i] + 1]] = i;
        // 위 루프로 _start[c+1]은 칸 c의 시작이 된다
    }

    private void Steer(int i, float arrive)
    {
        float x = X[i], z = Z[i], ax = 0, az = 0;
        int c = _cell[i], cx = c % Grid, cz = c / Grid;
        for (int b = Math.Max(0, cz - 1); b <= Math.Min(Grid - 1, cz + 1); b++)
            for (int a = Math.Max(0, cx - 1); a <= Math.Min(Grid - 1, cx + 1); a++)
            {
                int n = a + b * Grid, from = _start[n + 1], to = n + 2 <= Cells ? _start[n + 2] : Count;
                for (int k = from, seen = 0; k < to && seen < NearLimit; k++, seen++)
                {
                    int j = _order[k];
                    if (j == i) continue;
                    float dx = x - X[j], dz = z - Z[j], d = dx * dx + dz * dz;
                    if (d >= Spacing * Spacing) continue;
                    float l = MathF.Sqrt(d) + .001f, f = (Spacing - l) * 88 / l;
                    ax += dx * f; az += dz * f;
                }
            }
        float go = _dist[c] > arrive ? 1 : .12f, run = (5.5f + Seed[i] * 4.5f) * 7.5f * go;
        ax += _fx[c] * run; az += _fz[c] * run;
        if (go < 1 && Seed[i] > .55f) { ax += MathF.Sin(_time * 1.3f + i) * 3; az += MathF.Cos(_time * 1.1f + i * 2) * 3; }
        if (StirRadius > 0)
        {
            float dx = x - StirX, dz = z - StirZ, d = dx * dx + dz * dz;
            if (d < StirRadius * StirRadius)
            {
                float l = MathF.Sqrt(d) + .1f, f = 1 - l / StirRadius;
                ax += dx / l * f * 150 + StirVx * f * 4; az += dz / l * f * 150 + StirVz * f * 4;
            }
        }
        _ax[i] = ax; _az[i] = az;
    }

    private void Move(int i, float dt, float drag)
    {
        float x = X[i], z = Z[i], vx = (_vx[i] + _ax[i] * dt) * drag, vz = (_vz[i] + _az[i] * dt) * drag, v = MathF.Sqrt(vx * vx + vz * vz);
        if (v > 16) { vx *= 16 / v; vz *= 16 / v; v = 16; }
        if (StirRadius > 0 && Hop[i] <= 0 && StirVx * StirVx + StirVz * StirVz > 500)
        {
            float sx = x - StirX, sz = z - StirZ;
            if (sx * sx + sz * sz < StirRadius * StirRadius && _r.Next() < .1f) _hv[i] = 6 + _r.Next() * 7;
        }
        float edge = Half - 1;
        float nx = Math.Clamp(x + vx * dt, -edge, edge), nz = Math.Clamp(z + vz * dt, -edge, edge);
        if (!_free[_cell[i]]) { X[i] = nx; Z[i] = nz + dt * 6; }
        else
        {
            if (IsFree(nx, z)) X[i] = nx; else vx *= -.2f;
            if (IsFree(X[i], nz)) Z[i] = nz; else vz *= -.2f;
        }
        if (_hv[i] != 0 || Hop[i] > 0)
        {
            Hop[i] += _hv[i] * dt; _hv[i] -= 26 * dt;
            if (Hop[i] <= 0) { Hop[i] = 0; _hv[i] = 0; }
        }
        _vx[i] = vx; _vz[i] = vz; Phase[i] = (Phase[i] + dt * (1.5f + v * 2.1f)) % (MathF.Tau * 64);
    }
}
