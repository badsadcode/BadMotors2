# BadMotors

A generator of low-poly cars and trucks for games. You choose a vehicle, an era and a job, move sliders, and export a GLB with separate doors, lids, windows, lamps and wheels, with their hinges, in three levels of detail.

This is the C# version of the older JavaScript BadMotors. It's being ported in stages. So far it builds **103 cars and trucks in ten eras, from new to wreck, with markings, lettering or a picture of your own**. For seats and cargo spaces, big rigs with trailers, buses, machines, aircraft and boats, use the old one. [docs/porting-plan.md](docs/porting-plan.md) says what comes when.

## Running it

It needs the .NET 10 SDK.

    dotnet run --project src/BadMotors.App
    dotnet run --project src/BadMotors.Cli -- help
    dotnet run --project src/BadMotors.Cli -- export --type muscle --era 70s --seed 7 --set length=4.8 --out car.glb
    dotnet run --project src/BadMotors.Cli -- picture --type fireengine --view quarter,rear --open 0.8 --out car.png
    dotnet run --project src/BadMotors.Cli -- export --type van --text "BAD IDEAS" --number 42 --set condition=30 --set dirt=60 --out van.glb
    dotnet test

### Your own picture on a car

1. Get the shape right first, because a template only fits the car it was made for.
2. `badmotors sheet car.motor.json --out sheet.png`, or **Save template** in the app: the car from five sides, see-through where paint goes.
3. Paint on it in any program that writes PNG. The lines may stay in; they're taken out.
4. `badmotors paint car.motor.json --picture sheet.png --out painted.motor.json`, or **Load picture** in the app. The app watches the file, so every time you save it the car changes.

The picture is kept as `art/<name>.png` beside the recipe. Move both together.

## How it's built

| Project | What it does |
|---|---|
| `BadMotors.Core` | Everything about cars. No windows, no graphics card. |
| `BadMotors.Rendering` | Draws a car, or any GLB of ours, with OpenGL. |
| `BadMotors.App` | The window (Avalonia). |
| `BadMotors.Cli` | Export, pictures and the comparison with the old version. |

A car is made like this:

1. `Design/`: a **recipe** (type, era, job, seed, own settings) becomes a **design**, a full list of numbers and choices.
2. `Body/`: the design becomes one closed skin, already shaded.
3. `Car/`: glass, lamps, doors and lids are cut out of that skin, so they always fit. The cabin is lined with the skin's own inside, and wheels, seats and small parts are added. On a truck everything behind the cab is taken off first and replaced by a frame and a body. `CarBuilder` shows the order.
4. `Output/`: faces are sorted into nodes and materials.
5. `Paint/`: a car that's old, dirty or marked gets two textures for its paint: the colour, and lacquer, roughness and metal together. All sides of the car lie on them, see `Template`. A clean, plain car has none.
6. `GlbWriter` writes it all as a GLB.

Metres, +Y up, nose along +Z; the car's left is +X. What a game needs is in `extras.noor` of the nodes and in `asset.extras.vehicle`.

`Checking/` compares our GLBs with those of the old version. `tools/dump-old.mjs` makes the old ones; it only reads the old project.

## Licence

MIT, see [LICENSE](LICENSE).
