namespace Sodeung.Core;

public enum Part { Wall, Roof, GreenRoof, Walk, Ledge, Unit, Sign }
public struct Box { public float X, Y, Z, W, H, D; public int Building; public Part Part; public float Seed; }
public struct Tank { public float X, Y, Z, Radius, Height; public int Building; }
public struct Flat { public float X, Z, W, D; public bool Raised; }
public struct Tree { public float X, Z, Size, Seed; }

public struct Window
{
    public float X, Y, Z, W, H, Seed;
    public int Nx, Nz;
    public int Building;   // 내 방은 -1
    public bool Door, Start, On;
}

public sealed class Building
{
    public int Id;
    public float X, Z, W, D, H, Base, Top;
    public readonly List<int> Windows = [];
    public readonly List<int> Doors = [];
    public readonly List<int> Boxes = [];
    public int Lit, StartLit, Waiting, Tone;
    public bool Tripped, Generator;
    public float Roll, ReviveAt;   // Roll: 비상발전기를 가질지 정하는 값
    public float EmitAt;
}

/// 도시 모양. 화면과 무관한 순수 데이터다.
public sealed class City
{
    public const float Pitch = 39, Block = 26, Curb = .3f;
    public readonly int N, Half;
    private readonly int _c;   // 가운데 블록 번호

    public readonly List<Box> Boxes = [];
    public readonly List<Tank> Tanks = [];
    public readonly List<Building> Buildings = [];
    public readonly List<Tree> Trees = [];
    public readonly List<Flat> Flats = [];
    public readonly List<Window> WindowList = [];
    public Window[] Windows = [];
    public int Home, HomeBuilding, TotalLit;
    public float HomeX, HomeY, HomeZ;

    private readonly Rng _r, _look;   // _look: 색처럼 모양에 영향을 주지 않는 난수
    private enum Kind { Low, Apartment, Office }

    /// size: 한 변의 블록 수. 홀수여야 한다.
    public City(int size = 7, int seed = 77123)
    {
        N = size | 1; _c = N / 2; Half = (int)(N * Pitch / 2 + 8.5f);
        _r = new Rng(seed); _look = new Rng(seed + 1);
        for (int gx = 0; gx < N; gx++)
            for (int gz = 0; gz < N; gz++) FillBlock(gx, gz);
        Roads();
        Windows = [.. WindowList];
        foreach (var b in Buildings) b.Roll = _look.Next();
        for (int i = 0; i < Windows.Length; i++)
        {
            if (!Windows[i].On || i == Home) continue;
            TotalLit++;
        }
    }

    private float At(int i) => (i - (N - 1) / 2f) * Pitch;
    private void AddBox(float x, float y, float z, float w, float h, float d, int b, Part part = Part.Unit)
    {
        if (b >= 0) Buildings[b].Boxes.Add(Boxes.Count);
        Boxes.Add(new Box { X = x, Y = y, Z = z, W = w, H = h, D = d, Building = b, Part = part, Seed = _look.Next() });
    }

    private void FillBlock(int gx, int gz)
    {
        float cx = At(gx), cz = At(gz), mid = MathF.Sqrt((gx - _c) * (gx - _c) + (gz - _c) * (gz - _c));
        int x = gx - _c, z = gz - _c;
        AddBox(cx, Curb / 2, cz, Block + 3, Curb, Block + 3, -1, Part.Walk);
        if (x == 0 && z == 1) HomeBlock(cx, cz);
        else if (x == -2 && z == -2) Tower(cx, cz);
        else if (N >= 7 && x == 3 && z == -1 || x == -4 && z == 2) School(cx, cz);
        else if (N >= 7 && x == -2 && z == 1 || x == 4 && z == 3 || x == 1 && z == -4) Market(cx, cz);
        else if (x == 0 && z == 2)
            for (int i = 0; i < 10; i++) AddTree(cx + (i % 2 == 0 ? -1 : 1) * 11.4f, cz - 9 + (i >> 1) * 4.6f, 2.7f, 3.6f);
        else if (x == -1 && z == -1 || x == 5 && z == -3 || x == -5 && z == 4)
            for (int i = 0; i < 30; i++) AddTree(cx + _r.Range(-12, 12), cz + _r.Range(-12, 12), 2.6f, 4.6f);
        else Buildup(cx, cz, mid, x == 1 && z == 2 || z == 3 && x is >= -1 and <= 2);

        foreach (int s in (int[])[-1, 1])
            foreach (float o in (float[])[-.7f, 0, .7f])
                if (_r.Next() < .75f) AddTree(cx + o * 13, cz + s * 13.8f, 2.2f, 3.1f);
    }

    private void HomeBlock(float cx, float cz)
    {
        foreach (int s in (int[])[-1, 1]) Add(cx + s * 8.6f, cz - 7.6f, 7, 7, _r.Range(9, 12), Kind.Low);
        var b = Add(cx, cz - 7.6f, 7, 7, 9, Kind.Low);
        HomeBuilding = b.Id;
        AddBox(cx, b.Top + 2.3f, cz - 7.4f, 4.4f, 3.4f, 4.4f, b.Id, Part.Wall);
        AddBox(cx, b.Top + 4.2f, cz - 7.4f, 5.2f, .4f, 5.2f, b.Id, Part.GreenRoof);
        Home = WindowList.Count;
        WindowList.Add(new Window { X = cx, Y = b.Top + 2.3f, Z = cz - 5.2f, Nz = 1, W = 2.2f, H = 1.8f, Building = -1, On = true, Start = true, Seed = .5f });
        (HomeX, HomeY, HomeZ) = (cx, b.Top + 2, cz - 7.4f);
        for (int i = 0; i < 8; i++) AddTree(cx + (i % 2 == 0 ? -1 : 1) * 11.4f, cz - 1 + (i >> 1) * 4.2f, 2.7f, 3.6f);
    }

    /// 산 위의 전망 타워
    private void Tower(float cx, float cz)
    {
        AddBox(cx, 1.6f, cz, 22, 2.6f, 22, -1, Part.Walk); AddBox(cx, 4f, cz, 16, 2.4f, 16, -1, Part.Walk);
        var b = Add(cx, cz, 10, 10, 11, Kind.Office);
        AddBox(cx, b.Top + 16, cz, 3.4f, 32, 3.4f, b.Id, Part.Wall);
        float y = b.Top + 32;
        AddBox(cx, y + 3, cz, 9, 6, 9, b.Id, Part.Wall); AddBox(cx, y + 6.4f, cz, 10.4f, .8f, 10.4f, b.Id, Part.Roof); AddBox(cx, y - .4f, cz, 10.4f, .8f, 10.4f, b.Id, Part.Roof);
        AddBox(cx, y + 9, cz, 4, 4.6f, 4, b.Id); AddBox(cx, y + 17, cz, .7f, 12, .7f, b.Id); AddBox(cx, y + 15, cz, 2.6f, .4f, .4f, b.Id); AddBox(cx, y + 18, cz, 1.8f, .4f, .4f, b.Id);
        foreach (var (nx, nz) in ((int, int)[])[(0, 1), (0, -1), (1, 0), (-1, 0)])
            for (int i = 0; i < 4; i++)
                for (int f = 0; f < 2; f++)
                {
                    float o = (i - 1.5f) * 2.1f;
                    b.Windows.Add(WindowList.Count); b.Lit++; b.StartLit++;
                    WindowList.Add(new Window { X = cx + (nx != 0 ? nx * 4.5f : o), Z = cz + (nz != 0 ? nz * 4.5f : o), Y = y + 1.7f + f * 2.5f, Nx = nx, Nz = nz, W = 1.7f, H = 1.9f, Seed = _r.Next(), Building = b.Id, On = true, Start = true });
                }
        for (int i = 0; i < 14; i++) { float a = i / 14f * MathF.Tau; AddTree(cx + MathF.Cos(a) * 13, cz + MathF.Sin(a) * 13, 2.4f, 3.8f); }
    }

    /// 긴 교사와 운동장
    private void School(float cx, float cz)
    {
        Add(cx, cz - 9, 24, 6.5f, 12.5f, Kind.Apartment);
        AddBox(cx, 15.8f, cz - 9, 3.4f, 5, 3.4f, Buildings[^1].Id, Part.Wall);
        for (int i = 0; i < 40; i++) { float a = i / 40f * MathF.Tau; Flats.Add(new Flat { X = cx + MathF.Cos(a) * 10, Z = cz + 5 + MathF.Sin(a) * 6, W = .5f, D = .5f, Raised = true }); }
        for (int i = 0; i < 6; i++) AddTree(cx - 11.5f + i * 4.6f, cz + 12.4f, 2.4f, 3.2f);
    }

    /// 다닥다닥 붙은 시장
    private void Market(float cx, float cz)
    {
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++) Add(cx + (i - 1.5f) * 6.6f, cz + (j - 1.5f) * 6.6f, _r.Range(4.6f, 5.3f), _r.Range(4.6f, 5.3f), _r.Range(4.2f, 9.5f), Kind.Low);
    }

    private void Buildup(float cx, float cz, float mid, bool low)
    {
        float k = low ? 1 : _r.Next();   // low: 마지막 장면의 광장을 가리지 않도록 낮은 동네로
        if (mid > 1.2f && k < .36f)
            foreach (int s in (int[])[-1, 1]) Add(cx, cz + s * 8, 23, 7, _r.Range(17, 25), Kind.Apartment);
        else if (mid < 1.6f || k < .62f)
        {
            if (_r.Next() < .4f) { Add(cx, cz, 17, 17, _r.Range(28, 36), Kind.Office); return; }
            foreach (var (a, c) in ((int, int)[])[(-1, -1), (1, -1), (-1, 1), (1, 1)])
                Add(cx + a * 7.2f, cz + c * 7.2f, _r.Range(9.5f, 11), _r.Range(9.5f, 11), _r.Range(12, 30), _r.Next() < .6f ? Kind.Office : Kind.Low);
        }
        else
            for (int i = 0; i < 9; i++)
                if (_r.Next() < .9f) Add(cx + (i % 3 - 1) * 9, cz + (i / 3 - 1) * 9, _r.Range(6, 7.2f), _r.Range(6, 7.2f), _r.Range(5.5f, 14), Kind.Low);
    }

    private void AddTree(float x, float z, float min, float max) => Trees.Add(new Tree { X = x, Z = z, Size = _r.Range(min, max), Seed = _r.Next() });

    private Building Add(float x, float z, float w, float d, float h, Kind kind)
    {
        var b = new Building { Id = Buildings.Count, X = x, Z = z, W = w, D = d, H = h, Base = Curb, Top = Curb + h, Tone = _look.Int(5) };
        Buildings.Add(b);
        AddBox(x, b.Base + h / 2, z, w, h, d, b.Id, Part.Wall);
        AddBox(x, b.Top + .3f, z, w + .6f, .6f, d + .6f, b.Id, kind == Kind.Low ? Part.GreenRoof : Part.Roof);
        bool apt = kind == Kind.Apartment, office = kind == Kind.Office;
        float floor = office ? 2.9f : 2.8f, col = office ? 2.2f : apt ? 2.75f : 2.5f;
        float ww = office ? 1.65f : apt ? 1.9f : 1.35f, wh = office ? 1.9f : 1.55f, density = _r.Range(.6f, .88f);
        int floors = (int)((h - .9f) / floor), face = 0;
        foreach (var (nx, nz) in ((int, int)[])[(0, 1), (0, -1), (1, 0), (-1, 0)])
        {
            float len = nx == 0 ? w : d, off = (nx == 0 ? d : w) / 2;
            int cols = (int)((len - .8f) / col), door = cols / 2;
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < cols; i++)
                {
                    bool isDoor = f == 0 && i == door;
                    float o = (i - (cols - 1) / 2f) * col;
                    bool on = !isDoor && _r.Next() < density;
                    (isDoor ? b.Doors : b.Windows).Add(WindowList.Count);
                    WindowList.Add(new Window
                    {
                        X = x + (nx != 0 ? nx * off : o), Z = z + (nz != 0 ? nz * off : o), Y = isDoor ? b.Base + 1.1f : b.Base + 1.75f + f * floor,
                        Nx = nx, Nz = nz, W = isDoor ? 1.5f : ww, H = isDoor ? 2.2f : wh, Seed = _r.Next(), Building = b.Id, Door = isDoor, On = on, Start = on,
                    });
                    if (on) { b.Lit++; b.StartLit++; }
                }
            if (apt && face < 2)
                for (int f = 1; f < floors; f++) AddBox(x, b.Base + f * floor + .42f, z + nz * (d / 2 + .35f), w, .22f, .7f, b.Id, Part.Ledge);
            face++;
        }
        int units = 1 + (int)(_r.Next() * 2.6f);
        for (int i = 0; i < units; i++)
        {
            float s = _r.Range(1.4f, MathF.Min(w, d) * .36f), t = _r.Range(1, 2.2f);
            AddBox(x + _r.Range(-.25f, .25f) * w, b.Top + .6f + t / 2, z + _r.Range(-.25f, .25f) * d, s, t, s * _r.Range(.7f, 1.3f), b.Id);
        }
        if (kind == Kind.Low)
        {
            float r = _look.Range(.75f, 1.05f);
            Tanks.Add(new Tank { X = x + (w / 2 - r - .6f) * (_look.Next() < .5f ? 1 : -1), Y = b.Top + .6f, Z = z + d / 2 - r - .6f, Radius = r, Height = r * 1.9f, Building = b.Id });
        }
        // 세로 간판: 길가 모서리에 매달린다
        if (kind != Kind.Apartment && h > 8)
            foreach (var (sx, sz) in ((int, int)[])[(1, 1), (-1, 1), (1, -1)])
            {
                if (_look.Next() > .55f) continue;
                float sh = MathF.Min(h * .5f, _look.Range(3.5f, 9));
                AddBox(x + sx * (w / 2 - .7f), b.Base + 3.2f + sh / 2, z + sz * (d / 2 + .75f), .45f, sh, 1.4f, b.Id, Part.Sign);
            }
        if (h > 25)
        {
            AddBox(x + w * .3f, b.Top + 3.6f, z - d * .3f, .3f, 6, .3f, b.Id);
            AddBox(x + w * .3f, b.Top + 5, z - d * .3f, 2, .3f, .3f, b.Id);
        }
        return b;
    }

    private void Roads()
    {
        void F(float x, float z, float w, float d) => Flats.Add(new Flat { X = x, Z = z, W = w, D = d });
        for (int i = 0; i < N - 1; i++)
        {
            float p = At(i) + Pitch / 2;
            for (int j = 0; j < N; j++)
                for (int k = -12; k <= 12; k += 4) { F(p, At(j) + k, .22f, 2); F(At(j) + k, p, 2, .22f); }
            for (int j = 0; j < N - 1; j++)
            {
                float q = At(j) + Pitch / 2;
                for (int k = -3; k <= 3; k++)
                    foreach (int s in (int[])[-1, 1]) { F(p + k * 1.3f, q + s * 6.6f, .65f, 2.4f); F(p + s * 6.6f, q + k * 1.3f, 2.4f, .65f); }
            }
        }
    }
}
