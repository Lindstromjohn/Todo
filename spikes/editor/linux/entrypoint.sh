#!/bin/bash
# THROWAWAY SPIKE. Virtual screen + window manager + VNC/noVNC, then the app with the given args.
export DISPLAY=:99
# WebKitGTK's bubblewrap sandbox can't run inside an unprivileged container.
export WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1
Xvfb :99 -screen 0 1600x1000x24 >/tmp/xvfb.log 2>&1 &
sleep 1
fluxbox >/tmp/fluxbox.log 2>&1 &
x11vnc -display :99 -forever -shared -nopw -quiet -rfbport 5900 >/tmp/x11vnc.log 2>&1 &
websockify --web /usr/share/novnc 6080 localhost:5900 >/tmp/novnc.log 2>&1 &
mkdir -p /app/results
if [ "$1" = "shell" ]; then exec bash; fi
exec dbus-run-session -- /app/EditorSpike "$@"
