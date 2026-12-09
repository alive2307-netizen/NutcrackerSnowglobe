#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# find_unity.sh — ищет установленный Unity и говорит, что подставить в UNITY_PATH.
#
#   bash tools/find_unity.sh          только поиск и отчёт
#   bash tools/find_unity.sh --save   найти и запомнить путь в tools/unity_path.txt,
#                                     чтобы unity_check.sh дальше находил сам
#
# Ищет по порядку: переменная UNITY_PATH, уже сохранённый путь, запущенный
# редактор, настройки Unity Hub, стандартные папки, Spotlight.
# ---------------------------------------------------------------------------

set -o pipefail

SAVE=0
for arg in "$@"; do
  case "$arg" in
    --save) SAVE=1 ;;
    -h|--help)
      awk 'NR>1 && /^#/ {line=$0; sub(/^# ?/, "", line); if (line ~ /^-+$/) next; print line; next} NR>1 {exit}' "$0"
      exit 0 ;;
    *) printf 'Неизвестный ключ: %s\n' "$arg"; exit 2 ;;
  esac
done

DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$DIR/.." && pwd)"
SAVED="$DIR/unity_path.txt"

c_ok()   { printf '  \033[32m✓\033[0m %s\n' "$*"; }
c_bad()  { printf '  \033[31m✗\033[0m %s\n' "$*"; }
c_warn() { printf '  \033[33m!\033[0m %s\n' "$*"; }
c_dim()  { printf '  \033[2m%s\033[0m\n' "$*"; }

WANT=""
if [ -f "$ROOT/ProjectSettings/ProjectVersion.txt" ]; then
  WANT=$(awk -F': ' '/m_EditorVersion:/ {print $2}' "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')
fi

echo
echo "Ищу Unity"
echo "---------------------------------------------"
[ -n "$WANT" ] && c_dim "проект ждёт версию: $WANT"
echo

FOUND=""
FROM=""

# 1. Переменная окружения
if [ -n "${UNITY_PATH:-}" ] && [ -e "$UNITY_PATH" ]; then
  FOUND="$UNITY_PATH"; FROM="переменная UNITY_PATH"
fi

# 2. Ранее сохранённый путь
if [ -z "$FOUND" ] && [ -f "$SAVED" ]; then
  p=$(head -1 "$SAVED" | tr -d '\r')
  if [ -n "$p" ] && [ -e "$p" ]; then
    FOUND="$p"; FROM="сохранённый tools/unity_path.txt"
  else
    c_warn "В tools/unity_path.txt путь устарел: ${p:-пусто}"
  fi
fi

# 3. Запущенный прямо сейчас редактор — самый точный источник
if [ -z "$FOUND" ] && command -v ps >/dev/null 2>&1; then
  p=$(ps -Ao command= 2>/dev/null \
        | grep -F 'Unity.app/Contents/MacOS/Unity' \
        | grep -v -F 'Unity Hub.app' \
        | grep -v -F 'grep' \
        | head -1 | awk '{print $1}')
        # отсекаем обёртки вида /bin/bash: нужен именно бинарь редактора
        case "$p" in
          */Unity.app/Contents/MacOS/Unity) ;;
          *) p="" ;;
        esac
  if [ -n "$p" ] && [ -e "$p" ]; then
    FOUND="$p"; FROM="запущенный редактор (ps)"
    c_ok "Unity прямо сейчас открыт"
  fi
fi

# 4. Куда Unity Hub ставит редакторы, если путь меняли
if [ -z "$FOUND" ]; then
  for cfg in "$HOME/Library/Application Support/UnityHub/secondaryInstallPath.json" \
             "$HOME/.config/UnityHub/secondaryInstallPath.json"; do
    [ -f "$cfg" ] || continue
    base=$(sed -n 's/.*"\([^"]*\)".*/\1/p' "$cfg" | head -1)
    [ -n "$base" ] || base=$(tr -d '[:space:]' < "$cfg")
    [ -n "$base" ] && [ -d "$base" ] || continue
    c_dim "Hub указывает на: $base"
    p=$(find "$base" -maxdepth 6 -path '*/Unity.app/Contents/MacOS/Unity' 2>/dev/null | head -1)
    if [ -n "$p" ]; then
      FOUND="$p"; FROM="путь из настроек Unity Hub"; break
    fi
  done
fi

# 5. Стандартные папки
if [ -z "$FOUND" ]; then
  for base in "$HOME/Applications/Unity/Hub/Editor" \
              "/Applications/Unity/Hub/Editor" \
              "/Applications/Unity" \
              "$HOME/Unity/Hub/Editor" \
              "/Applications/Unity Editors"; do
    [ -d "$base" ] || continue
    # сначала точная версия проекта
    if [ -n "$WANT" ] && [ -e "$base/$WANT/Unity.app/Contents/MacOS/Unity" ]; then
      FOUND="$base/$WANT/Unity.app/Contents/MacOS/Unity"
      FROM="стандартная папка, версия совпадает"
      break
    fi
    p=$(find "$base" -maxdepth 6 -path '*/Unity.app/Contents/MacOS/Unity' 2>/dev/null | head -1)
    if [ -n "$p" ]; then
      FOUND="$p"; FROM="стандартная папка, другая версия"; break
    fi
  done
fi

# 6. Spotlight — последняя надежда, если папку переносили вручную
if [ -z "$FOUND" ] && command -v mdfind >/dev/null 2>&1; then
  c_dim "спрашиваю Spotlight, это может занять пару секунд..."
  p=$(mdfind "kMDItemFSName == 'Unity.app'" 2>/dev/null \
        | grep -E '/Editor/[^/]+/Unity\.app$' | head -1)
  if [ -n "$p" ]; then
    FOUND="$p/Contents/MacOS/Unity"; FROM="Spotlight"
  fi
fi

echo
if [ -z "$FOUND" ]; then
  c_bad "Unity не найден"
  echo
  echo "  Если редактор установлен, посмотрите, где он лежит, и запустите с явным путём:"
  echo "    ls /Applications | grep -i unity"
  echo "    mdfind \"kMDItemFSName == 'Unity.app'\" | head -5"
  echo
  echo "  Дальше:"
  echo "    UNITY_PATH=\"/путь/Unity.app/Contents/MacOS/Unity\" bash tools/find_unity.sh --save"
  echo
  exit 1
fi

c_ok "Unity найден"
c_dim "путь:   $FOUND"
c_dim "откуда: $FROM"

GOT=$(printf '%s\n' "$FOUND" | sed -nE 's#.*Hub/Editor/([^/]+)/.*#\1#p')
if [ -n "$GOT" ]; then
  if [ -n "$WANT" ] && [ "$GOT" != "$WANT" ]; then
    echo
    c_warn "Версия редактора: $GOT, проект ждёт $WANT"
    echo "  Unity предложит обновить проект. Для проверки компиляции это обычно"
    echo "  безопасно, но сцена может пересохраниться в новом формате."
  else
    c_ok "Версия совпадает: $GOT"
  fi
else
  echo
  c_warn "Версию из пути определить не удалось — проверьте вручную"
fi

if [ "$SAVE" = "1" ]; then
  printf '%s\n' "$FOUND" > "$SAVED"
  echo
  c_ok "Путь сохранён в tools/unity_path.txt"
  echo "  Теперь tools/unity_check.sh найдёт Unity сам."
else
  echo
  echo "  Чтобы не искать каждый раз, запомните путь:"
  echo "    UNITY_PATH=\"$FOUND\" bash tools/find_unity.sh --save"
fi

echo
