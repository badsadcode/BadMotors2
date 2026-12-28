# BadMotors

A generator of low-poly vehicles for games. You choose a vehicle, an era and a job, move sliders, and export a GLB with separate doors, lids, windows, lamps and wheels, with their hinges, in three levels of detail.

There are **203 vehicles**: cars and trucks, trailers, buses, trains, carts, machines, tanks, aircraft, boats and science fiction, from a hover bike to a star freighter. They can be new or worn out, with markings, lettering or a picture of your own, and they have seats, cargo spaces and working machinery.

This is the C# version of the older JavaScript BadMotors. The same recipe gives the same vehicle in both, once you ask for doors "as first drawn" and "plain" fittings on a dropship; [docs/porting-plan.md](docs/porting-plan.md) says how that was checked.

## Running it

It needs the .NET 10 SDK.

    dotnet run --project src/BadMotors.App
    dotnet run --project src/BadMotors.Cli -- help
    dotnet run --project src/BadMotors.Cli -- export --type muscle --era 70s --seed 7 --set length=4.8 --out car.glb
    dotnet run --project src/BadMotors.Cli -- picture --type fireengine --view quarter,rear --open 0.8 --out car.png
    dotnet run --project src/BadMotors.Cli -- picture --type fireengine --people --control Ladder=0.6 --out ladder.png
    dotnet run --project src/BadMotors.Cli -- picture --type bendybus --view top --bend 0.8 --out bend.png
    dotnet run --project src/BadMotors.Cli -- controls --type garbage
    dotnet run --project src/BadMotors.Cli -- export --type van --text "BAD IDEAS" --number 42 --set condition=30 --set dirt=60 --out van.glb
    dotnet run --project src/BadMotors.Cli -- batch --types tipper,mixer --seeds 1-5 --lods 0,1,2 --out trucks
    dotnet test

### Your own picture on a car

1. Get the shape right first, because a template only fits the car it was made for.
2. `badmotors sheet car.motor.json --out sheet.png`, or **Save template** in the app: the car from five sides, see-through where paint goes.
3. Paint on it in any program that writes PNG. The lines may stay in; they're taken out.
4. `badmotors paint car.motor.json --picture sheet.png --out painted.motor.json`, or **Load picture** in the app. The app watches the file, so every time you save it the car changes.

The picture is kept as `art/<name>.png` beside the recipe. Move both together.

### Many at once

`badmotors batch`, or **Export many** in the app, makes a folder for each vehicle, and two lists of every part in them: `parts.csv` for a spreadsheet and `batch.json` for a game's importer. The recipes are in `batch.json` too, so `badmotors batch --recipes batch.json` runs it again.

### The garage

**Save to garage** keeps a vehicle on the shelf under **My garage**. It's a folder with a small JSON file and a picture for each, in `Documents/BadMotors2`. To have it somewhere else, set the environment variable `BADMOTORS_HOME` to a folder and start the app again.

### Letting an AI build cars

`badmotors mcp` is a server for AI helpers that speak the Model Context Protocol. They can list and describe vehicles, look at pictures of them, export them, use the garage, and put a vehicle on the screen of the running app. Publish the command line first, then tell your helper where it is. For Claude Code:

    dotnet publish src/BadMotors.Cli -c Release -o tool
    claude mcp add badmotors -- <full path>/tool/badmotors.exe mcp

If you use `BADMOTORS_HOME`, the helper has to see it as well.

### Changing the shape

Cars have sliders for everything from the wheelbase to the width of each door. Doors come out wide enough for people; **Doors: As first drawn** brings back those of the old version. Aircraft, boats, trains and machines have a group **Proportions**: how long the nose and the tail are, how high the upper part is, the size of a turret, the engines or the fins. What comes from the future also has a group **Sci-fi**, with weapons, cargo, engines, wings and fittings.

## How it's built

| Project | What it does |
|---|---|
| `BadMotors.Core` | Everything about cars. No windows, no graphics card. |
| `BadMotors.Rendering` | Draws a car, or any GLB of ours, with OpenGL. |
| `BadMotors.App` | The window (Avalonia). |
| `BadMotors.Cli` | Export, pictures, the server for AI helpers, and the comparison with the old version. |

A car is made like this:

1. `Design/`: a **recipe** (type, era, job, seed, own settings) becomes a **design**, a full list of numbers and choices.
2. `Body/`: the design becomes one closed skin, already shaded.
3. `Car/`: glass, lamps, doors and lids are cut out of that skin, so they always fit. The cabin is lined with the skin's own inside, and wheels, seats and small parts are added. On a truck everything behind the cab is taken off first and replaced by a frame and a body. `CarBuilder` shows the order. Anything that isn't a car has no such skin: `VehicleBuilder` hands it to a drawing of its own, such as `CityBus` or `SteamEngine`.
4. `Use/`: places for people, room for cargo and everything that can be worked are found on the finished car. Beds, benches and boxes are noted down while they're drawn; seats and trunks are measured.
5. `Output/`: faces are sorted into nodes and materials.
6. `Paint/`: a car that's old, dirty or marked gets two textures for its paint: the colour, and lacquer, roughness and metal together. All sides of the car lie on them, see `Template`. A clean, plain car has none.
7. `GlbWriter` writes it all as a GLB, with an animation for every control and one called `Work`.

Metres, +Y up, nose along +Z; the car's left is +X. What a game needs is in `extras.noor` of the nodes and in `asset.extras.vehicle`.

`Files/` has everything that's kept on disk: batches, the garage, and the folder it's in.

`Checking/` compares our GLBs with those of the old version. `tools/dump-old.mjs` makes the old ones; it only reads the old project.

## Licence

MIT, see [LICENSE](LICENSE).
