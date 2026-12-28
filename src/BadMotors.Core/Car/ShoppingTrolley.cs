namespace BadMotors.Core;

/// <summary>A wire basket on four small wheels.</summary>
internal static class ShoppingTrolley
{
    private const string Body = "Body";

    public static Drawn Draw(BodyKit kit)
    {
        var d = kit.Car.Design;
        double radius = d.WheelRadius, w = d.Width, length = d.Length, height = d.Height, front = length / 2, back = -front, top = height - 0.1;
        const double floor = 0.42;
        foreach (int side in Workshop.BothSides)
        {
            foreach (var (z, end, x) in new[] { (front - 0.12, 'F', w * 0.3), (back + 0.16, 'R', w * 0.44) })
            {
                Carts.TyreWheel(kit, $"Wheel_{end}{Workshop.Letter(side)}", new(side * x, radius, z), radius, 0.03);
                kit.Box(Body, new(side * x, radius * 2 + 0.02, z), 0.045, 0.05, 0.06, Material.Mechanical);
            }
            kit.Tube(Body, [new(side * w * 0.3, radius * 2 + 0.03, front - 0.12), new(side * w * 0.44, radius * 2 + 0.045, back + 0.16), new(side * w * 0.46, floor - 0.02, back + 0.13), new(side * w * 0.47, height - 0.06, back + 0.03), new(side * w * 0.47, height, back)], 0.013, Material.Chrome, 7);
        }
        foreach (var (z, x) in new[] { (front - 0.12, 0.3), (back + 0.16, 0.44) }) kit.Tube(Body, [new(-w * x, radius * 2 + 0.04, z), new(w * x, radius * 2 + 0.04, z)], 0.011, Material.Chrome, 6);
        kit.Tube(Body, [new(-w * 0.47, height, back), new(w * 0.47, height, back)], 0.017, Material.Paint, 9);

        string basket = kit.AddNode(new("Basket", Body, new(0, floor, 0)) { Part = "basket" });
        // A point of the basket, which is narrower at the bottom and in front: across from -1 to 1, along from the back to the front, and up.
        Vec3 At(double across, double along, double up) => new(
            Maths.Lerp(w * Maths.Lerp(0.4, 0.3, along), w * Maths.Lerp(0.48, 0.37, along), up) * across,
            Maths.Lerp(floor + along * 0.06, top, up),
            Maths.Lerp(back + 0.12 - up * 0.04, front - 0.16 + up * 0.12, along));

        if (kit.Detail == 0) // from far away the wires are a grey wall
        {
            foreach (int side in Workshop.BothSides) kit.Strut(basket, At(side, 0.5, 0.5) with { Z = back + 0.1 }, At(side, 0.5, 0.5) with { Z = front - 0.1 }, 0.01, top - floor, Material.Rim);
            kit.Box(basket, new(0, floor + 0.02, 0), w * 0.7, 0.01, length * 0.74, Material.Rim);
            return Carts.Weighs(21);
        }

        void Wire(double thick, params Vec3[] points) => kit.Tube(basket, points, thick, Material.Chrome, 4);
        const double thin = 0.0055;
        int hoops = kit.Fine ? 5 : 2, along = kit.Fine ? 13 : 5, across = kit.Fine ? 7 : 3;
        for (int i = 0; i <= hoops; i++)
        {
            double up = (double)i / hoops;
            Wire(i == hoops ? 0.011 : thin, At(1, 0, up), At(1, 1, up), At(-1, 1, up), At(-1, 0, up), At(1, 0, up));
        }
        for (int i = 0; i <= along; i++)
        {
            double u = (double)i / along;
            foreach (int side in Workshop.BothSides) Wire(thin, At(side, u, 0), At(side, u, 1));
            Wire(thin, At(1, u, 0), At(-1, u, 0));
        }
        for (int i = 1; i < across; i++)
        {
            double t = (double)i / across * 2 - 1;
            Wire(thin, At(t, 1, 1), At(t, 1, 0), At(t, 0, 0), At(t, 0, 1));
        }
        kit.Box(basket, new(0, top - 0.12, back + 0.1), w * 0.7, 0.2, 0.012, Material.Paint, 0.004);
        Cargo.Load(kit.Car, d.Cargo, new(w * 0.6, length * 0.55, floor + 0.07, 0), basket);
        return Carts.Weighs(21);
    }
}
