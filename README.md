# Eye Gotchu

A small sunset that floats on your desktop. Every 20 minutes the sun reaches the sea, and it asks you to rest your eyes on something far away for 20 seconds. A sound calls you back.

<img src="docs/eyegotchu.png" width="320" alt="A round window during a break: a sun setting into the sea beside a lighthouse, the number 20 and the words Look far away.">

- Drag it anywhere. It stays on top and remembers its spot.
- Double-click to shrink it to a tiny see-through dot, and again to bring it back. During a break, double-click skips it.
- Right-click to pause, look away right now, change the times or the sound, or start it when you log in.
- Set quiet hours, and it leaves you alone at night.
- Pick the sea, the mountains, a plain one, or your own picture.
- No reminders while the screen is locked. You get a fresh 20 minutes when you come back.

What happens stays in a folder on your computer. It never goes online.

## Get it

**In your browser, on any computer:** https://apps.itsybit.se/eyegotchu/web/ (in Chrome or Edge, press Float it)

**Windows and Linux app:** https://apps.itsybit.se/eyegotchu/

Made on Ubuntu 24.04 with GNOME, and tried on Windows too. The Windows app isn't signed, so Windows warns the first time.

## Build it

You need the .NET 10 SDK. It's C# with [Avalonia](https://avaloniaui.net).

- Try it fast, with a minute lasting a second: `dotnet run --project src/EyeGotchu -- --fast`
- Test: `dotnet test` (`SHOTS=$PWD/shots dotnet test` also saves pictures)
- Install on Linux, no sudo: `./install.sh`, and `./install.sh --remove` to take it away
- Build the Windows zip, from Linux too: `./package-windows.sh`
- The browser version is in `web/`, plain JavaScript with no build step: `npm test` and `npm start` there

## How it works

What happened is a list of events in `events.jsonl`, and the widget is worked out from it (`src/EyeGotchu/Rhythm.cs`).
It's in `~/.local/share/EyeGotchu` (Windows: `%LOCALAPPDATA%\EyeGotchu`), next to your settings.

## License

MIT
