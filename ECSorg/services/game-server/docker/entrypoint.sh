#!/bin/sh
set -eu

node -e 'const fs = require("fs"); fs.writeFileSync("config.json", JSON.stringify({
  authorization: process.env.RENDER_AUTHORIZATION,
  baseUrl: process.env.WEBSITE_BASE_URL,
  rccPort: Number(process.env.RCC_PORT || 64989),
  port: Number(process.env.GAME_SERVER_PORT || 3040),
  thumbnailWebsocketPort: Number(process.env.THUMBNAIL_WEBSOCKET_PORT || 3189),
  gameWebsocketPort: Number(process.env.GAME_WEBSOCKET_PORT || 3190),
  rcc: "/opt/rcc/",
  rccExecutable: "wine",
  content: "/opt/rcc/content/",
  dockerDisabled: true,
  websiteBotAuth: process.env.WEBSITE_BOT_AUTH,
  gameServerAuthorization: process.env.GAME_SERVER_AUTHORIZATION,
}, null, 2));'

export DISPLAY=:99
export WINEARCH=win32
export WINEPREFIX=/opt/wine-prefix32
export WINEDEBUG=-all
export LIBGL_ALWAYS_SOFTWARE=1
export GALLIUM_DRIVER=llvmpipe

xvfb_lock=/tmp/.X99-lock
xvfb_socket=/tmp/.X11-unix/X99
xvfb_is_running() {
  [ -f "$xvfb_lock" ] || return 1
  xvfb_pid=$(tr -d '[:space:]' < "$xvfb_lock")
  case "$xvfb_pid" in
    ''|*[!0-9]*) return 1 ;;
  esac
  [ -r "/proc/$xvfb_pid/comm" ] && [ "$(cat "/proc/$xvfb_pid/comm")" = Xvfb ]
}

if ! xvfb_is_running; then
  rm -f "$xvfb_lock" "$xvfb_socket"
  Xvfb "$DISPLAY" -screen 0 1600x1200x24+32 &
  xvfb_pid=$!
  xvfb_attempt=0
  while [ "$xvfb_attempt" -lt 10 ]; do
    if xvfb_is_running && [ -S "$xvfb_socket" ]; then
      break
    fi
    if ! kill -0 "$xvfb_pid" 2>/dev/null; then
      echo "Xvfb exited before display $DISPLAY became ready" >&2
      exit 1
    fi
    sleep 1
    xvfb_attempt=$((xvfb_attempt + 1))
  done
  if ! xvfb_is_running || [ ! -S "$xvfb_socket" ]; then
    echo "Xvfb did not make display $DISPLAY ready" >&2
    exit 1
  fi
fi

wineboot --init
wine_hosts="$WINEPREFIX/drive_c/windows/system32/drivers/etc/hosts"
if ! grep -Eq '(^|[[:space:]])www\.roblox\.com([[:space:]]|$)' "$wine_hosts"; then
  printf '\n127.0.0.1 www.roblox.com\n' >> "$wine_hosts"
fi

exec npm run start