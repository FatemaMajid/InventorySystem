import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import vm from 'node:vm';

const source = readFileSync(new URL('../src/modules/inventory/components/NewSession/InventoryFileUpload/InventoryFileUpload.jsx', import.meta.url), 'utf8');
const maxSize = source.match(/^const MAX_FILE_SIZE = .*;$/m)?.[0];
const start = source.indexOf('  const handleFile = (selectedFile) => {');
const end = source.indexOf('  const handleInputChange =', start);
assert.ok(maxSize && start >= 0 && end > start, 'Expected upload validation in the component');

function harness() {
  const changes = [];
  const errors = [];
  const sandbox = {
    t: { invalidExcelFile: 'Invalid Excel file', fileTooLarge: 'File too large' },
    setError(message) { errors.push(message); },
    onFileChange(file) { changes.push(file); },
  };
  vm.runInNewContext(`${maxSize}\n${source.slice(start, end)}\nthis.handleFile = handleFile;`, sandbox);
  return { handleFile: sandbox.handleFile, changes, errors };
}

test('invalid replacement clears the previous file and shows the format error', () => {
  const h = harness();
  const previous = { name: 'previous.xlsx', size: 1 };
  h.handleFile(previous);
  h.handleFile({ name: 'replacement.xlsm', size: 1 });
  assert.equal(h.changes[0], previous);
  assert.equal(h.changes[1], null);
  assert.equal(h.errors.at(-1), 'Invalid Excel file');
});

test('files larger than 20 MiB clear the previous file', () => {
  const h = harness();
  h.handleFile({ name: 'previous.xlsx', size: 1 });
  h.handleFile({ name: 'large.xlsx', size: 20 * 1024 * 1024 + 1 });
  assert.equal(h.changes.at(-1), null);
  assert.equal(h.errors.at(-1), 'File too large');
});

test('exactly 20 MiB remains valid', () => {
  const h = harness();
  const file = { name: 'valid.XLSX', size: 20 * 1024 * 1024 };
  h.handleFile(file);
  assert.equal(h.changes.at(-1), file);
  assert.equal(h.errors.at(-1), '');
});
