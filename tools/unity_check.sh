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
# Unity не в стандартном месте:  UNITY_PATH="/путь/к/Unity" bash tools/unity_check.sh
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

# Ищет бинарь Unity. Глобами, без find -maxdepth: на macOS BSD find его не знает.
find_unity() {
  if [ -n "${UNITY_PATH:-}" ] && [ -e "$UNITY_PATH" ]; then
    printf '%s\n' "$UNITY_PATH"
    return 0
  fi

  local roots dir old_ifs
  old_ifs=$IFS
  IFS='
'
  roots="$HOME/Unity/Hub/Editor
/Applications/Unity/Hub/Editor
/Applications/Unity
/opt/unity/Editor
/opt/Unity/Editor
$HOME/.local/share/unity3d/Editor
/c/Program Files/Unity/Hub/Editor
/mnt/c/Program Files/Unity/Hub/Editor"

  # Сначала точное совпадение версии, потом любая установленная.
  for dir in $roots/*/"$WANT_VERSION"; do
    [ -e "$dir" ] || continue
    for cand in "$dir/Unity.app/Contents/MacOS/Unity" "$dir/Editor/Unity" "$dir/Editor/Unity.exe"; do
      [ -e "$cand" ] && { IFS=$old_ifs; printf '%s\n' "$cand"; return 0; }
    done
  done

  for dir in $roots/*; do
    [ -d "$dir" ] || continue
    for cand in "$dir"/Unity.app/Contents/MacOS/Unity "$dir"/Editor/Unity "$dir"/Editor/Unity.exe; do
      [ -e "$cand" ] && { IFS=$old_ifs; printf '%s\n' "$cand"; return 0; }
    done
  done

  IFS=$old_ifs
  return 1
}

UNITY=$(find_unity)

hr
dim "проект:    $ROOT"
dim "ожидается: Unity $WANT_VERSION"

if [ -z "$UNITY" ]; then
  bad "Unity не найден"
  echo
  echo "  Что делать:"
  echo "   1. Установить Unity $WANT_VERSION через Unity Hub."
  echo "   2. Или указать путь явно:"
  echo "        UNITY_PATH=\"/Applications/Unity/Hub/Editor/$WANT_VERSION/Unity.app/Contents/MacOS/Unity\" bash tools/unity_check.sh"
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
