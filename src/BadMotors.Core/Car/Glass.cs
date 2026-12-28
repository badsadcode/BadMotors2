namespace BadMotors.Core;

/// <summary>Windows: cells of the skin with a frame of paint and a rubber or chrome strip round them.</summary>
internal static class Glass
{
    public static void Cut(CarBuild car)
    {
        var (d, x) = (car.Design, car.Columns);
        CarBuild.Paint(car.Pick(t => t.Patch == Patch.Side && t.J == 0), d.TrimMaterial);
        CarBuild.Paint(car.Pick(t => t.Patch == Patch.Screen && t.J == 0), Material.Trim);

        bool hasQuarter = car.Skin.ShoulderZ(x.Screen) - car.Skin.ShoulderZ(x.FrontDoor) > 0.27; // room for a small pane in front of the door
        foreach (int side in CarBuild.BothSides)
        {
            char s = CarBuild.Letter(side);
            // Columns of the house are counted from the windscreen.
            List<Face> Cells(int from, int to) => car.Pick(t => t.Patch == Patch.Side && t.Side == side && t.I >= from - x.Screen && t.I < to - x.Screen && t.J is 1 or 2);
            Window(car, Cells(x.FrontDoor, x.MiddlePillar), d.PillarW * 0.62, $"Window_F{s}");
            Window(car, Cells(x.MiddlePillar, x.DoorEnd), d.PillarW * 0.62, $"Window_R{s}");
            if (hasQuarter) Window(car, Cells(x.Screen, x.FrontDoor), d.PillarW * 0.6, $"Window_Q{s}");
            car.AddFixed($"Window_C{s}");
            car.AddFixed($"Window_Q{s}");
        }
        Window(car, car.Pick(t => t.Patch == Patch.Screen && t.J is 1 or 2), d.PillarW * 0.45, "Windshield");
        car.AddFixed("Windshield");
        Window(car, car.Pick(t => t.Patch == Patch.Rear && t.J is 1 or 2), d.PillarW * 0.6, "RearWindow");
    }

    private static void Window(CarBuild car, List<Face> cells, double frame, string part)
    {
        if (cells.Count == 0) return;
        if (car.Detail.Parts > 0)
        {
            car.Inset(cells, frame, 0, Material.Paint);
            car.Inset(cells, 0.012, car.Detail.Parts > 1 ? 0.007 : 0, car.Design.TrimMaterial, Material.Trim);
        }
        CarBuild.Paint(cells, Material.Glass);
        CarBuild.Claim(cells, part);
    }
}
