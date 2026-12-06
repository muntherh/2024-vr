const { chromium } = require('playwright');
const fs = require('fs');
(async () => {
  const [ar, mode] = [process.argv[2], process.argv[3] || 'all'];
  const [w, h] = ar === '9x16' ? [1080, 1920] : [1920, 1080];
  const dir = `${__dirname}/${mode === 'all' ? 'cframes' : 'ckeys'}_${ar}`; fs.rmSync(dir, { recursive: true, force: true }); fs.mkdirSync(dir);
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const p = await b.newPage({ viewport: { width: w, height: h }, deviceScaleFactor: 1 });
  p.on('console', m => console.log('console:', m.text())); p.on('pageerror', e => console.log('pageerror:', e.message));
  await p.goto(`http://127.0.0.1:8765/calm.html?ar=${ar}`);
  await p.waitForFunction(() => window.ready); await p.evaluate(() => window.ready);
  const fps = 30, times = mode === 'all' ? [...Array(450).keys()].map(i => i / fps) : mode.split(',').map(Number);
  const t0 = Date.now();
  for (let i = 0; i < times.length; i++) {
    await p.evaluate(t => window.frame(t), times[i]);
    await p.screenshot({ path: `${dir}/${String(i).padStart(4, '0')}.png` });
    if (i % 30 === 0) console.log(i, ((Date.now() - t0) / 1000).toFixed(1) + 's');
  }
  await b.close();
})();
