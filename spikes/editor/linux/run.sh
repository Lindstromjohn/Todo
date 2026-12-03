#!/bin/bash
# THROWAWAY SPIKE. Usage: ./run.sh --editor cm   (or wb, ae; add --bench selftest|typing|startup)
# Then open http://localhost:6080/vnc.html and click Connect.
set -e
cd "$(dirname "$0")"
APP=../EditorSpike/bin/publish/linux-arm64
docker build -q -t editorspike-linux . >/dev/null
docker rm -f editorspike >/dev/null 2>&1 || true
docker run --rm --name editorspike -p 127.0.0.1:6080:6080 --shm-size=512m \
  -v "$(cd "$APP" && pwd)":/app editorspike-linux "$@"
