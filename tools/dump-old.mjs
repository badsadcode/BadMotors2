/**
 * Asks the old JavaScript BadMotors for its answers, so the C# version can be compared with it. Reads the old project, writes nothing there.
 *
 *   node tools/dump-old.mjs cars  --cases cases.json --out H:/somewhere [--gzip]    one GLB per case, as the old version exports it
 *   node tools/dump-old.mjs designs --out H:/somewhere/designs.json                 what thousands of recipes turn into, before anything is built
 *   node tools/dump-old.mjs skins --out H:/somewhere/skins.json                     the bare body skin of every car the old version knows
 *   node tools/dump-old.mjs pictures --cases cases.json --out H:/somewhere          a picture per case, drawn by the old version itself
 *   node tools/dump-old.mjs sheets --cases cases.json --out H:/somewhere            per case: the painting template, a painted one, what that turns into, and the car wearing it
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

// The old version sometimes stores one point under two numbers. When a flat tyre lowers the car, such a point goes down twice, and the cab's back wall comes off
// the skin by up to a few centimetres. That's a mistake the new version doesn't repeat, so every point gets its own copy here. The old files stay as they are.
const { Mesh } = await old('mesh.js'), { vert, loose } = Mesh.prototype;
Mesh.prototype.vert = function (p) { return vert.call(this, [...p]); };
Mesh.prototype.loose = function (p) { return loose.call(this, [...p]); };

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

  async designs() {
    const { design, TYPES, ERAS, PURPOSES, OPTIONS, CONTROLS, limits, rng } = await old('presets.js');
    const cars = Object.keys(TYPES).filter((t) => !TYPES[t].build && TYPES[t].own?.load !== 'fifth'), eras = Object.keys(ERAS), jobs = Object.keys(PURPOSES), r = rng(2026), any = (list) => list[Math.floor(r() * list.length)];
    const liveries = ['auto', 'plain', 'company', 'stripes', 'racing', 'number', 'checks', 'blocks']; // the others are for trains, aircraft and boats
    const later = new Set(['tow', 'trailer', 'push', 'freight', 'current', 'under']), sliders = new Set(['windows', 'cab', 'shoe', 'arm', 'bucket', 'blade', 'mast', 'chord', 'body', 'rotor', 'draught']);
    const recipes = [];
    for (const type of cars) for (const era of eras) recipes.push({ type, era }, { type, era, purpose: any(jobs), seed: Math.floor(r() * 1e5) });
    for (let i = 0; i < 3000; i++) {
      const type = any(cars), set = {};
      for (const [key, answers] of Object.entries(OPTIONS)) if (!later.has(key) && (key !== 'load' || TYPES[type].own?.load) && r() < 0.25) set[key] = any(Object.keys(answers).filter((a) => a !== 'fifth' && (key !== 'livery' || liveries.includes(a))));
      for (const [, key] of CONTROLS) if (!sliders.has(key) && r() < 0.15) { const [low, high] = limits(type, key); set[key] = low + r() * (high - low); }
      recipes.push({ type, era: any(eras), purpose: any(jobs), seed: r() < 0.5 ? 0 : Math.floor(r() * 1e5), set });
    }
    writeFileSync(options.out, JSON.stringify(recipes.map((recipe) => ({ recipe, design: design(recipe) }))));
    console.log(`${recipes.length} designs in ${options.out}`);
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

  async sheets() {
    const { buildCar } = await old('car.js'), { toGLB } = await old('glb.js'), { template, fromPicture, gallery } = await old('art.js'), { png, unpng } = await old('png.js');
    mkdirSync(options.out, { recursive: true });
    for (const { name, recipe } of cases()) {
      const car = buildCar(recipe), sheet = template(car), { w, h, rgba } = unpng(sheet.data), put = (end, data) => writeFileSync(join(options.out, name + end), data);
      // Something to look at: slanted bands in two colours over the left half, with the lines of the template left in.
      for (let y = 0; y < h; y++) for (let x = 0; x < w / 2; x++) { const o = (y * w + x) * 4, k = (x + y) >> 6; if (!rgba[o + 3] && k % 3) rgba.set(k % 3 === 1 ? [200, 60, 20, 255] : [30, 60, 200, 128], o); }
      const painted = png(w, h, rgba, 4), { id, data } = fromPicture(painted, car.design); gallery.files.set(id, data);
      put('_sheet.png', sheet.data); put('_painted.png', painted); put('_art.png', data); put('.glb', toGLB(buildCar({ ...recipe, art: id }), name));
    }
    console.log(`${cases().length} sheets in ${options.out}`);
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
if (!jobs[job]) { console.error('cars, designs, skins, sheets or pictures?'); process.exit(1); }
await jobs[job]();
