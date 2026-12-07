#!/usr/bin/env bash
# Launcher for the KeyClicker desktop UI (KeyClicker.UI).
#
# Forces Mesa software rendering by default: on some NVIDIA + Wayland setups the
# GL path silently fails and the window shows only its border (see-through
# center). Software rendering is plenty for this small settings window.
# Set KEYCLICKER_UI_SOFTWARE_GL=0 to use the normal GPU path.
set -euo pipefail
cd "$(dirname "$0")"
if [ "${KEYCLICKER_UI_SOFTWARE_GL:-1}" != "0" ]; then
    export LIBGL_ALWAYS_SOFTWARE=1
fi
exec dotnet run --project KeyClicker.UI "$@"
