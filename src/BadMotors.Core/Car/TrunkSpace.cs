using System.Text.RegularExpressions;

namespace BadMotors.Core;

/// <summary>The room for luggage in a car: behind the last seats, under a lid, or on the bed of a pickup. Trucks get theirs from their bodies.</summary>
internal static partial class TrunkSpace
{
    [GeneratedRegex("^Seat_(Row|Rear|F)")] private static partial Regex Seat { get; }

    public static void Find(CarBuild car)
    {
        if (!car.Detail.Opens || car.Design.IsTruck) return;
        var (d, skin, z) = (car.Design, car.Skin, car.Skin.Places);
        double tail = z.Tail + 0.03, floor = skin.FloorY + 0.05;
        double behindSeats = car.Nodes.Values.Where(n => Seat.IsMatch(n.Name)).Select(n => n.Pivot.Z).DefaultIfEmpty(z.RearAxle + 0.5).Min() - 0.42;

        void Add(double low, double height, double back, double front, string? kind, params string[] doors) =>
            car.AddSpace(new("Body", new(0, low, (back + front) / 2), d.Width - 0.1, height, front - back) { Kind = kind, Doors = doors });

        if (d.IsPickup)
        {
            if (d.Camper != "cabin") Add(d.BeltRearY - d.Bed, d.Camper == "canopy" ? 1.6 : d.Bed + 0.75, tail, skin.Deck[0][0].Z, null, "Trunk", "Door_Camper");
        }
        else if (d.PanelVan)
        {
            if (d.Galley) return;
            if (d.Glazed) Add(floor, d.Height - floor, tail, behindSeats, "trunk", "Door_BL", "Door_BR");
            else Add(floor, d.Height - floor, tail, behindSeats, "hold", "Door_BL", "Door_BR", "Door_RL", "Door_RR");
        }
        else if (d.ShortDeck) Add(floor, (d.Top == "open" ? d.Height : d.BeltRearY + 0.02) - floor, tail, behindSeats, "trunk", "Trunk");
        else if (d.RearEngine) Add(floor, d.CowlY - floor, car.CabinFront + 0.06, d.Length / 2 - 0.05, "trunk", "Hood", "Hood_R");
        else Add(floor, d.BeltRearY - floor + 0.1, tail, Math.Min(skin.Deck[0][0].Z, skin.Band[car.Columns.RearPillar].Min(p => p.Z)) - 0.03, "trunk", "Trunk");
    }
}
