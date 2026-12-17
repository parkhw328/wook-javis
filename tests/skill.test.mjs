import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const skill = new URL('../skills/wook-javis/', import.meta.url);
const helper = fileURLToPath(new URL('scripts/wook-javis.mjs', skill));

function run(...args) {
  // Even on a machine with the desktop app installed, none of these cases should launch it.
  const env = { ...process.env, WOOK_JAVIS_EXE: process.execPath, OPENAI_API_KEY: 'private-test-value' };
  return spawnSync(process.execPath, [helper, ...args], { env, encoding: 'utf8', timeout: 10000 });
}

test('doctor works without a desktop and reveals no key or executable path', () => {
  const { status, stdout } = run('doctor');
  assert.equal(status, 0);
  assert.deepEqual(JSON.parse(stdout), { platform: process.platform, appFound: false, mode: 'request-file' });
});

test('only the named app can be started and no approval flag is supported', () => {
  for (const args of [['demo'], ['preview', 'demo.wook.json'], ['preview', 'demo.wook.json', '--approve'], ['execute']]) {
    const result = run(...args);
    assert.equal(result.status, 1);
    assert.equal(result.stdout, '');
    assert.ok(JSON.parse(result.stderr).error);
  }
});

test('packaged sample is a single Korean calculator request', () => {
  const sample = readFileSync(new URL('examples/calculator.wook.json', skill), 'utf8');
  assert.deepEqual(JSON.parse(sample), { version: 1, window: '계산기', action: 'press', target: '7' });
});

test('wJavis has self-contained agent icons and a stable skill id', () => {
  const meta = readFileSync(new URL('agents/openai.yaml', skill), 'utf8');
  assert.match(meta, /display_name: "wJavis"/);
  assert.match(meta, /default_prompt: "\$wook-javis /);
  for (const [kind, size] of [['small', 64], ['large', 256]]) {
    const path = meta.match(new RegExp(`icon_${kind}: "(\\./assets/[^"]+)"`))?.[1];
    assert.ok(path);
    const png = readFileSync(new URL(path, skill));
    assert.equal(png.readUInt32BE(16), size);
    assert.equal(png.readUInt32BE(20), size);
  }
});

test('doctor recognizes both Windows app names and respects explicit paths', { skip: process.platform !== 'win32' }, () => {
  const root = mkdtempSync(join(tmpdir(), 'wjavis-'));
  try {
    for (const name of ['wJavis.exe', 'WookJavis.exe', 'other.exe']) {
      const path = join(root, name);
      writeFileSync(path, '');
      const env = { ...process.env, WOOK_JAVIS_EXE: path };
      const result = spawnSync(process.execPath, [helper, 'doctor'], { env, encoding: 'utf8', timeout: 10000 });
      assert.equal(result.status, 0);
      assert.equal(JSON.parse(result.stdout).appFound, name !== 'other.exe');
    }
  } finally {
    rmSync(root, { recursive: true });
  }
});
