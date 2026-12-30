// Run after Phoebe > Preview Journal. All outputs use the actual Unity renders.
const path = require('node:path');
const sharp = require('sharp');
const root = path.resolve(__dirname, '..');
const source = name => path.join(root, 'Build/Market', name + '.png');
const art = name => path.join(root, 'Artwork', name);
async function main() {
  await sharp(source('Fishing')).resize(1020).png().toFile(art('Journal.png'));
  const panels = await Promise.all(['Market', 'Outfit', 'Home'].map(async (name, index) => ({
    input: await sharp(source(name)).extract({left: 20, top: 0, width: 792, height: 1200})
      .resize(495).png().toBuffer(),
    left: index * 495, top: 0
  })));
  await sharp({create: {width: 1485, height: 750, channels: 3, background: '#d5e2f5'}})
    .composite(panels).png().toFile(art('Market.png'));
  const width = 768, height = 256, count = 90;
  const images = Buffer.alloc(width * height * 3 * count);
  for (let i = 0; i < count; i++) {
    const pixels = await sharp(source('Work' + String(i).padStart(3, '0')))
      .resize(width, height).removeAlpha().raw().toBuffer();
    pixels.copy(images, width * height * 3 * i);
  }
  const delay = Array.from({length: count}, (_, i) => [70, 60, 70][i % 3]);
  await sharp(images, {raw: {width, height: height * count, channels: 3, pageHeight: height}})
    .gif({loop: 0, delay, effort: 5, dither: .35, interFrameMaxError: 3, interPaletteMaxError: 10})
    .toFile(art('Work.gif'));
}
main().catch(error => {console.error(error); process.exitCode = 1;});
