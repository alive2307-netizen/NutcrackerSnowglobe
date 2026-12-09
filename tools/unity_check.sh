#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# unity_check.sh — проверка, что проект открывается и компилируется,
# не заходя в редактор руками.
#
#   bash tools/unity_check.sh            диагностика: где Unity, какая версия
#   bash tools/unity_check.sh --compile  импорт в batchmode + разбор ошибок C#
#   bash tools/unity_check.sh --open     открыть проект в редакторе
#   bash tools/unity_check.sh --log      хвост лога последней сборки
#
# Работает в macOS (штатный bash 3.2), Linux и Git Bash на Windows.
# Если Unity не находится — запустите bash tools/find_unity.sh --save
# Или укажите вручную: UNITY_PATH="/путь/к/Unity" bash tools/unity_check.sh
# ---------------------------------------------------------------------------

set -o pipefail

MODE="doctor"
for arg in "$@"; do
  case "$arg" in
    --compile) MODE="compile" ;;
    --open)    MODE="open" ;;
    --log)     MODE="log" ;;
    -h|--help) MODE="help" ;;
    *) printf 'Неизвестный аргумент: %s\n' "$arg"; exit 2 ;;
  esac
done

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
LOG_DIR="$ROOT/Logs"
BATCH_LOG="$LOG_DIR/unity_batch.log"
SAVED="$SCRIPT_DIR/unity_path.txt"

if [ -t 1 ]; then
  C_OK=$(printf '\033[32m'); C_BAD=$(printf '\033[31m')
  C_WARN=$(printf '\033[33m'); C_DIM=$(printf '\033[2m'); C_OFF=$(printf '\033[0m')
else
  C_OK=""; C_BAD=""; C_WARN=""; C_DIM=""; C_OFF=""
fi

ok()   { printf '  %s✓%s %s\n' "$C_OK" "$C_OFF" "$*"; }
bad()  { printf '  %s✗%s %s\n' "$C_BAD" "$C_OFF" "$*"; }
warn() { printf '  %s!%s %s\n' "$C_WARN" "$C_OFF" "$*"; }
dim()  { printf '  %s%s%s\n' "$C_DIM" "$*" "$C_OFF"; }
hr()   { printf '\n---------------------------------------------\n'; }

if [ "$MODE" = "help" ]; then
  awk 'NR>1 && /^#/ {line=$0; sub(/^# ?/, "", line); if (line ~ /^-+$/) next; print line; next} NR>1 {exit}' "$0"
  exit 0
fi

if [ ! -f "$ROOT/ProjectSettings/ProjectVersion.txt" ]; then
  bad "Это не корень Unity-проекта: нет ProjectSettings/ProjectVersion.txt"
  exit 1
fi

WANT_VERSION=$(awk -F': ' '/m_EditorVersion:/ {print $2}' \
  "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')

# Ищет бинарь Unity тем же порядком, что и find_unity.sh.
find_unity() {
  # явная переменная окружения
  if [ -n "${UNITY_PATH:-}" ] && [ -e "$UNITY_PATH" ]; then
    printf '%s\n' "$UNITY_PATH"
    return 0
  fi

  # сохранённый путь из find_unity.sh --save
  if [ -f "$SAVED" ]; then
    local sp
    sp=$(head -1 "$SAVED" | tr -d '\r')
    if [ -n "$sp" ] && [ -e "$sp" ]; then
      printf '%s\n' "$sp"
      return 0
    fi
  fi

  # запущенный редактор — самый точный источник, если Unity уже открыт
  local p
  if command -v ps >/dev/null 2>&1; then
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
      printf '%s\n' "$p"
      return 0
    fi
  fi

  # путь, выбранный в Unity Hub
  local cfg base
  for cfg in "$HOME/Library/Application Support/UnityHub/secondaryInstallPath.json" \
             "$HOME/.config/UnityHub/secondaryInstallPath.json"; do
    [ -f "$cfg" ] || continue
    base=$(sed -n 's/.*"\([^"]*\)".*/\1/p' "$cfg" | head -1)
    [ -n "$base" ] || base=$(tr -d '[:space:]' < "$cfg")
    [ -n "$base" ] && [ -d "$base" ] || continue
    p=$(find "$base" -maxdepth 6 -path '*/Unity.app/Contents/MacOS/Unity' 2>/dev/null | head -1)
    if [ -n "$p" ]; then
      printf '%s\n' "$p"
      return 0
    fi
  done

  # стандартные папки: сначала точная версия проекта
  local roots base2
  roots="$HOME/Applications/Unity/Hub/Editor
/Applications/Unity/Hub/Editor
/Applications/Unity
$HOME/Unity/Hub/Editor
/Applications/Unity Editors
/opt/unity/Editor
$HOME/.local/share/unity3d/Editor"

  local old_ifs
  old_ifs=$IFS
  IFS='
'
  for base2 in $roots; do
    [ -d "$base2" ] || continue
    if [ -n "$WANT_VERSION" ] && [ -e "$base2/$WANT_VERSION/Unity.app/Contents/MacOS/Unity" ]; then
      IFS=$old_ifs
      printf '%s\n' "$base2/$WANT_VERSION/Unity.app/Contents/MacOS/Unity"
      return 0
    fi
    p=$(find "$base2" -maxdepth 6 -path '*/Unity.app/Contents/MacOS/Unity' 2>/dev/null | head -1)
    if [ -n "$p" ]; then
      IFS=$old_ifs
      printf '%s\n' "$p"
      return 0
    fi
  done
  IFS=$old_ifs

  # Spotlight
  if command -v mdfind >/dev/null 2>&1; then
    p=$(mdfind "kMDItemFSName == 'Unity.app'" 2>/dev/null \
          | grep -E '/Editor/[^/]+/Unity\.app$' | head -1)
    if [ -n "$p" ]; then
      printf '%s\n' "$p/Contents/MacOS/Unity"
      return 0
    fi
  fi

  # Windows через Git Bash
  local w
  for w in "/c/Program Files/Unity/Hub/Editor/$WANT_VERSION/Editor/Unity.exe" \
           "/mnt/c/Program Files/Unity/Hub/Editor/$WANT_VERSION/Editor/Unity.exe"; do
    [ -e "$w" ] && { printf '%s\n' "$w"; return 0; }
  done

  return 1
}

UNITY=$(find_unity)

hr
dim "проект:    $ROOT"
dim "ожидается: Unity $WANT_VERSION"

if [ -z "$UNITY" ]; then
  bad "Unity не найден"
  echo
  echo "  Найти и запомнить путь одной командой:"
  echo "    bash tools/find_unity.sh --save"
  echo
  echo "  Или указать явно:"
  echo "    UNITY_PATH=\"/Applications/Unity/Hub/Editor/$WANT_VERSION/Unity.app/Contents/MacOS/Unity\" bash tools/unity_check.sh"
  echo
  exit 1
fi

ok "Unity найден"
dim "$UNITY"

GOT_VERSION=$(printf '%s\n' "$UNITY" | sed -nE 's#.*Hub/Editor/([^/]+)/.*#\1#p')
if [ -n "$GOT_VERSION" ] && [ "$GOT_VERSION" != "$WANT_VERSION" ]; then
  warn "Версия не совпадает: установлена $GOT_VERSION, проект ждёт $WANT_VERSION"
  warn "Hub предложит обновиться, а это меняет сериализацию сцены."
else
  ok "Версия совпадает"
fi

if [ -d "$ROOT/Library" ]; then
  ok "Проект уже импортировался (Library есть)"
else
  warn "Library нет — первый импорт займёт 2–5 минут"
fi

case "$MODE" in

  doctor)
    echo
    echo "Дальше:"
    echo "  bash tools/unity_check.sh --compile   собрать и увидеть ошибки C#"
    echo "  bash tools/unity_check.sh --open      открыть редактор"
    echo
    ;;

  open)
    hr
    echo "Открываю редактор..."
    "$UNITY" -projectPath "$ROOT" &
    echo "Запущено в фоне. Ошибки компиляции смотрите в Console."
    echo
    ;;

  compile)
    hr

    # batchmode не откроет проект, который уже занят запущенным редактором
    if [ -f "$ROOT/Temp/UnityLockfile" ]; then
      bad "Проект открыт в редакторе прямо сейчас"
      echo "  Unity не даст запустить второй экземпляр на той же папке."
      echo "  Закройте редактор и повторите, либо ищите ошибки в консоли Unity."
      echo
      exit 2
    fi

    mkdir -p "$LOG_DIR"
    rm -f "$BATCH_LOG"

    PROJECT_ARG="$ROOT"
    LOG_ARG="$BATCH_LOG"
    if command -v cygpath >/dev/null 2>&1; then
      PROJECT_ARG=$(cygpath -w "$ROOT")
      LOG_ARG=$(cygpath -w "$BATCH_LOG")
    fi

    GFX="-nographics"
    if [ "${UNITY_NO_GRAPHICS:-1}" = "0" ]; then GFX=""; fi

    echo "Импорт и компиляция в batchmode..."
    echo "  лог: $BATCH_LOG"
    echo "  первый запуск может занять несколько минут — это нормально"
    echo

    START=$SECONDS
    # shellcheck disable=SC2086
    "$UNITY" -batchmode -quit $GFX -projectPath "$PROJECT_ARG" -logFile "$LOG_ARG"
    CODE=$?
    ELAPSED=$((SECONDS - START))
    echo

    if [ ! -f "$BATCH_LOG" ]; then
      bad "Лог не создан — Unity упал до старта логирования (код $CODE)"
      exit 1
    fi

    if grep -qiE "No valid Unity Editor license|License is not active|Failed to activate" "$BATCH_LOG"; then
      bad "Нет лицензии для batchmode ($ELAPSED с)"
      echo "  Откройте Unity Hub, войдите в аккаунт, один раз запустите редактор"
      echo "  вручную и повторите --compile. К проекту это отношения не имеет."
      exit 3
    fi

    if grep -qiE "already open|is already open by another Unity instance|cannot open the project" "$BATCH_LOG"; then
      bad "Проект занят другим экземпляром Unity"
      echo "  Закройте редактор и повторите."
      exit 2
    fi

    ERRORS=$(grep -cE 'error CS[0-9]+' "$BATCH_LOG")
    [ -z "$ERRORS" ] && ERRORS=0

    if [ "$ERRORS" -gt 0 ]; then
      bad "Ошибок компиляции: $ERRORS"
      echo
      grep -E 'error CS[0-9]+' "$BATCH_LOG" | head -20 | sed 's/^/    /'
      echo
      echo "  Полный лог: $BATCH_LOG"
      exit 4
    fi

    if grep -qiE "Scripts have compiler errors|Compilation failed" "$BATCH_LOG"; then
      bad "Unity сообщает об ошибках, но строк 'error CS' в логе нет"
      echo "  Смотрите: $BATCH_LOG"
      exit 4
    fi

    ok "Компиляция прошла без ошибок за ${ELAPSED} с"

    WARNINGS=$(grep -cE 'warning CS[0-9]+' "$BATCH_LOG")
    if [ -n "$WARNINGS" ] && [ "$WARNINGS" -gt 0 ]; then
      warn "Предупреждений: $WARNINGS (на работу не влияют)"
    fi
    echo
    ;;

  log)
    hr
    if [ -f "$BATCH_LOG" ]; then
      echo "Ошибки из последней сборки:"
      grep -E 'error CS[0-9]+' "$BATCH_LOG" | head -20 || echo "  (нет)"
      echo
      echo "Хвост лога:"
      tail -25 "$BATCH_LOG"
    else
      warn "Лога ещё нет — сначала запустите --compile"
    fi
    echo
    ;;

esac
