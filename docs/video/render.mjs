// Renderiza film.html cuadro por cuadro y arma el MP4 y el GIF con ffmpeg.
// Uso: node render.mjs <carpeta> [--preview t1,t2,...]
import { chromium } from 'playwright-core';
import { execFileSync } from 'node:child_process';
import { mkdirSync, rmSync } from 'node:fs';
import { resolve, join } from 'node:path';
import { pathToFileURL } from 'node:url';

const dir = resolve(process.argv[2] ?? '.');
const preview = process.argv[3] === '--preview' ? process.argv[4].split(',').map(Number) : null;
const FPS = 30;
const browser = await chromium.launch({ channel: 'chrome' });
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
await page.goto(pathToFileURL(join(dir, 'film.html')).href);
await page.waitForFunction(() => [...document.images].every((i) => i.complete && i.naturalWidth > 0));
const duration = await page.evaluate(() => window.FILM_DURATION);

const frames = join(dir, 'frames');
rmSync(frames, { recursive: true, force: true }); mkdirSync(frames, { recursive: true });
const times = preview ?? Array.from({ length: Math.round(duration * FPS) }, (_, i) => i / FPS);
for (const [i, t] of times.entries()) {
  await page.evaluate((t) => window.seek(t), t);
  await page.screenshot({ path: join(frames, `${String(i).padStart(5, '0')}.png`) });
}
await browser.close();
console.log(`${times.length} cuadros (${duration.toFixed(1)} s)`);
if (preview) process.exit(0);

const ff = (args) => execFileSync('ffmpeg', ['-y', '-loglevel', 'error', ...args], { stdio: 'inherit' });
const input = ['-framerate', String(FPS), '-i', join(frames, '%05d.png')];
ff([...input, '-c:v', 'libx264', '-crf', '20', '-preset', 'slow', '-pix_fmt', 'yuv420p', '-movflags', '+faststart', join(dir, 'demo.mp4')]);
// El GIF va en el README: 720 px y 10 fps lo dejan cerca de 9 MB.
// Empieza en el segundo 1.3, con la portada visible, porque GitHub muestra el primer cuadro mientras el GIF está en pausa.
const gifInput = ['-framerate', String(FPS), '-start_number', String(Math.round(1.3 * FPS)), '-i', join(frames, '%05d.png')];
ff([...gifInput, '-vf', 'fps=10,scale=720:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=96:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle', join(dir, 'demo.gif')]);
rmSync(frames, { recursive: true, force: true });
console.log('listo: demo.mp4 y demo.gif');
