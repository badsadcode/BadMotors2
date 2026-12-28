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

Stage one is finished. 419 sedans (seven eras, all three levels of detail, every option, every slider at both ends, and 60 random mixtures) are the same as in the old version: the same nodes, materials, triangles, hinges and extras, with every point within a hundredth of a millimetre.

In 22 of them a few triangles of the bulkhead, inside the cabin lining, are the mirror image of the old ones. The hole there is filled by cutting off the shortest triangle again and again; left and right are equally short, and the last binary digit decides. `GlbCheck` accepts this only in the lining, and only when the triangles are exact mirror images.

## What stage one leaves out

- **The 1920s, 1930s and 1950s.** There the old version doesn't build an ordinary sedan at all: it borrows the body of a character (Box Sedan, Streamliner, Jukebox), made of free-standing fenders, pods and fins. Those come with stage 2.
- Options drawn by files of later stages: lamps on pods, hooded or shaped lamps, shaped grilles, wire and wooden wheels, open roofs, roof racks, towing, wasteland parts, lift.
- Jobs other than civilian; condition, dirt and markings; the nodes for seats and cargo.

The body skin is the exception: it's ported whole, for all cars, because its formulas are so entangled that taking out half of them would mean doing the work twice. `badmotors compare-skins` checks it against the skins of all 109 cars of the old version, in all ten eras.

## Where things are

| Old | New |
|---|---|
| `core/mesh.js` | `Mesh.cs` (faces, shading), `Mesh.Cutting.cs` (inset, cut, lining), `Mesh.Solids.cs` (box, sweep, lathe, tube) |
| `core/body.js` | `Body/` |
| `core/presets.js` | `Design/` |
| `core/car.js`, `extras.js`, `hood.js` | `Car/`, one class per part of the car |
| `core/pack.js`, `materials.js`, `glb.js` | `Output/` |
| the comparison | `Checking/` |

All geometry is calculated in `double`, as JavaScript does, and rounded to `float` only in the buffers.

## How to check a new part

1. Add its options or types to `CarOption`, `CarType` or `CarEra`, and cases to `Checking/CaseList.cs`.
2. `badmotors cases many --out H:/.../many.json`
3. `node tools/dump-old.mjs cars --cases H:/.../many.json --out H:/.../many`
4. `badmotors compare many --old H:/.../many`

The tests do the same with a small set that's stored in `tests/BadMotors.Core.Tests/Old`.

## Open questions for Tom

1. The proposal was to drop the offline single-file HTML version, and to rebuild the AI connection (MCP) late. Both are assumed here.
2. Noor Interchange asks for a `<name>.noor.json` beside each GLB. The old version doesn't write one, so this one doesn't either. It could be added in stage 4.
