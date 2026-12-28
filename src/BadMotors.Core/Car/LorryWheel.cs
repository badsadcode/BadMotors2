namespace BadMotors.Core;

/// <summary>The steel wheel of a lorry or its trailer.</summary>
internal static class LorryWheel
{
    /// <summary>Draws one on a part that's there already. Two tyres side by side are one ring with a groove in it.</summary>
    /// <param name="twin">Two tyres. The hub is in the middle of the outer one.</param>
    /// <param name="many">Fewer corners, for a vehicle with a dozen wheels.</param>
    public static void Draw(Workshop car, string part, Vec3 hub, int side, double radius, double width, bool twin, bool many)
    {
        double w = width / 2, r = radius * 0.56, second = twin ? width + 0.03 : 0;
        int segments = many ? car.ByDetail(6, 8, 11) : car.ByDetail(8, 10, 14);
        bool near = car.Detail.Parts > 0, fine = car.Detail.Parts > 1;

        void Turn((double X, double Radius)[] profile, Material material, bool flip)
        {
            var faces = car.Mesh.Lathe(hub, [.. profile.Select(p => (p.X * side, p.Radius))], segments, _ => material, 40);
            if (flip) faces.ForEach(f => f.Flip());
            if (segments % 2 == 1) HalfTurn(car.Mesh, faces, hub);
            Workshop.Claim(faces, part);
        }

        (double, double)[] groove = twin ? [(-w * 0.84, radius), (-w - 0.015, radius * 0.84), (w * 0.84 - second, radius)] : [];
        Turn(!near ? [(w, r), (w * 0.9, radius), (-w * 0.9 - second, radius), (-w - second, r)]
            : fine ? [(w * 0.9, r), (w, radius * 0.86), (w * 0.82, radius), .. groove, (-w * 0.82 - second, radius), (-w - second, radius * 0.86), (-w * 0.9 - second, r)]
            : [(w, r), (w * 0.86, radius), .. groove, (-w * 0.86 - second, radius), (-w - second, r)], Material.Rubber, side > 0);

        // Twin tyres leave the hub deep inside; a single one shows it in front of the rim.
        (double, double)[] lip = fine ? [twin ? (w * 0.8, r * 0.94) : (w * 0.75, r * 0.9)] : [];
        Turn(!near ? [(w, r), (w * 0.5, 0)]
            : twin ? [(w * 0.92, r), .. lip, (-w * 0.5, r * 0.8), (-w * 0.3, r * 0.42), (w * 0.5, r * 0.34), (w * 0.55, 0)]
            : [(w * 0.92, r), .. lip, (w * 0.4, r * 0.78), (w * 0.55, r * 0.4), (w * 1.02, r * 0.32), (w * 1.04, 0)], Material.Rim, side < 0);
        Turn([(-w * 0.9 - second, r * 1.02), (-w * 0.9 - second, 0)], Material.Underbody, side > 0);
    }

    /// <summary>A ring with an odd number of corners is turned half round, so that it stands on a corner.</summary>
    private static void HalfTurn(Mesh mesh, List<Face> faces, Vec3 hub)
    {
        foreach (int v in faces.SelectMany(f => f.Corners).Distinct())
        {
            var p = mesh.Points[v];
            mesh.Points[v] = new(p.X, 2 * hub.Y - p.Y, 2 * hub.Z - p.Z);
        }
        foreach (var f in faces) f.Normals = f.Normals?.Select(n => new Vec3(n.X, -n.Y, -n.Z)).ToArray();
    }
}
