# Keyclicker

A simple auto keyclicker for Linux. It repeatedly presses a key of your choice,
with configurable hold time and delay between clicks.

Uses `xdotool`, so it works on X11 and on Wayland sessions through XWayland.

## Requirements

```sh
sudo dnf install xdotool        # Fedora/Bazzite
sudo apt install xdotool        # Debian/Ubuntu
```

## Graphical UI (KeyClicker.UI)

There is an optional desktop UI built with [Avalonia UI](https://avaloniaui.net/)
(.NET, cross-platform). It wraps `keyclicker.sh` — the script itself is unchanged.

Requirements: a .NET 10 SDK or newer (`sudo dnf install dotnet-sdk-10.0` on Fedora,
Homebrew `dotnet` 11 works too) plus `xdotool` as above. The app targets .NET 10
but rolls forward to any newer installed runtime, so running it on a machine with
only the .NET 11 runtime is fine.

```sh
./run-ui.sh                                 # recommended launcher (see below)
dotnet run --project KeyClicker.UI          # run from source
# or build a standalone binary:
dotnet publish KeyClicker.UI -c Release -o publish
dotnet publish/KeyClicker.UI
```

> **See-through window on NVIDIA + Wayland?** If the window shows only its border
> with a transparent center, the GPU/GL presentation path is failing silently.
> Use `./run-ui.sh` — it sets `LIBGL_ALWAYS_SOFTWARE=1` (software rendering), or
> run manually with `LIBGL_ALWAYS_SOFTWARE=1 dotnet run --project KeyClicker.UI`.
> Set `KEYCLICKER_UI_SOFTWARE_GL=0` to let `run-ui.sh` use the normal GPU path.

The window lets you pick a key (or type any xdotool keysym), set hold time,
interval and click count, and Start/Stop with one click. It shows a live click
counter, rate and elapsed time, plus a log of the script's output. Stopping from
the UI uses the script's `--stop` mechanism, so the key is always released.

The UI locates `keyclicker.sh` by searching upwards from its own location, so
run it from anywhere in the repo. Override with the `KEYCLICKER_SCRIPT` env var.

## Usage

```sh
./keyclicker.sh <key> [hold_ms] [interval_ms] [count]
```

| Argument     | Meaning                          | Default            |
|--------------|----------------------------------|--------------------|
| `key`        | key to click (xdotool keysym)    | prompted if omitted |
| `hold_ms`    | how long each click holds the key, in ms | `50` |
| `interval_ms`| time between clicks, in ms       | `100`              |
| `count`      | number of clicks, `0` = forever  | `0` (forever)      |

Run with no arguments to get interactive prompts for all four values.

Flags (can be mixed with positional arguments):

```sh
./keyclicker.sh --key a --hold 50 --interval 100 --count 0
./keyclicker.sh --help
./keyclicker.sh --stop      # halt a running instance
```

## Examples

```sh
./keyclicker.sh a 50 100          # click "a" forever: 50 ms hold, 100 ms gap
./keyclicker.sh space 80 200 20   # click space 20 times
./keyclicker.sh F5 100 1000       # press F5 once per second
./keyclicker.sh Return 30 60 500  # send Enter 500 times
```

Key names are xdotool keysyms: `a`, `b`, ..., `space`, `Return`, `Tab`,
`Escape`, `BackSpace`, `F1`–`F12`, `Up`, `Down`, `Left`, `Right`, `ctrl`,
`shift`, `alt`, etc. Single keys only, not combos like `ctrl+c`.

## Stopping

- **Ctrl+C** in the terminal where it runs
- `./keyclicker.sh --stop` from any other terminal (halts within one click)
- `pkill -f keyclicker.sh`

There is a 3-second countdown before the first click so you can focus the
target window. Stopping always releases the key, so it can't get stuck down.

## Notes

- On a pure Wayland session without XWayland (or for apps that ignore XTEST
  input), use `ydotool`/`ydotoold` instead — this script targets XWayland.
- The stop-file used by `--stop` is `/tmp/keyclicker.stop`
  (override with the `KEYCLICKER_STOP_FILE` env var).
