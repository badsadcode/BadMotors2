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

Stage 4 could come before 3 if a game needs seats first; nothing in 3 depends on it.

## Where it stands

Stages one, two and three are finished: every type that stands on its own wheels without a trailer, 103 in all, new or old, with markings and paintings. "The same" means the same nodes, materials, triangles, hinges and extras, with every point within a hundredth of a millimetre and every texel of the paint identical.

- Every type in the era it was born in, in two levels of detail.
- For the everyday types and about 40 characters, some 330 cars each: every era in all levels of detail, every job, every option, every slider at both ends (condition and dirt too), every kind of marking, and 40 random mixtures.
- `badmotors compare-sheets` does the same for painting templates and for pictures painted on them.
- `badmotors compare-designs` and `compare-skins` check the numbers and the bare bodies by themselves.

### Ties

Now and then two answers are equally good, and the last binary digit of a calculation decides. It may fall differently in the two versions, and `GlbCheck` accepts that, only in these places:

- the lining of the cabin: a hole is filled by cutting off the shortest triangle again and again, and left and right are equally short. The rest of that hole may then be divided differently too, but it stays the same flat wall;
- flat strips on tail fins, whose section can be turned either way;
- the edges of off-road tyres, which are exactly as sharp as the limit for smooth shading.

### One mistake that isn't repeated

The old version sometimes stores one point of the body under two numbers. When a flat tyre lowers the car, such a point goes down twice, so on some wrecks the back wall of the cab has a corner that's up to 4.5 cm too low. Here every point goes down once. `tools/dump-old.mjs` corrects that while it runs, so that the comparison is about everything else.

### Left for later

- **Markings for trains, aircraft and boats** come with those vehicles (stages 5 and 7).
- **Seats, beds and cargo spaces as nodes, controls, and the animations of joints** (stage 4). The joints themselves, such as a ladder or a press, are exported with their limits. Their `Cycle` is already in the code but isn't written yet. The old code marks beds and benches in campers, the operator of the fire ladder, and the room inside boxes, tanks and containers: look for `place(` and `space(` in `campers`, `bodies`, `extras`, `loads` and `parts`.
- **The Big rigs** (stage 5): types with `load: fifth`, with sleepers, chrome dress and trailers. `CarType.IsReady` keeps them out.

## Where things are

| Old | New |
|---|---|
| `core/mesh.js` | `Mesh.cs` (faces, shading), `Mesh.Cutting.cs` (inset, cut, lining), `Mesh.Solids.cs` (box, sweep, lathe, tube) |
| `core/body.js` | `Body/` |
| `core/presets.js` | `Design/` |
| `core/car.js`, `hood.js`, `suv.js`, `open.js`, `faces.js`, `wasteland.js` and others | `Car/`, one class per part of the car |
| `core/extras.js`, `loads.js`, `parts.js` | `Trucks.cs`, `TruckGear.cs`, `PlainBodies.cs`, `WorkBodies.cs`, `Cargo.cs`, `Container.cs` |
| `core/bodies.js`, `recovery.js` | `RefuseBody.cs`, `FireLadder.cs`, `RocketRack.cs`, `SlideBed.cs` |
| `core/shell.js`, `campers.js` | `BayBody.cs`, `Campers.cs`, `Motorhome.cs` |
| `core/wear.js` | `Car/Wear.cs` (lost parts, flat tyres); the ageing of materials is in `Output/Material.cs` |
| `core/skin.js`, `livery.js`, `lettering.js` | `Paint/`: `PaintMap` (which texel is where on the car), `FreeMetal` (room for signs), `Livery`, `Lettering`, `Weather`, `CarPaint` |
| `core/art.js`, `png.js` | `Paint/`: `PaintingSheet`, `OwnPicture`, `PictureGallery`; `Output/Png.cs` |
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

1. The proposal was to drop the offline single-file HTML version, and to rebuild the AI connection (MCP) late. Both are assumed here.
2. Noor Interchange asks for a `<name>.noor.json` beside each GLB. The old version doesn't write one, so this one doesn't either. It could be added in stage 4.
