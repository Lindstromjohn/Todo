# THROWAWAY SPIKE (ADR-0007, OQ-18). Runs the editor spike on Ubuntu 24.04 with WebKitGTK 4.1,
# on a virtual X11 screen viewable in a browser via noVNC (http://localhost:6080/vnc.html).
FROM ubuntu:24.04
ENV DEBIAN_FRONTEND=noninteractive
RUN apt-get update && apt-get install -y --no-install-recommends \
      libwebkit2gtk-4.1-0 libgtk-3-0 libicu74 libfontconfig1 libice6 libsm6 libx11-6 libxrandr2 libxi6 libxcursor1 \
      fonts-dejavu-core fonts-noto-core \
      xvfb x11vnc novnc websockify fluxbox dbus-x11 ca-certificates \
    && rm -rf /var/lib/apt/lists/*
COPY entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh
# The spike build is mounted at /app (see run.sh), so rebuilding the app needs no image rebuild.
WORKDIR /app
EXPOSE 6080
ENTRYPOINT ["/entrypoint.sh"]
