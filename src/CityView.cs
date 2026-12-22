using Godot;
using Sodeung.Core;

namespace Sodeung;

/// 도시와 군중을 그린다. 인스턴스 행렬 12칸에 좌표 대신 데이터를 담아 셰이더로 보낸다.
public partial class CityView : Node3D
{
    private const int Stride = 12;

    /// 값 v를 셰이더 MODEL_MATRIX[열][행]에서 읽을 수 있는 자리에 넣는다.
    private sealed class Batch
    {
        public readonly float[] Data;
        private readonly MultiMesh _mm;
        public readonly MultiMeshInstance3D Node;

        public Batch(Mesh mesh, string shader, int count)
        {
            Data = new float[count * Stride];
            _mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = count };
            Node = new MultiMeshInstance3D
            {
                Multimesh = _mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/{shader}.gdshader") },
                CustomAabb = new Aabb(new Vector3(-400, -10, -400), new Vector3(800, 200, 800)),
            };
        }

        public void Set(int i, int col, float x, float y = 0, float z = 0)
        {
            int o = i * Stride + col;
            Data[o] = x; Data[o + 4] = y; Data[o + 8] = z;
        }

        public void Upload(int visible = -1) { RenderingServer.MultimeshSetBuffer(_mm.GetRid(), Data); _mm.VisibleInstanceCount = visible; }
    }

    private readonly Game _g;
    private readonly Batch _boxes, _tanks, _windows, _people, _drones, _badges;
    private float _lit = 1;

    public CityView(Game g)
    {
        _g = g;
        var cube = new BoxMesh { Size = Vector3.One };
        var quad = new QuadMesh { Size = Vector2.One };
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(1600, 1600) }, CustomAabb = new Aabb(new Vector3(-800, -1, -800), new Vector3(1600, 2, 1600)),
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ground.gdshader") },
        });

        var c = g.City;
        var road = Make(quad, "road", c.Flats.Count);
        for (int i = 0; i < c.Flats.Count; i++) { var f = c.Flats[i]; road.Set(i, 0, f.X, f.Z, f.W); road.Set(i, 1, f.D); }
        road.Upload();

        var solid = c.Boxes.Where(b => b.Building >= 0).ToArray();
        var shadow = Make(cube, "shadow", solid.Length);
        for (int i = 0; i < solid.Length; i++) { var b = solid[i]; shadow.Set(i, 0, b.X, b.Y, b.Z); shadow.Set(i, 1, b.W, b.H, b.D); }
        shadow.Upload();

        _boxes = Make(cube, "box", c.Boxes.Count);
        for (int i = 0; i < c.Boxes.Count; i++) { var b = c.Boxes[i]; _boxes.Set(i, 0, b.X, b.Y, b.Z); _boxes.Set(i, 1, b.W, b.H, b.D); }

        _tanks = Make(new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 20, Rings = 0 }, "tank", c.Tanks.Count);
        for (int i = 0; i < c.Tanks.Count; i++) { var t = c.Tanks[i]; _tanks.Set(i, 0, t.X, t.Y + t.Height / 2, t.Z); _tanks.Set(i, 1, t.Radius, t.Height, t.Radius); }

        _windows = Make(quad, "window", c.Windows.Length);
        for (int i = 0; i < c.Windows.Length; i++)
        {
            var w = c.Windows[i];
            int dir = w.Nz == 1 ? 0 : w.Nz == -1 ? 1 : w.Nx == 1 ? 2 : 3;
            _windows.Set(i, 0, w.X, w.Y, w.Z); _windows.Set(i, 1, dir + (w.Door ? 4 : 0), w.W, w.H);
        }

        var trees = Make(quad, "tree", c.Trees.Count);
        for (int i = 0; i < c.Trees.Count; i++) { var t = c.Trees[i]; trees.Set(i, 0, t.X, t.Z, t.Size); trees.Set(i, 1, t.Seed); }
        trees.Upload();

        _people = Make(quad, "person", g.Crowd.Max);
        _drones = Make(quad, "drone", Balance.MaxDrones);
        _badges = Make(quad, "badge", c.Buildings.Count); _badges.Node.SortingOffset = 990;
        _drones.Node.SortingOffset = 1000;
    }

    private Batch Make(Mesh mesh, string shader, int count)
    {
        var b = new Batch(mesh, shader, count);
        AddChild(b.Node);
        return b;
    }

    /// 새벽 화면이 도시를 다 가릴 때는 그리지 않는다.
    public bool Hidden { get => !Visible; set => Visible = !value; }

    public void Sync()
    {
        if (!Visible) return;
        var c = _g.City;
        if (_g.WallsDirty)
        {
            for (int i = 0; i < c.Boxes.Count; i++)
            {
                var x = c.Boxes[i]; int b = x.Building;
                _boxes.Set(i, 2, _g.BoxT[i * 2], _g.BoxT[i * 2 + 1], b < 0 ? 0 : c.Buildings[b].Top);
                _boxes.Set(i, 3, b < 0 ? 0 : c.Buildings[b].Tone, (int)x.Part, x.Seed);
            }
            for (int i = 0; i < c.Tanks.Count; i++) { var b = c.Buildings[c.Tanks[i].Building]; int k = b.Boxes[0] * 2; _tanks.Set(i, 2, _g.BoxT[k], _g.BoxT[k + 1], b.Top); }
            _boxes.Upload(); _tanks.Upload(); _g.WallsDirty = false;
        }
        if (_g.WindowsDirty)
        {
            for (int i = 0; i < c.Windows.Length; i++)
            {
                var w = c.Windows[i];
                _windows.Set(i, 1, (w.Nz == 1 ? 0 : w.Nz == -1 ? 1 : w.Nx == 1 ? 2 : 3) + (w.Door ? 4 : 0) + (!w.Door && i != c.Home && _g.Mode == Mode.Play && _g.IsGold(i) ? 8 : 0), w.W, w.H);
                _windows.Set(i, 2, c.Windows[i].Seed, _g.WindowT[i * 2], _g.WindowT[i * 2 + 1]);
                _windows.Set(i, 3, _g.WallT[i * 2], _g.WallT[i * 2 + 1]);
            }
            _windows.Upload(); _g.WindowsDirty = false;
        }
        var p = _g.Crowd;
        for (int i = 0; i < p.Count; i++) { _people.Set(i, 0, p.X[i], p.Z[i], p.Hop[i]); _people.Set(i, 1, p.Phase[i], p.Seed[i], p.Size[i]); }
        _people.Upload(p.Count);
        int m = 0;
        if (_g.Mode == Mode.Play)
            foreach (var b in c.Buildings)
            {
                if (!b.Generator && b.ReviveAt <= 0) continue;
                _badges.Set(m, 0, b.X, b.Top + 4.5f, b.Z); _badges.Set(m++, 1, b.ReviveAt > 0 ? 1 : 0, 1.5f);
            }
        _badges.Upload(m);
        int n = _g.Mode == Mode.Play ? _g.Drones.Count : 0;
        for (int i = 0; i < n; i++) { var d = _g.Drones[i]; _drones.Set(i, 0, d.X, d.Y + Mathf.Sin(_g.Now * 4 + i) * .3f, d.Z); }
        _drones.Upload(n);
        _lit = Mathf.Lerp(_lit, _g.Lit / (float)c.TotalLit, .03f);
        RenderingServer.GlobalShaderParameterSet("g_lit", _lit);
        RenderingServer.GlobalShaderParameterSet("g_dot", Mathf.Max(3.2f, GetViewport().GetVisibleRect().Size.Y * GetViewport().GetScreenTransform().Scale.Y / 230f));
        RenderingServer.GlobalShaderParameterSet("g_now", _g.Now);
        RenderingServer.GlobalShaderParameterSet("g_phone", _g.PhoneTime);
    }
}
