# BadMotors

A generator of low-poly cars for games. You choose an era, move sliders, and export a GLB with separate doors, lids, windows, lamps, seats and wheels, with their hinges, in three levels of detail.

This is the C# version of the older JavaScript BadMotors. It's being ported in stages, and so far it builds **sedans of the 1940s and of the 1960s to today**. For everything else, use the old one. [docs/porting-plan.md](docs/porting-plan.md) says what comes when.

## Running it

It needs the .NET 10 SDK.

    dotnet run --project src/BadMotors.App
    dotnet run --project src/BadMotors.Cli -- help
    dotnet run --project src/BadMotors.Cli -- export --era 70s --seed 7 --set length=4.8 --out car.glb
    dotnet run --project src/BadMotors.Cli -- picture --era 70s --view quarter,rear --open 0.8 --out car.png
    dotnet test

## How it's built

| Project | What it does |
|---|---|
| `BadMotors.Core` | Everything about cars. No windows, no graphics card. |
| `BadMotors.Rendering` | Draws a car, or any GLB of ours, with OpenGL. |
| `BadMotors.App` | The window (Avalonia). |
| `BadMotors.Cli` | Export, pictures and the comparison with the old version. |

A car is made like this:

1. `Design/`: a **recipe** (type, era, seed, own settings) becomes a **design**, a full list of numbers and choices.
2. `Body/`: the design becomes one closed skin, already shaded.
3. `Car/`: glass, lamps, doors and lids are cut out of that skin, so they always fit. The cabin is lined with the skin's own inside, and wheels, seats and small parts are added. `CarBuilder` shows the order.
4. `Output/`: faces are sorted into nodes and materials and written as a GLB.

Metres, +Y up, nose along +Z; the car's left is +X. What a game needs is in `extras.noor` of the nodes and in `asset.extras.vehicle`.

`Checking/` compares our GLBs with those of the old version. `tools/dump-old.mjs` makes the old ones; it only reads the old project.

## Licence

MIT, see [LICENSE](LICENSE).
