# Keyclicker

A simple auto keyclicker for Linux. It repeatedly presses a key of your choice,
with configurable hold time and delay between clicks.

Uses `xdotool`, so it works on X11 and on Wayland sessions through XWayland.

## Requirements

```sh
sudo dnf install xdotool        # Fedora/Bazzite
sudo apt install xdotool        # Debian/Ubuntu
```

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
