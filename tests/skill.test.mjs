import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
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
