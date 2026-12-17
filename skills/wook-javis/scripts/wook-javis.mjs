import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { statSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const example = fileURLToPath(new URL('../examples/calculator.wook.json', import.meta.url));

function localPath(path) {
  // Reject UNC paths, device paths and alternate data streams before touching the filesystem.
  return /^[a-z]:[\\/][^:]*$/i.test(path);
}

function findApp() {
  if (process.platform !== 'win32') return null;
  // Preserve explicit overrides, existing installs and the model cache across the rename.
  const { WOOK_JAVIS_EXE: override, LOCALAPPDATA: root } = process.env;
  const paths = override !== undefined ? [override] : root ? [
    join(root, 'wJavis', 'wJavis.exe'),
    join(root, 'WookJavis', 'wJavis.exe'),
    join(root, 'WookJavis', 'WookJavis.exe')
  ] : [];
  return paths.find(path => localPath(path) && ['wjavis.exe', 'wookjavis.exe'].includes(basename(path).toLowerCase())
    && statSync(path, { throwIfNoEntry: false })?.isFile()) ?? null;
}

async function main(args) {
  const [command, file] = args;
  const app = findApp();
  if (command === 'doctor' && args.length === 1) {
    return { platform: process.platform, appFound: !!app, mode: app ? 'local-preview' : 'request-file' };
  }
  const demo = command === 'demo' && args.length === 1;
  if (!demo && !(command === 'preview' && file && args.length === 2))
    throw new Error('Usage: node wook-javis.mjs doctor | demo | preview <file.wook.json>');
  if (!app) throw new Error('Open the .wook.json file in wJavis on Windows, or set WOOK_JAVIS_EXE to its installed path.');
  const path = demo ? example : resolve(file);
  if (!localPath(path) || !path.toLowerCase().endsWith('.wook.json'))
    throw new Error('Choose a local .wook.json file.');
  const info = statSync(path, { throwIfNoEntry: false });
  if (!info?.isFile() || info.size > 8192) throw new Error('Choose a request file of at most 8192 bytes.');

  // Only the Windows app parses the request, resolves the target and offers approval.
  const env = { ...process.env };
  for (const name of Object.keys(env))
    if (['OPENAI_API_KEY', 'ANTHROPIC_API_KEY', 'WOOK_API_KEY'].includes(name.toUpperCase())) delete env[name];
  const child = spawn(app, ['--request', path], {
    cwd: dirname(app), shell: false, detached: true, stdio: 'ignore', env
  });
  await once(child, 'spawn');
  child.unref();
  return { status: 'launched', pid: child.pid, message: 'Check wJavis for the preview or an error.' };
}

try {
  console.log(JSON.stringify(await main(process.argv.slice(2))));
} catch (error) {
  console.error(JSON.stringify({ error: error.message }));
  process.exitCode = 1;
}
