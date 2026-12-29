// The art studio: opens an art page in Edge, waits until it says it is ready, and saves every picture the page hands back.
// node studio.mjs page.html      The page sets window.result = Promise of { "file name": canvas }
import { spawn } from 'node:child_process'; import { mkdtempSync, rmSync, existsSync, readFileSync, writeFileSync, mkdirSync } from 'node:fs'; import { tmpdir } from 'node:os'; import path from 'node:path'; import { pathToFileURL } from 'node:url';
const edge = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Google/Chrome/Application/chrome.exe'].find(existsSync), sleep = ms => new Promise(r => setTimeout(r, ms));
const prof = mkdtempSync(path.join(tmpdir(), 'kz-')), kid = spawn(edge, ['--headless=new', '--no-first-run', '--allow-file-access-from-files', '--remote-debugging-port=0', '--user-data-dir=' + prof, 'about:blank'], { stdio: 'ignore' }); let bad = 0;
try {
  const pf = path.join(prof, 'DevToolsActivePort'); for (let i = 0; i < 100 && !existsSync(pf); i++) await sleep(100); await sleep(200); const port = readFileSync(pf, 'utf8').split('\n')[0];
  const page = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(t => t.type === 'page'), ws = new WebSocket(page.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r); let id = 0; const wait = new Map();
  ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id) { wait.get(d.id)(d); wait.delete(d.id); } }; const send = (method, params = {}) => new Promise(r => { wait.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
  const js = async e => { const r = (await send('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true })).result; if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text); return r.result.value; };
  await send('Page.enable'); await send('Page.navigate', { url: pathToFileURL(path.resolve(process.argv[2])).href + (process.argv[3] ? '#' + process.argv[3] : '') }); await sleep(500); for (let i = 0; i < 100 && await js('document.readyState') !== 'complete'; i++) await sleep(100);
  const names = await js('(async()=>{window.R=await window.result;return Object.keys(R)})()');
  for (const n of names) { const u = await js(`R[${JSON.stringify(n)}].toDataURL('image/${n.endsWith('.jpg') ? 'jpeg' : 'png'}',.9)`); mkdirSync(path.dirname(path.resolve(n)), { recursive: true }); writeFileSync(n, Buffer.from(u.split(',')[1], 'base64')); console.log('saved', n); }
} catch (e) { bad = 1; console.error(e.message); } finally { kid.kill(); await sleep(400); try { rmSync(prof, { recursive: true, force: true }); } catch { } process.exit(bad); }
