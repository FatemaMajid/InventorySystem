import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
const source = fs.readFileSync(new URL('../src/modules/inventory/screens/ItemAnalysis/hooks/useSnapshot.js', import.meta.url), 'utf8');
// Isolated hook simulation: validates state transitions, not React DOM integration.
const transformed = source
  .replace(/^import .*;\s*$/gm, '')
  .replace('export default function useSnapshot', 'function useSnapshot');
assert.notEqual(transformed, source, 'Hook source was not transformed');
function deferred() { let resolve, reject; const promise = new Promise((a,b) => {resolve=a; reject=b;}); return {promise,resolve,reject}; }
function harness() {
  let states=[], refs=[], effects=[], cursor=0, active=[];
  let jobs=[], reads=[], pending=[];
  const setState = (index, next) => {states[index] = typeof next === 'function' ? next(states[index]) : next;};
  const react = {
    useState(init) { const i=cursor++; if (!(i in states)) states[i]=init; return [states[i], value=>setState(i,value)]; },
    useRef(init) {const i=cursor++; if (!(i in refs)) refs[i]={current:init}; return refs[i];},
    useEffect(fn,deps) {const i=cursor++; const old=effects[i]; if (!old || deps.some((v,j)=>!Object.is(v,old.deps[j]))) {if(active[i]) active[i](); active[i]=fn(); effects[i]={deps};}}
  };
  const sandbox={...react, Map, Promise, setTimeout(fn) {const task={fn,cancelled:false};jobs.push(task);return task;}, clearTimeout(task){task.cancelled=true;}, readScope(year,type){const d=deferred();reads.push({year,type,...d});return d.promise;}, typeIds(type){return type.split(',').map(Number);}, mergeScopes(data){return {items:data.flatMap(d=>d.items)};}};
  vm.runInNewContext(transformed+'\nthis.hook = useSnapshot;',sandbox);
  function render(year,type){cursor=0;return sandbox.hook(year,type);}
  function flushTimers(){const tasks=jobs; jobs=[];for(const t of tasks)if(!t.cancelled)t.fn();}
  async function settle(){for(let i=0;i<5;i++)await Promise.resolve();}
  return {render,flushTimers,settle,reads};
}
(async()=>{
 let h=harness();let a=h.render(2026,'1');assert.equal(a.snapshot,null);h.flushTimers();assert.equal(h.reads.length,1);
 h.reads[0].resolve({items:['old']});await h.settle();a=h.render(2026,'1');assert.deepEqual(Array.from(a.snapshot.data.items),['old']);
 a.reload();a=h.render(2026,'1');assert.equal(a.snapshot,null,'Refresh must hide old data');h.flushTimers();assert.equal(h.reads.length,2);
 h.reads[1].resolve({items:['new']});await h.settle();a=h.render(2026,'1');assert.deepEqual(Array.from(a.snapshot.data.items),['new']);console.log('PASS: refresh invalidates stale snapshot');
 h=harness();h.render(2026,'1');h.flushTimers();h.render(2026,'2');h.flushTimers();assert.equal(h.reads.length,2);
 h.reads[1].resolve({items:['current']});await h.settle();let b=h.render(2026,'2');assert.ok(b.snapshot, 'Current scope response must produce a snapshot');assert.deepEqual(Array.from(b.snapshot.data.items),['current']);
 h.reads[0].resolve({items:['obsolete']});await h.settle();b=h.render(2026,'2');assert.ok(b.snapshot, 'Stale response must not clear the current snapshot');assert.deepEqual(Array.from(b.snapshot.data.items),['current']);console.log('PASS: stale scope response ignored');
 h=harness();h.render(2026,'1');h.flushTimers();h.reads[0].reject(new Error('network'));await h.settle();b=h.render(2026,'1');assert.equal(b.snapshot.error,true);b.reload();b=h.render(2026,'1');assert.equal(b.snapshot,null);h.flushTimers();h.reads[1].resolve({items:['recovered']});await h.settle();b=h.render(2026,'1');assert.deepEqual(Array.from(b.snapshot.data.items),['recovered']);console.log('PASS: failure and retry');
 h=harness();h.render(2026,'1,2');h.flushTimers();assert.equal(h.reads.length,2);h.reads[0].resolve({items:[1]});h.reads[1].resolve({items:[2]});await h.settle();b=h.render(2026,'1,2');assert.deepEqual(Array.from(b.snapshot.data.items),[1,2]);console.log('PASS: multi-scope merge');
 // CASE A: rapid changes inside debounce window: only latest request should start.
 h=harness();h.render(2026,'1');h.render(2026,'2');h.render(2026,'1,2');h.flushTimers();
 assert.deepEqual(h.reads.map(r=>r.type),[1,2],'Only final selection should start network requests');
 h.reads[0].resolve({items:['a']});h.reads[1].resolve({items:['b']});await h.settle();
 b=h.render(2026,'1,2');assert.ok(b.snapshot,'Final selection must resolve');
 assert.deepEqual(Array.from(b.snapshot.data.items),['a','b']);console.log('PASS: rapid changes within debounce');
 // CASE B: A -> B -> A with pending A; previous A must not override the final A.
 h=harness();h.render(2026,'1');h.flushTimers();h.render(2026,'2');h.flushTimers();
 h.render(2026,'1');h.flushTimers();assert.equal(h.reads.length,2,'Expected pending request reuse for A');
 h.reads[1].resolve({items:['b']});await h.settle();b=h.render(2026,'1');assert.equal(b.snapshot,null,'B response must not appear under A');
 h.reads[0].resolve({items:['a']});await h.settle();b=h.render(2026,'1');assert.ok(b.snapshot,'Final A must resolve');
 assert.deepEqual(Array.from(b.snapshot.data.items),['a']);console.log('PASS: A-B-A pending request');
 // CASE C: year and inventory type change simultaneously.
 h=harness();h.render(2025,'1');h.flushTimers();h.render(2026,'2');h.flushTimers();
 h.reads[1].resolve({items:['new']});await h.settle();b=h.render(2026,'2');assert.ok(b.snapshot);
 h.reads[0].resolve({items:['old']});await h.settle();b=h.render(2026,'2');
 assert.ok(b.snapshot,'Old year must not clear new year');assert.deepEqual(Array.from(b.snapshot.data.items),['new']);
 console.log('PASS: year and type simultaneous change');
 // CASE D: one of two scopes fails; combined result must report failure, not partial data.
 h=harness();h.render(2026,'1,2');h.flushTimers();h.reads[0].resolve({items:['ok']});
 h.reads[1].reject(new Error('scope failed'));await h.settle();b=h.render(2026,'1,2');
 assert.ok(b.snapshot,'Failure must produce an explicit result');assert.equal(b.snapshot.error,true);
 assert.equal(b.snapshot.data,undefined,'Partial data must not be reported as complete');
 console.log('PASS: partial multi-scope failure');
})().catch(e=>{console.error(e);process.exitCode=1;});
