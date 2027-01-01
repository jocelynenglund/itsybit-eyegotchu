// Page timers slow to one a minute in a hidden tab; a worker's don't.
setInterval(() => postMessage(0), 500);
