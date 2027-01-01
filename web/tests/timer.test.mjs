import { test } from 'node:test';
import assert from 'node:assert/strict';
import { project, tick, breaksToday, trim } from '../src/js/timer.js';
const M = 60_000, T = new Date(2026, 11, 28, 9).getTime();
const started = { type: 'Started', at: T };

test('starting counts down 20 minutes', () => {
  const s = project([started]);
  assert.equal(s.phase, 'working'); assert.equal(s.until, T + 20 * M);
  assert.equal(tick(s, T + 20 * M - 1), null);
});
test('at 20 minutes a 20 second break is called, then the next 20 minutes begin', () => {
  const call = tick(project([started]), T + 20 * M);
  assert.equal(call.type, 'BreakCalled');
  const away = project([started, call]);
  assert.equal(tick(away, call.at + 19_999), null);
  const end = tick(away, call.at + 20_000);
  assert.deepEqual(end, { type: 'BreakEnded', at: call.at + 20_000, full: true });
  assert.equal(project([started, call, end]).until, end.at + 20 * M);
});
test('a pause keeps the time that was left', () => {
  const p = [started, { type: 'Paused', at: T + 5 * M }];
  assert.equal(tick(project(p), T + 90 * M), null);
  assert.equal(project([...p, { type: 'Resumed', at: T + 60 * M }]).until, T + 75 * M);
});
test('waking the computer starts over instead of nagging', () => {
  assert.equal(tick(project([started]), T + 60 * M).type, 'StartedOver');
  assert.equal(tick(project([started]), T + 15 * M, T + 2 * M).type, 'StartedOver');
});
test('changing the rhythm starts a fresh countdown', () => {
  const s = project([started, { type: 'RhythmChanged', at: T + 5 * M, minutes: 30, seconds: 40 }]);
  assert.equal(s.until, T + 35 * M); assert.equal(s.seconds, 40);
});
test('only full breaks from today count', () => {
  const e = (at, full) => ({ type: 'BreakEnded', at, full });
  assert.equal(breaksToday([e(T - 24 * 60 * M, true), e(T, true), e(T + M, false)], T + 2 * M), 1);
});
test('trimming changes neither the state nor the count', () => {
  const ev = [{ type: 'RhythmChanged', at: T - 2 * 864e5, minutes: 25, seconds: 30 }];
  for (let i = 0; i < 400; i++) ev.push({ type: 'BreakEnded', at: T - (400 - i) * 6 * M, full: true });
  ev.push({ type: 'Paused', at: T + M });
  const t = trim(ev, T + 2 * M);
  assert.ok(t.length < ev.length);
  assert.deepEqual(project(t), project(ev));
  assert.equal(breaksToday(t, T + 2 * M), breaksToday(ev, T + 2 * M));
});
