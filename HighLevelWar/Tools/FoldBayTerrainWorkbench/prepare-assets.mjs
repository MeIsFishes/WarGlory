import { readFileSync, writeFileSync, mkdirSync, readdirSync } from 'node:fs';
import { basename, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = fileURLToPath(new URL('.', import.meta.url));
const read = name => readFileSync(join(here, name), 'utf8');
const root = join(here, '../../Assets/Resources/Crown/Art');
const layout = JSON.parse(read('layout.json'));
const empire = JSON.parse(read('../../Assets/Resources/Crown/Data/FactionTerrain/CrownFactionTerrain_Empire.json'));
const surface = type => empire.Textures.find(t => t.Terrain === type);
const grass = surface('Plain'), earth = surface('Road');
layout.scale = [grass.FieldScale, earth.FieldScale];
const keys = {grass:grass.SpriteKey, earth:earth.SpriteKey, gravel:'Crown_Terrain_Road_Gravel',
  deck:'Crown_Terrain_Bridge'};
for (const {key} of [...layout.plants, ...layout.sites]) keys[key] = key;
const files = readdirSync(root, {recursive:true}).filter(f => f.endsWith('.png'));
const assets = {};
for (const [name,key] of Object.entries(keys)) {
  const paths = files.filter(f => basename(f,'.png') === key);
  if (paths.length !== 1) throw Error('Missing or ambiguous texture '+key);
  assets[name] = 'data:image/png;base64,' + readFileSync(join(root,paths[0])).toString('base64');
}
// Pack original material inputs so opening the HTML locally permits Canvas pixel reads.
const html = read('index.html').replace('/*styles*/', () => read('style.css'))
  .replace('/*source*/', () => 'const layout='+JSON.stringify(layout)+', sources='+JSON.stringify(assets)+';\n'+
    ['terrain.js','mountain.js','app.js'].map(read).join('\n'));
mkdirSync(join(here,'dist'),{recursive:true});
writeFileSync(join(here,'dist/index.html'),html);
console.log('Built',layout.rows[0].length,layout.rows.length,'from',Object.values(keys).join(', '));
