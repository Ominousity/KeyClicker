#!/usr/bin/env bash
# keyclicker.sh - simple auto keyclicker for Linux (X11 / XWayland via xdotool)
#
# Usage:
#   ./keyclicker.sh <key> [hold_ms] [interval_ms] [count]
#   ./keyclicker.sh            (interactive prompts)
#
# Examples:
#   ./keyclicker.sh a 50 100        # click "a", hold 50ms, 100ms between clicks, forever
#   ./keyclicker.sh space 80 200 20 # click space 20 times
#   ./keyclicker.sh F5 100 1000     # press F5 every second
#
# Key names are xdotool keysyms: a, b, space, Return, Tab, Escape, F1-F12,
# ctrl, shift, alt, Up, Down, Left, Right, ...
# Stop with Ctrl+C in its terminal, or from anywhere: ./keyclicker.sh --stop

set -euo pipefail

usage() {
    sed -n '2,16p' "$0" | sed 's/^# \{0,1\}//'
    exit "${1:-0}"
}

die() { echo "Error: $*" >&2; exit 1; }

to_sec() { awk -v ms="$1" 'BEGIN { printf "%.4f", ms / 1000 }'; }

# sleep that can be interrupted immediately by a trapped signal
do_sleep() { sleep "$1" & wait $!; }

is_number() { [[ $1 =~ ^[0-9]+([.][0-9]+)?$ ]]; }

KEY=""
HOLD_MS=50
INTERVAL_MS=100
COUNT=0   # 0 = run until Ctrl+C / --stop
STOP_FILE="${KEYCLICKER_STOP_FILE:-/tmp/keyclicker.stop}"

# ---- arguments -------------------------------------------------------------
KEY_SET=0 HOLD_SET=0 INT_SET=0 COUNT_SET=0
POS=()
while [ $# -gt 0 ]; do
    case "$1" in
        -h|--help) usage 0 ;;
        -s|--stop) touch "$STOP_FILE"; echo "Stop requested - halting after the current click."; exit 0 ;;
        -k|--key)     KEY="${2:?--key needs a value}"; KEY_SET=1; shift 2 ;;
        --hold)       HOLD_MS="${2:?--hold needs a value}"; HOLD_SET=1; shift 2 ;;
        --interval)   INTERVAL_MS="${2:?--interval needs a value}"; INT_SET=1; shift 2 ;;
        -n|--count)   COUNT="${2:?--count needs a value}"; COUNT_SET=1; shift 2 ;;
        -*) die "unknown option: $1 (try --help)" ;;
        *) POS+=("$1"); shift ;;
    esac
done
for v in "${POS[@]:-}"; do
    [ -z "$v" ] && continue
    if   [ "$KEY_SET"    -eq 0 ]; then KEY=$v;          KEY_SET=1
    elif [ "$HOLD_SET"   -eq 0 ]; then HOLD_MS=$v;      HOLD_SET=1
    elif [ "$INT_SET"    -eq 0 ]; then INTERVAL_MS=$v;  INT_SET=1
    elif [ "$COUNT_SET"  -eq 0 ]; then COUNT=$v;        COUNT_SET=1
    else die "too many arguments: $v"
    fi
done

# ---- interactive prompts if nothing was passed ------------------------------
if [ -z "$KEY" ]; then
    read -rp "Key to click (e.g. a, space, Return, F5): " KEY
    read -rp "Hold time per click in ms [50]: " HOLD_MS
    read -rp "Time between clicks in ms [100]: " INTERVAL_MS
    read -rp "Number of clicks (0 = until Ctrl+C) [0]: " COUNT
    HOLD_MS=${HOLD_MS:-50}; INTERVAL_MS=${INTERVAL_MS:-100}; COUNT=${COUNT:-0}
fi

# ---- validation -------------------------------------------------------------
[ -n "$KEY" ] || die "no key given (try --help)"
command -v xdotool >/dev/null || die "xdotool not found. Install it: sudo dnf install xdotool"
is_number "$HOLD_MS"     || die "hold time must be a number (ms): $HOLD_MS"
is_number "$INTERVAL_MS" || die "interval must be a number (ms): $INTERVAL_MS"
is_number "$COUNT"       || die "count must be a number: $COUNT"

# xdotool only warns (and still exits 0) on unknown key names, so validate the
# keysym up front when python-xlib is available; the loop re-checks stderr too.
if command -v python3 >/dev/null 2>&1 && python3 -c 'import Xlib.XK' 2>/dev/null; then
    python3 - "$KEY" <<'EOF' || die "unknown key name: \"$KEY\" (see --help for examples)"
import sys
from Xlib import XK
sys.exit(0 if XK.string_to_keysym(sys.argv[1]) else 1)
EOF
fi

# ---- run --------------------------------------------------------------------
check_stop() {
    if [ -e "$STOP_FILE" ]; then
        rm -f "$STOP_FILE"
        echo; echo "Stopped (--stop)."
        exit 0
    fi
}

trap 'xdotool keyup "$KEY" 2>/dev/null || true; rm -f "$STOP_FILE"; echo; echo "Stopped."; exit 0' INT TERM

rm -f "$STOP_FILE"   # clear any stale stop request from a previous run

echo "Key:      $KEY"
echo "Hold:     ${HOLD_MS} ms"
echo "Interval: ${INTERVAL_MS} ms"
echo "Count:    $([ "$COUNT" -eq 0 ] && echo 'until Ctrl+C or --stop' || echo "$COUNT")"
echo "Starting in 3 seconds... (Ctrl+C or ./keyclicker.sh --stop to stop)"
do_sleep 1; do_sleep 1; do_sleep 1

i=0
while [ "$COUNT" -eq 0 ] || [ "$i" -lt "$COUNT" ]; do
    check_stop
    err=$(xdotool keydown "$KEY" 2>&1 >/dev/null) || die "xdotool failed on key \"$KEY\": $err"
    [ -z "$err" ] || die "unknown key name: \"$KEY\" ($err)"
    [ "$HOLD_MS" != "0" ] && do_sleep "$(to_sec "$HOLD_MS")"
    xdotool keyup "$KEY"
    check_stop

    i=$((i + 1))
    if [ "$COUNT" -eq 0 ]; then echo "click $i"
    else echo "click $i/$COUNT"; fi

    if [ "$COUNT" -eq 0 ] || [ "$i" -lt "$COUNT" ]; then
        [ "$INTERVAL_MS" != "0" ] && do_sleep "$(to_sec "$INTERVAL_MS")"
    fi
done

echo "Done."
