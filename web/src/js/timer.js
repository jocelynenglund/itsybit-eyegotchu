// The rules, with no browser in them: events in, state out.
export const LATE = 60_000;       // a break this overdue means the computer slept
export const GAP = 5 * 60_000;    // so does this long without a tick

export function project(events, minute = 60_000) {
  let s = { phase: 'idle', minutes: 20, seconds: 20, since: 0, until: 0, left: 0 };
  const work = at => ({ ...s, phase: 'working', since: at, until: at + s.minutes * minute });
  for (const e of events) {
    if (e.type === 'RhythmChanged') {
      s = { ...s, minutes: e.minutes, seconds: e.seconds };
      if (s.phase === 'working') s = work(e.at);
      if (s.phase === 'paused') s = { ...s, left: s.minutes * minute };
    } else if (['Started', 'StartedOver', 'BreakEnded'].includes(e.type)) s = work(e.at);
    else if (e.type === 'BreakCalled') s = { ...s, phase: 'away', since: e.at, until: e.at + s.seconds * 1000 };
    else if (e.type === 'Paused') s = { ...s, phase: 'paused', left: Math.max(0, s.until - e.at) };
    else if (e.type === 'Resumed') s = { ...s, phase: 'working', until: e.at + s.left, since: e.at + s.left - s.minutes * minute };
  }
  return s;
}

// What the passing of time causes, if anything.
export function tick(s, now, lastTick = now) {
  if (s.phase === 'away' && now >= s.until) return { type: 'BreakEnded', at: now, full: true };
  if (s.phase !== 'working') return null;
  if (now - lastTick > GAP || now - s.until > LATE) return { type: 'StartedOver', at: now };
  return now >= s.until ? { type: 'BreakCalled', at: now } : null;
}

export function breaksToday(events, now) {
  const day = new Date(now).toDateString();
  return events.filter(e => e.type === 'BreakEnded' && e.full && new Date(e.at).toDateString() === day).length;
}

// Drop old days, but keep the rhythm and whatever is needed to know where we are.
export function trim(events, now) {
  if (events.length < 300) return events;
  const s = project(events);
  const day = new Date(now).toDateString();
  const kept = events.filter(e => e.type === 'BreakEnded' && new Date(e.at).toDateString() === day);
  const last = events.findLastIndex(e => ['Started', 'StartedOver', 'BreakEnded'].includes(e.type));
  const tail = last < 0 ? events : events.slice(last);
  return [{ type: 'RhythmChanged', at: tail[0].at, minutes: s.minutes, seconds: s.seconds },
    ...kept.filter(e => !tail.includes(e)), ...tail];
}
