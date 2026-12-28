/**
 * Asks the old JavaScript BadMotors for its answers, so the C# version can be compared with it. Reads the old project, writes nothing there.
 *
 *   node tools/dump-old.mjs cars  --cases cases.json --out H:/somewhere [--gzip]    one GLB per case, as the old version exports it
 *   node tools/dump-old.mjs skins --out H:/somewhere/skins.json                     the bare body skin of every car the old version knows
 *   node tools/dump-old.mjs pictures --cases cases.json --out H:/somewhere          a picture per case, drawn by the old version itself
 *
 * --old says where the old project is. A case is { "name": "...", "recipe": { ... } }.
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { parseArgs } from 'node:util';
import { gzipSync } from 'node:zlib';

const { values: options, positionals: [job] } = parseArgs({
  allowPositionals: true,
  options: {
    old: { type: 'string', default: 'D:/Sage/BadMotor/BadMotors' },
    cases: { type: 'string' },
    out: { type: 'string' },
    view: { type: 'string', default: 'front,rear,side' },
    gzip: { type: 'boolean', default: false },
  },
});
const old = (file) => import(pathToFileURL(resolve(options.old, 'core', file)).href);
const cases = () => JSON.parse(readFileSync(options.cases, 'utf8'));

const jobs = {
  async cars() {
    const { buildCar } = await old('car.js'), { toGLB } = await old('glb.js');
    mkdirSync(options.out, { recursive: true });
    for (const { name, recipe } of cases()) {
      const glb = toGLB(buildCar(recipe), name);
      writeFileSync(join(options.out, name + (options.gzip ? '.glb.gz' : '.glb')), options.gzip ? gzipSync(glb, { level: 9 }) : glb);
    }
    console.log(`${cases().length} vehicles in ${options.out}`);
  },

  async skins() {
    const { lodOf } = await old('car.js'), { buildSkin } = await old('body.js'), { design, TYPES, ERAS } = await old('presets.js');
    const list = [];
    for (const type of Object.keys(TYPES).filter((t) => !TYPES[t].build)) {
      for (const [i, era] of Object.keys(ERAS).entries()) {
        const d = design({ type, era, seed: i * 3 }), lod = i % 3, s = buildSkin(d, lodOf(d, lod));
        // every patch of the skin as one flat row of numbers, in micrometres
        const patches = Object.fromEntries(['band', 'house', 'hood', 'deck', 'roof'].map((k) => [k, s[k].flat(2).map((x) => Math.round(x * 1e6))]));
        list.push({ name: `${type}_${era}`, lod, arch: lodOf(d, lod).arch, design: d, faces: s.mesh.f.length, points: s.mesh.p.length, rim: s.skinRim, patches });
      }
    }
    writeFileSync(options.out, JSON.stringify(list));
    console.log(`${list.length} skins in ${options.out}`);
  },

  async pictures() {
    const { buildCar } = await old('car.js'), { shot } = await old('shot.js');
    mkdirSync(options.out, { recursive: true });
    for (const { name, recipe } of cases()) {
      const car = buildCar(recipe);
      for (const view of options.view.split(',')) writeFileSync(join(options.out, `${name}_${view}.png`), shot(car, { view }));
    }
  },
};
if (!jobs[job]) { console.error('cars, skins or pictures?'); process.exit(1); }
await jobs[job]();
