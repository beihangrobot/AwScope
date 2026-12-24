// Drives the published AwScope WebAssembly build in an isolated headless Chrome via CDP.
// Prerequisite: a static server is serving artifacts/wasm-awscope/wwwroot at AWSCOPE_URL's origin.
//
//   node tools/web-cdp-shoot.mjs                  # default http://127.0.0.1:5187/?renderer=software
//   AWSCOPE_URL=http://127.0.0.1:5187/?renderer=software node tools/web-cdp-shoot.mjs
//
// Exits after writing docs/screenshots/web-*.png and closing its own Chrome/profile.
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';

const chrome = process.env.CHROME_PATH || 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';
const url = process.env.AWSCOPE_URL || 'http://127.0.0.1:5187/?renderer=software&v=cdp';
const outDir = path.resolve('docs/screenshots');
const port = Number(process.env.CDP_PORT || 9333);
const profile = mkdtempSync(path.join(tmpdir(), 'awscope-cdp-'));
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

mkdirSync(outDir, { recursive: true });

const child = spawn(chrome, [
  '--headless=new', '--no-first-run', '--no-default-browser-check', '--hide-scrollbars',
  '--window-size=1440,900', '--force-device-scale-factor=1',
  `--remote-debugging-port=${port}`, '--remote-allow-origins=*',
  `--user-data-dir=${profile}`, 'about:blank',
], { stdio: 'ignore', windowsHide: true });

let ws;
let nextId = 1;
const pending = new Map();

function send(method, params = {}) {
  return new Promise((resolve, reject) => {
    const id = nextId++;
    pending.set(id, { resolve, reject });
    ws.send(JSON.stringify({ id, method, params }));
  });
}

async function waitForPageTarget(timeoutMs = 20000) {
  const started = Date.now();
  while (Date.now() - started < timeoutMs) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
      const page = list.find((t) => t.type === 'page' && t.webSocketDebuggerUrl);
      if (page) return page;
    } catch { /* endpoint not ready yet */ }
    await sleep(200);
  }
  throw new Error('Timed out waiting for headless Chrome CDP endpoint');
}

async function evaluate(expression) {
  const result = await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true });
  if (result.exceptionDetails) throw new Error(result.exceptionDetails.text || 'Runtime.evaluate failed');
  return result.result?.value;
}

async function waitForApp() {
  const started = Date.now();
  while (Date.now() - started < 45000) {
    try {
      const ready = await evaluate(`document.readyState === 'complete' && !!document.querySelector('canvas') && document.querySelector('canvas').width > 100`);
      if (ready) { await sleep(6500); return; }
    } catch { /* navigation in progress */ }
    await sleep(250);
  }
  throw new Error('Timed out waiting for the AwScope canvas');
}

async function shot(name) {
  const result = await send('Page.captureScreenshot', { format: 'png', fromSurface: true });
  const file = path.join(outDir, name);
  writeFileSync(file, Buffer.from(result.data, 'base64'));
  console.log(`CAPTURED ${name}`);
}

async function click(x, y, pauseMs = 1100) {
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x, y, button: 'none' });
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x, y, button: 'left', clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x, y, button: 'left', clickCount: 1 });
  await sleep(pauseMs);
}

try {
  const target = await waitForPageTarget();
  ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = () => reject(new Error('CDP WebSocket failed')); });
  ws.onmessage = (ev) => {
    const msg = JSON.parse(ev.data);
    if (!msg.id || !pending.has(msg.id)) return;
    const { resolve, reject } = pending.get(msg.id);
    pending.delete(msg.id);
    if (msg.error) reject(new Error(`${msg.error.message} (${msg.error.code})`));
    else resolve(msg.result);
  };

  await send('Page.enable');
  await send('Runtime.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 1440, height: 900, deviceScaleFactor: 1, mobile: false });
  await send('Page.navigate', { url });
  await waitForApp();

  // Web layout has no desktop title bar: nav item centers are ~176 / 246 / 316 / 386.
  await shot('web-01-scope.png');
  // Live-view segmented switch (relative to the 1440×900 web canvas): 波形 / FFT / 眼图.
  await click(1122, 383, 1300); // FFT
  await shot('web-07-scope-fft.png');
  // Once FFT is active the shorter badge ("FFT" vs "STREAMING") right-aligns the whole action
  // group ~32px further right, so the eye tab is now around x=1202 (not 1170).
  await click(1202, 383, 1300); // eye
  await shot('web-08-scope-eye.png');
  await click(1106, 383, 600); // back to waveform (still in the shifted EYE layout)
  await click(130, 246);
  await shot('web-02-analysis.png');
  await click(130, 316);
  await shot('web-03-history.png');
  await click(130, 386);
  await shot('web-04-settings.png');
  await click(130, 176);
  await click(1288, 37, 500); // System -> Light
  await click(1288, 37, 900); // Light -> Dark
  await shot('web-05-scope-dark.png');
  console.log('DONE');
} catch (error) {
  console.error('WEB CAPTURE FAILED:', error.message);
  process.exitCode = 1;
} finally {
  try { if (ws && ws.readyState === WebSocket.OPEN) { await send('Browser.close').catch(() => {}); ws.close(); } } catch { /* ignore */ }
  await sleep(800);
  if (!child.killed) child.kill();
  try { rmSync(profile, { recursive: true, force: true }); } catch { /* ignore */ }
}
