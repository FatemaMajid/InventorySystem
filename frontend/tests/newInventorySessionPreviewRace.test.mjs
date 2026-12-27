import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import vm from 'node:vm';

const source = readFileSync(new URL('../src/modules/inventory/screens/NewInventorySession/NewInventorySession.jsx', import.meta.url), 'utf8');
const start = source.indexOf('  const handleBeforeFileChange = async (file) => {');
const end = source.indexOf('  const canSubmit =', start);
assert.ok(start >= 0 && end > start, 'Expected preview handlers in the screen');
const handlers = source.slice(start, end);

function deferred() {
  let resolve;
  let reject;
  const promise = new Promise((yes, no) => { resolve = yes; reject = no; });
  return { promise, resolve, reject };
}

function harness() {
  const state = { beforeFile: null, afterFile: null, beforePreview: null, afterPreview: null, previewingBefore: false, previewingAfter: false, error: '' };
  const requests = [];
  const sandbox = {
    beforeRequest: { current: 0 }, afterRequest: { current: 0 },
    t: { beforeInventory: 'Before', afterInventory: 'After', previewError: 'Preview error' },
    console: { error() {} },
    previewInventoryFile(file) { const pending = deferred(); requests.push({ file, ...pending }); return pending.promise; },
  };
  for (const key of Object.keys(state)) {
    const setter = `set${key[0].toUpperCase()}${key.slice(1)}`;
    sandbox[setter] = value => { state[key] = value; };
  }
  vm.runInNewContext(`${handlers}\nthis.before = handleBeforeFileChange; this.after = handleAfterFileChange;`, sandbox);
  return { state, requests, before: sandbox.before, after: sandbox.after };
}

test('late success cannot replace the newer before-file preview', async () => {
  const h = harness();
  const old = h.before({ name: 'old.xlsx' });
  const current = h.before({ name: 'current.xlsx' });
  h.requests[1].resolve({ isValid: true, marker: 'current' });
  await current;
  h.requests[0].resolve({ isValid: true, marker: 'old' });
  await old;
  assert.equal(h.state.beforeFile.name, 'current.xlsx');
  assert.equal(h.state.beforePreview.marker, 'current');
  assert.equal(h.state.previewingBefore, false);
});

test('late failure cannot clear a newer after-file selection', async () => {
  const h = harness();
  const old = h.after({ name: 'old.xlsx' });
  const current = h.after({ name: 'current.xlsx' });
  h.requests[1].resolve({ isValid: true, marker: 'current' });
  await current;
  h.requests[0].reject(new Error('old request failed'));
  await old;
  assert.equal(h.state.afterFile.name, 'current.xlsx');
  assert.equal(h.state.afterPreview.marker, 'current');
  assert.equal(h.state.error, '');
});

test('removing a file invalidates its pending preview', async () => {
  const h = harness();
  const pending = h.before({ name: 'removed.xlsx' });
  await h.before(null);
  assert.equal(h.state.previewingBefore, false);
  h.requests[0].resolve({ isValid: true, marker: 'removed' });
  await pending;
  assert.equal(h.state.beforeFile, null);
  assert.equal(h.state.beforePreview, null);
});
