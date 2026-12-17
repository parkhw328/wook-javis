// Optional, only after editing wjavis.svg. Run from the repository root.
// npm install --prefix artifacts/icon-tools --ignore-scripts @resvg/resvg-js@2.6.2
// node assets/build-icons.mjs
import { createRequire } from 'node:module';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';

const require = createRequire(new URL('../artifacts/icon-tools/package.json', import.meta.url));
const { Resvg } = require('@resvg/resvg-js');
const logo = readFileSync('assets/wjavis.svg');
function render(value) {
  return new Resvg(logo, { fitTo: { mode: 'width', value } }).render().asPng();
}

// Render every scale from the paths. ICO stores a 256-pixel dimension as zero.
const sizes = [16, 20, 24, 28, 32, 40, 48, 64, 96, 128, 256];
const directory = Buffer.alloc(6 + sizes.length * 16);
directory.writeUInt16LE(1, 2);
directory.writeUInt16LE(sizes.length, 4);
let offset = directory.length;
const images = sizes.map((size, i) => {
  const png = render(size);
  const entry = 6 + 16 * i;
  directory[entry] = directory[entry + 1] = size % 256;
  directory.writeUInt16LE(1, entry + 4);
  directory.writeUInt16LE(32, entry + 6);
  directory.writeUInt32LE(png.length, entry + 8);
  directory.writeUInt32LE(offset, entry + 12);
  offset += png.length;
  return png;
});
writeFileSync('assets/wjavis.ico', Buffer.concat([directory, ...images]));
writeFileSync('assets/wjavis.png', render(512));
const skill = 'skills/wook-javis/assets';
mkdirSync(skill, { recursive: true });
writeFileSync(`${skill}/wjavis-small.png`, render(64));
writeFileSync(`${skill}/wjavis.png`, render(256));
