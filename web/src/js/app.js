import { project, tick, breaksToday, trim } from './timer.js';

const $ = id => document.getElementById(id);
const query = new URLSearchParams(location.search);
const minute = query.has('fast') ? 1000 : 60_000;
const KEY = query.has('fast') ? 'lookaway-fast-v1' : 'lookaway-v1';
const SOUND = 'lookaway-sound';

const store = {
  read(key, fallback) { try { return JSON.parse(localStorage.getItem(key)) ?? fallback; } catch { return fallback; } },
  write(key, value) { try { localStorage.setItem(key, JSON.stringify(value)); } catch { /* private window: works until closed */ } },
};
let events = store.read(KEY, []);
let state = project(events, minute);
let lastTick = Date.now();
let leader = !navigator.locks;   // with two tabs open, only one calls the breaks
let banner = null;
let floating = null;             // the small always-on-top window, when it's open

function record(event) {
  events = trim([...events, event], event.at);
  store.write(KEY, events);
  state = project(events, minute);
  if (event.type === 'BreakCalled') { chime([523, 392]); notify(); }
  if (event.type === 'BreakEnded') { if (event.full) chime([392, 523, 659]); banner?.close(); banner = null; }
  draw();
}

// ---- Sound: soft bells, so you know when to come back without watching the screen
let audio = null;
function wakeAudio() {
  audio ??= new AudioContext();
  if (audio.state !== 'running') audio.resume().then(draw, () => {});
}
function chime(notes) {
  if (!$('sound').checked || !audio) return;
  notes.forEach((hz, i) => {
    const t = audio.currentTime + 0.05 + i * 0.28;
    for (const [ratio, loud] of [[1, 0.22], [2.76, 0.05]]) {
      const osc = audio.createOscillator(), gain = audio.createGain();
      osc.frequency.value = hz * ratio;
      gain.gain.setValueAtTime(0, t);
      gain.gain.linearRampToValueAtTime(loud, t + 0.01);
      gain.gain.exponentialRampToValueAtTime(0.0001, t + 1.6);
      osc.connect(gain).connect(audio.destination);
      osc.start(t); osc.stop(t + 1.7);
    }
  });
}

function notify() {
  if (!('Notification' in window) || Notification.permission !== 'granted') return;
  try {
    banner = new Notification('Eye Gotchu', {
      body: `Find something far off and rest your eyes on it for ${state.seconds} seconds.`,
      icon: 'icon.svg', tag: 'eyegotchu', silent: $('sound').checked && audio?.state === 'running',
    });
    banner.onclick = () => { window.focus(); banner?.close(); };
  } catch { /* phones refuse page notifications */ }
}

// ---- Drawing: the sun sinks from high to the waterline over the countdown
const SKY = [
  { hi: [92, 178, 208], lo: [251, 233, 190], sun: [255, 214, 98], sea: [63, 143, 156], far: [95, 157, 154] },
  { hi: [104, 150, 190], lo: [255, 196, 118], sun: [255, 164, 62], sea: [52, 116, 134], far: [84, 125, 134] },
  { hi: [58, 62, 116], lo: [250, 122, 88], sun: [244, 78, 52], sea: [40, 72, 102], far: [62, 74, 108] },
];
function drawView(p) {
  const bodies = [document.body, ...(floating ? [floating.document.body] : [])];
  for (const b of bodies) {
    // The picture is cropped from the top to fit, so the sun starts just inside what's visible.
    const { width, height } = b.querySelector('.view').getBoundingClientRect();
    const top = height ? 600 - height / Math.max(width / 1200, height / 600) : 0;
    const start = Math.min(top + 85, 400);
    b.querySelector('#sun').setAttribute('cy', start + p * (460 - start));
  }
  const at = Math.min(p, 0.9999) * 2, i = Math.floor(at), f = at - i;
  for (const k in SKY[0]) {
    const colour = `rgb(${SKY[i][k].map((v, n) => Math.round(v + (SKY[i + 1][k][n] - v) * f))})`;
    for (const b of bodies) b.style.setProperty(`--${k}`, colour);
  }
}
function draw() {
  const now = Date.now(), { phase } = state;
  const full = state.minutes * minute;
  const left = phase === 'idle' ? full : phase === 'paused' ? state.left : Math.max(0, state.until - now);
  const secs = Math.ceil(left / 1000 * (phase === 'away' ? 1 : 60_000 / minute));
  const clock = phase === 'away' ? `${secs}` : `${Math.floor(secs / 60)}:${String(secs % 60).padStart(2, '0')}`;
  const text = (id, value) => { if ($(id).textContent !== value) $(id).textContent = value; };

  document.body.dataset.phase = phase;
  text('time', clock);
  text('say', { idle: 'Your eyes could use a horizon.', working: 'When the sun meets the sea, look away.',
    paused: 'Paused. The sun waits for you.', away: 'Look at something far away, 6 metres or more.' }[phase]);
  text('main', { idle: 'Start', working: 'Pause', paused: 'Resume', away: 'Skip' }[phase]);
  $('now').hidden = phase === 'away';
  document.title = { idle: 'Eye Gotchu', working: `${Math.ceil(secs / 60)} min · Eye Gotchu`,
    paused: 'Paused · Eye Gotchu', away: 'Look away now!' }[phase];
  drawView(phase === 'away' ? 1 : 1 - left / full);
  if (floating) {
    const d = floating.document, say = { idle: 'Click to start', working: 'min', paused: 'paused', away: 'Look far away' }[phase];
    d.body.dataset.phase = phase;
    const big = phase === 'away' ? clock : `${Math.ceil(secs / 60)}`;
    if (d.getElementById('time').textContent !== big) d.getElementById('time').textContent = big;
    if (d.getElementById('say').textContent !== say) d.getElementById('say').textContent = say;
  }
  $('float').hidden = !('documentPictureInPicture' in window) || !!floating;

  $('minutes').value = state.minutes; $('seconds').value = state.seconds;
  const n = breaksToday(events, now);
  const blocked = 'Notification' in window && Notification.permission === 'denied';
  text('note', phase === 'away' ? ($('sound').checked && audio?.state === 'running' ? 'A sound will call you back.' : '')
    : phase !== 'idle' && $('sound').checked && audio?.state !== 'running' ? 'Click anywhere to turn the sound back on.'
    : phase !== 'idle' && blocked ? 'Notifications are blocked for this page, so only the sound will tell you.'
    : n ? `${n} ${n === 1 ? 'break' : 'breaks'} today` : 'Keep this tab open. It works from the background.');
  const log = document.querySelector('#log pre');
  if (log) log.textContent = events.slice(-60).reverse().map(({ type, at, ...rest }) =>
    `${new Date(at).toLocaleTimeString('sv-SE')} ${type} ${Object.keys(rest).length ? JSON.stringify(rest) : ''}`).join('\n');
}

// ---- What you can do
$('main').onclick = () => {
  const at = Date.now();
  if (state.phase === 'idle' && 'Notification' in window && Notification.permission === 'default') Notification.requestPermission().then(draw);
  record({ idle: { type: 'Started', at }, working: { type: 'Paused', at }, paused: { type: 'Resumed', at },
    away: { type: 'BreakEnded', at, full: false } }[state.phase]);
};
// Chrome and Edge can lift a piece of a page into a small window that stays on top.
$('float').onclick = async () => {
  try { floating = await documentPictureInPicture.requestWindow({ width: 240, height: 240 }); } catch { return; }
  const d = floating.document;
  const css = Object.assign(d.createElement('link'), { rel: 'stylesheet', href: document.querySelector('link[rel=stylesheet]').href });
  d.head.append(css);
  d.title = 'Eye Gotchu';
  d.body.className = 'float';
  d.body.append(document.querySelector('.view').cloneNode(true));
  d.body.insertAdjacentHTML('beforeend', '<main><p id="time" role="timer" aria-live="off"></p><p id="say" role="status"></p></main>');
  d.body.title = 'Click to start, pause or skip a break';
  d.body.onclick = () => $('main').click();
  floating.addEventListener('pagehide', () => { floating = null; draw(); });
  draw();
};
$('now').onclick = () => record({ type: 'BreakCalled', at: Date.now() });
$('rhythm').onsubmit = e => e.preventDefault();
$('minutes').onchange = $('seconds').onchange = () =>
  record({ type: 'RhythmChanged', at: Date.now(), minutes: +$('minutes').value, seconds: +$('seconds').value });
$('sound').checked = store.read(SOUND, true);
$('sound').onchange = () => { store.write(SOUND, $('sound').checked); draw(); };
addEventListener('pointerdown', wakeAudio);
addEventListener('keydown', wakeAudio);
addEventListener('storage', e => {
  if (e.key === KEY) { events = store.read(KEY, []); state = project(events, minute); draw(); }
});

if (query.has('debug')) document.body.insertAdjacentHTML('beforeend', '<details id="log"><summary>log</summary><pre></pre></details>');
navigator.locks?.request(KEY, () => { leader = true; return new Promise(() => {}); });
new Worker('js/worker.js').onmessage = () => {
  const now = Date.now();
  const event = leader && tick(state, now, lastTick);
  lastTick = now;
  if (event) record(event); else draw();
};
draw();
