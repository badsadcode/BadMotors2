namespace BadMotors.Core;

/// <summary>
/// Changes the proportions of a finished drawing, see <see cref="Proportion"/>: every point, pivot and place moves along. What's round and turns, such as a wheel or a rotor, keeps its shape.
/// </summary>
internal sealed class Reshaper
{
    private readonly Workshop _car;
    private Drawn _drawn;

    private Reshaper(Workshop car, Drawn drawn) => (_car, _drawn) = (car, drawn);

    public static Drawn Apply(Workshop car, Drawn drawn)
    {
        var type = CarType.Get(car.Design.Type);
        var reshaper = new Reshaper(car, drawn);
        foreach (var proportion in Proportion.Of(car.Design.Shape))
        {
            double factor = car.Design.Number(proportion.Key) ?? 1;
            if (Math.Abs(factor - 1) < 1e-6) continue;
            if (proportion is Proportion.Stretch stretch) reshaper.Stretch(stretch, stretch.From * SizeOf(car.Design, type, stretch.Along), factor);
            else if (proportion is Proportion.Scale scale) reshaper.Scale(scale, factor);
        }
        return reshaper._drawn;
    }

    /// <summary>How much larger than usual the vehicle is in one direction.</summary>
    private static double SizeOf(CarDesign d, CarType type, Axis along)
    {
        string key = along switch { Axis.X => "width", Axis.Y => "height", _ => "length" };
        return d.Number(key)!.Value / Convert.ToDouble(type.Bones[key]);
    }

    // ---------------------------------------------------------------- the two changes

    private void Stretch(Proportion.Stretch what, double from, double factor)
    {
        double Moved(double at) => from >= 0 ? at > from ? from + (at - from) * factor : at : at < from ? from + (at - from) * factor : at;
        Vec3 Move(Vec3 p) => With(p, what.Along, Moved(Get(p, what.Along)));
        bool IsBeyond(Vec3 p) => from >= 0 ? Get(p, what.Along) > from : Get(p, what.Along) < from;

        var spared = Family(what.Except);
        // A stiff part moves as one piece, with everything on it.
        var stiff = new Dictionary<string, Vec3>();
        foreach (var node in _car.Nodes.Values)
        {
            if (spared.Contains(node.Name)) stiff[node.Name] = Vec3.Zero;
            else if (node.Parent is { } parent && stiff.TryGetValue(parent, out var shift)) stiff[node.Name] = shift;
            else if (IsStiff(node)) stiff[node.Name] = Move(node.Pivot) - node.Pivot;
        }

        double wheelbase = WheelBase();
        Bend((part, p) => stiff.TryGetValue(part, out var shift) ? p + shift : Move(p),
            (part, middle, n) => stiff.ContainsKey(part) || !IsBeyond(middle) ? n : With(n, what.Along, Get(n, what.Along) / factor).Unit());
        foreach (var node in _car.Nodes.Values)
        {
            if (stiff.TryGetValue(node.Name, out var shift)) node.Pivot += shift;
            else
            {
                if (IsBeyond(node.Pivot)) node.TurnAxes(a => With(a, what.Along, Get(a, what.Along) * factor).Unit());
                node.Pivot = Move(node.Pivot);
            }
        }
        Vec3 Mark(string part, Vec3 p) => stiff.TryGetValue(part, out var shift) ? p + shift : Move(p);
        for (int i = 0; i < _car.Places.Count; i++)
        {
            var place = _car.Places[i];
            _car.Places[i] = place with { At = Mark(place.Parent, place.At), Exit = place.Exit is { } exit ? Mark(place.Parent, exit) : null };
        }
        for (int i = 0; i < _car.Spaces.Count; i++) _car.Spaces[i] = Stretched(_car.Spaces[i], p => Mark(_car.Spaces[i].Parent, p));

        _drawn = _drawn with
        {
            Coupling = _drawn.Coupling is { } c ? c with { At = Move(c.At) } : null,
            Offers = _drawn.Offers is { } o ? o with { At = Move(o.At) } : null,
            Shape = _drawn.Shape is { } hull ? hull with { Positions = MoveAll(hull.Positions, Move) } : null,
            Data = _drawn.Data is { } data ? data with
            {
                Wheelbase = data.Wheelbase is { } w ? Maths.Fixed(w + WheelBase() - wheelbase, 3) : null,
                Joint = data.Joint is { } joint ? (Move(joint.At), joint.Max) : null,
            } : null,
        };
    }

    private void Scale(Proportion.Scale what, double factor)
    {
        foreach (var root in _car.Nodes.Values.Where(n => Matches(n, what.Parts)).ToList())
        {
            var family = Family(root.Name);
            var centre = root.Pivot;
            Vec3 Move(Vec3 p)
            {
                var off = p - centre;
                return centre + (what.Only is { } axis ? With(off, axis, Get(off, axis) * factor) : off * factor);
            }
            Bend((part, p) => family.Contains(part) ? Move(p) : p,
                (part, _, n) => what.Only is { } axis && family.Contains(part) ? With(n, axis, Get(n, axis) / factor).Unit() : n);
            foreach (string name in family) _car.Nodes[name].Pivot = Move(_car.Nodes[name].Pivot);
            for (int i = 0; i < _car.Places.Count; i++)
                if (family.Contains(_car.Places[i].Parent)) _car.Places[i] = _car.Places[i] with { At = Move(_car.Places[i].At) };
            for (int i = 0; i < _car.Spaces.Count; i++)
                if (family.Contains(_car.Spaces[i].Parent)) _car.Spaces[i] = Stretched(_car.Spaces[i], Move);
        }
    }

    // ---------------------------------------------------------------- moving things

    /// <summary>Moves all points. One that two parts share is split, since the parts may go different ways.</summary>
    /// <param name="move">Where a point of a part goes.</param>
    /// <param name="turn">What becomes of a normal, given the part and the middle of the face.</param>
    private void Bend(Func<string, Vec3, Vec3> move, Func<string, Vec3, Vec3, Vec3> turn)
    {
        var mesh = _car.Mesh;
        Vec3[] before = [.. mesh.Points];
        var owner = new Dictionary<int, string>();
        var copies = new Dictionary<(int, string), int>();
        foreach (var face in mesh.Faces)
        {
            string part = face.Part ?? "Body";
            if (face.Normals is { } normals)
            {
                var middle = face.Corners.Aggregate(Vec3.Zero, (sum, v) => sum + before[v]) * (1.0 / face.Corners.Length);
                face.Normals = [.. normals.Select(n => turn(part, middle, n))];
            }
            for (int i = 0; i < face.Corners.Length; i++)
            {
                int v = face.Corners[i];
                if (owner.TryAdd(v, part)) mesh.Points[v] = move(part, before[v]);
                else if (owner[v] != part)
                {
                    if (!copies.TryGetValue((v, part), out int copy)) copies[(v, part)] = copy = mesh.Loose(move(part, before[v]));
                    face.Corners[i] = copy;
                }
            }
        }
    }

    private static float[] MoveAll(float[] positions, Func<Vec3, Vec3> move)
    {
        var result = new float[positions.Length];
        for (int i = 0; i < positions.Length; i += 3)
        {
            var p = move(new(positions[i], positions[i + 1], positions[i + 2]));
            (result[i], result[i + 1], result[i + 2]) = ((float)p.X, (float)p.Y, (float)p.Z);
        }
        return result;
    }

    private static SpaceMark Stretched(SpaceMark space, Func<Vec3, Vec3> move)
    {
        Vec3 low = move(space.Floor - new Vec3(space.Width / 2, 0, space.Length / 2)), high = move(space.Floor + new Vec3(space.Width / 2, space.Height, space.Length / 2));
        return space with { Floor = new((low.X + high.X) / 2, low.Y, (low.Z + high.Z) / 2), Width = high.X - low.X, Height = high.Y - low.Y, Length = high.Z - low.Z };
    }

    // ---------------------------------------------------------------- parts

    private static bool IsStiff(CarNode node) =>
        node.Spin is not null || node.Wheel is not null || node.Run is not null || node.Track is not null || node.Aim is not null || node.Reaches is not null || node.Hangs || node.Part is "turret" or "gun" or "barrel" or "pantograph";

    private static bool Matches(CarNode node, string[] beginnings) => beginnings.Any(b => node.Name.StartsWith(b, StringComparison.Ordinal)) && !node.Name.EndsWith("_T", StringComparison.Ordinal);

    /// <summary>The parts whose names begin like that, with everything on them. A barge that's pushed is never one of them.</summary>
    private HashSet<string> Family(string[] beginnings) => [.. _car.Nodes.Values.Where(n => Matches(n, beginnings) || n.Name.EndsWith("_T", StringComparison.Ordinal)).SelectMany(n => Family(n.Name))];

    private HashSet<string> Family(string root)
    {
        HashSet<string> family = [root];
        foreach (var node in _car.Nodes.Values) // a part always comes after the one it hangs on
            if (node.Parent is { } parent && family.Contains(parent)) family.Add(node.Name);
        return family;
    }

    private double WheelBase()
    {
        double[] at = [.. _car.Nodes.Values.Where(n => n.Wheel is not null).Select(n => n.Pivot.Z)];
        return at.Length == 0 ? 0 : at.Max() - at.Min();
    }

    private static double Get(Vec3 v, Axis axis) => axis switch { Axis.X => v.X, Axis.Y => v.Y, _ => v.Z };

    private static Vec3 With(Vec3 v, Axis axis, double value) => axis switch { Axis.X => new(value, v.Y, v.Z), Axis.Y => new(v.X, value, v.Z), _ => new(v.X, v.Y, value) };
}
