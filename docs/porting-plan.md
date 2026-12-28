# Porting plan

BadMotors is being translated from JavaScript (three.js in an Electron window) to C#, so that it belongs to the family of Bad generators. The old project keeps the name BadMotors on GitHub; this one is BadMotors2 there. The old one stays as it is and keeps working until this one can do everything it does.

## Rules

- **Translate, don't redesign.** The old vehicles look right and the old code already solved the hard problems: one skin cut into parts, normals before cutting, a lined cabin, no leaks.
- **The old version is the answer key.** The same recipe goes through both, and `badmotors compare` checks the two GLB files. A part counts as ported when that passes.
- **Part names, hinges and `extras.noor` stay the same.** Other projects already use exported vehicles.
- **Refuse what isn't ported.** A setting from a later stage is an error, never a silently different car.

## How big it is

The old core is 72 files and about 1.2 MB of dense JavaScript. The list below follows its files.

## Stages

| Stage | What | Old files |
|---|---|---|
| **1. The sedan** | Mesh tools, random numbers, materials, GLB, the body skin, everything on an ordinary sedan, three levels of detail, app and command line | `mesh` `body` `hood` `pack` `materials` `glb`, parts of `car` `presets` `extras` `parts` |
| 2. Other cars and trucks | The nine other everyday types, then the characters: old-timers, fifties, faces, SUVs, open cars, campers, trucks. The jobs (taxi, police…) and wasteland | `models` `vintage` `prewar` `fifties` `faces` `suv` `open` `campers` `field` `wasteland` `loads` `bodies` `recovery`, the rest of `car` `extras` `parts` |
| 3. Paint and age | Liveries, lettering, rust and dirt as textures, lost parts, your own picture | `skin` `livery` `lettering` `wear` `art` `png` |
| 4. What a game needs | Seats, cargo spaces, controls and their animations | `seats` `holds` `controls` `joints` |
| 5. Trailers, buses, rail, carts | The body builder made of bays, and everything towed | `shell` `bus` `coaches` `rail` `carts` `rigs` `trailers` `towing` `hitched` |
| 6. Machines and army | | `rig` `machines` `farm` `armour` `army` `bikes` |
| 7. Aircraft, boats, sci-fi | | `hull` `wings` `air` `jets` `props` `gunship` `haul` `ships` `sails` and the boats, `hover` `scifi` `walker` |
| 8. Around it | Batch export, garage, a server for AI helpers | `batch`, old `app/` |

## Where it stands

All eight stages are finished: the 194 vehicles of the old version, everything the old version builds, and everything around them. "The same" means the same nodes, materials, triangles, hinges, extras and animations, with every point within a hundredth of a millimetre and every texel of the paint identical.

- Every type in the era it was born in, in two levels of detail.
- For the everyday types and about 40 characters, some 330 cars each: every era in all levels of detail, every job, every option, every slider at both ends (condition and dirt too), every kind of marking, and 40 random mixtures.
- For most of the others about 110 cars each, with the same mixture as far as it applies to them.
- `badmotors batch` writes the same parts.csv as the old one.
- `badmotors compare-sheets` does the same for painting templates and for pictures painted on them.
- `badmotors compare-designs` and `compare-skins` check the numbers and the bare bodies by themselves.

### Ties

Now and then two answers are equally good, and the last binary digit of a calculation decides. It may fall differently in the two versions, and `GlbCheck` accepts that, only in these places:

- the lining of the cabin: a hole is filled by cutting off the shortest triangle again and again, and left and right are equally short. The rest of that hole may then be divided differently too, but it stays the same flat wall;
- flat strips on tail fins, whose section can be turned either way;
- the edges of off-road tyres, which are exactly as sharp as the limit for smooth shading.

### One mistake that isn't repeated

The old version sometimes stores one point of the body under two numbers. When a flat tyre lowers the car, such a point goes down twice, so on some wrecks the back wall of the cab has a corner that's up to 4.5 cm too low. Here every point goes down once. `tools/dump-old.mjs` corrects that while it runs, so that the comparison is about everything else.

### What's different on purpose

- There's no offline HTML version, and a batch export writes a folder, not a ZIP file.
- The app keeps its garage in a folder of its own, not in that of the old version, and makes it only when there's something to keep. `BADMOTORS_HOME` moves it.
- The app shows boats in see-through water.

### What this version adds

- Doors that people fit through, with a slider for the front and the rear ones (`Body/DoorLayout.cs`). The car gets longer where that's needed. `doorFit` = `drawn` gives the old doors.
- The group Proportions for what isn't a car (`Design/Proportion.cs`, carried out by `Car/Reshaper.cs`).
- A dropship with more detail and options. `fittings` = `plain` gives the old one.
- Nine vehicles from the future, on `Car/FutureKit.cs`: hover tank, hover bike, moon buggy, ore hauler, cargo strider, star fighter, orbital shuttle, star freighter, cargo drone.

The comparison sets those two answers, and leaves the new vehicles and sliders out (`CaseList`). A control, option or type that's marked `IsNew` doesn't use up a random number, so seeds still give the same old vehicles.

### Oddities of the old version, copied faithfully

- The boxes round the windscreen of the carrier don't quite follow its sloping front.
- In `trawler.js` a comment in the middle of a line swallows the rest of it, so the trawler never gets its hatch cover and fish crates.

## Where things are

| Old | New |
|---|---|
| `core/mesh.js` | `Mesh.cs` (faces, shading), `Mesh.Cutting.cs` (inset, cut, lining), `Mesh.Solids.cs` (box, sweep, lathe, tube) |
| `core/body.js` | `Body/` |
| `core/presets.js` | `Design/` |
| `core/car.js`, `hood.js`, `suv.js`, `open.js`, `faces.js`, `wasteland.js` and others | `Car/`, one class per part of the car |
| `core/extras.js`, `loads.js`, `parts.js` | `Trucks.cs`, `TruckGear.cs`, `PlainBodies.cs`, `WorkBodies.cs`, `Cargo.cs`, `Container.cs` |
| `core/bodies.js`, `recovery.js` | `RefuseBody.cs`, `FireLadder.cs`, `RocketRack.cs`, `SlideBed.cs` |
| `core/shell.js`, `campers.js` | `BayBody.cs`, `Campers.cs`, `Motorhome.cs` (the box on a van), `AmericanMotorhome.cs` |
| `core/fleet.js` | `Design/CarType.Others.cs`, `Design/PlainDesigner.cs`, `Car/VehicleBuilder.cs` |
| `core/rigs.js`, `trailers.js`, `towing.js`, `hitched.js` | `BigRig.cs`, `SemiTrailer.cs`, `SmallTrailers.cs`, `BoatTrailer.cs`, `Towing.cs` |
| `core/rail.js` | `RailKit.cs` (bogies, buffers, lamps, seats), `Trams.cs`, `Locomotives.cs`, `SteamEngine.cs`, `Wagons.cs` |
| `core/bus.js`, `coaches.js` | `BusKit.cs` (wheels, bumpers, seats), `CityBus.cs`, `TrolleyPoles.cs`, `TouringCoach.cs`, `SchoolBus.cs` |
| `core/carts.js` | `Carts.cs`, `ShoppingTrolley.cs` |
| `core/rig.js`, `machines.js`, `farm.js`, `armour.js`, `army.js`, `bikes.js` | `MachineKit.cs`, `ArmourKit.cs` and one class per vehicle, such as `Excavator.cs` |
| `core/hull.js`, `ships.js`, `sails.js` and the boats | `ShipKit.cs` and one class per vessel, such as `RiverPusher.cs` |
| `core/wings.js`, `air.js`, `jets.js`, `props.js`, `gunship.js`, `haul.js` | `AircraftKit.cs`, `Airscrew.cs` and one class per aircraft |
| `core/hover.js`, `scifi.js`, `walker.js` | `HoverKit.cs`, `SciFiKit.cs`, `HalfSkin.cs` and one class per vehicle |
| `core/wear.js` | `Car/Wear.cs` (lost parts, flat tyres); the ageing of materials is in `Output/Material.cs` |
| `core/skin.js`, `livery.js`, `lettering.js` | `Paint/`: `PaintMap` (which texel is where on the car), `FreeMetal` (room for signs), `Livery`, `Lettering`, `Weather`, `CarPaint` |
| `core/art.js`, `png.js` | `Paint/`: `PaintingSheet`, `OwnPicture`, `PictureGallery`; `Output/Png.cs` |
| `core/seats.js` | `Use/Seating.cs` (who sits where and gets out where), `Use/Surroundings.cs` (where somebody can stand) |
| `core/holds.js` | `Use/Stowage.cs`, `Use/ClearRoom.cs`; trunks are in `Car/TrunkSpace.cs` |
| `core/controls.js` | `Use/Controls.cs`, `Use/Animation.cs` |
| `core/joints.js` | `Use/Motion.cs`; how boats rock and submarines dive: `Use/Floating.cs` |
| `core/batch.js` | `Files/Batch.cs`; `BatchCommand.cs` in the command line |
| `app/home.mjs`, `app/mcp.mjs` | `Files/HomeFolder.cs`, `Files/Garage.cs`; `McpServer.cs` in the command line |
| `core/pack.js`, `materials.js`, `glb.js` | `Output/` |
| the comparison | `Checking/` |

All geometry is calculated in `double`, as JavaScript does, and rounded to `float` only in the buffers.

## How to check a new part

1. Add its options or types to `CarOption`, `CarType` or `CarEra`, and cases to `Checking/CaseList.cs`.
2. `badmotors cases TYPE --out H:/.../TYPE.json` (or `types` for one of each, or `few`)
3. `node tools/dump-old.mjs cars --cases H:/.../TYPE.json --out H:/.../TYPE`
4. `badmotors compare TYPE --old H:/.../TYPE`

The tests do the same with a small set that's stored in `tests/BadMotors.Core.Tests/Old`.

## Open questions for Tom

1. The offline single-file HTML version was dropped. That was the proposal, and nobody has confirmed it.
2. Noor Interchange asks for a `<name>.noor.json` beside each GLB. The old version doesn't write one, so this one doesn't either. It would be small to add.
