#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# verify_applied.sh — показывает, дошли ли правки до игры.
#
#   bash tools/verify_applied.sh
#
# Отвечает на три разных вопроса, которые легко перепутать:
#   1) патч вообще применён к файлам?
#   2) Unity пересобрал сборку после правки?
#   3) в рабочем дереве нет ли лишнего?
#
# Отдельно про Play Mode: Unity не компилирует скрипты во время игры.
# Если игра запущена, правки не попадут в неё до выхода из Play Mode.
# ---------------------------------------------------------------------------

set -o pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$DIR/.." && pwd)"
cd "$ROOT" || exit 1

C_OK=$(printf '\033[32m'); C_BAD=$(printf '\033[31m')
C_WARN=$(printf '\033[33m'); C_DIM=$(printf '\033[2m'); C_OFF=$(printf '\033[0m')

ok()   { printf '  %s✓%s %s\n' "$C_OK" "$C_OFF" "$*"; }
bad()  { printf '  %s✗%s %s\n' "$C_BAD" "$C_OFF" "$*"; }
warn() { printf '  %s!%s %s\n' "$C_WARN" "$C_OFF" "$*"; }
dim()  { printf '  %s%s%s\n' "$C_DIM" "$*" "$C_OFF"; }

if [ ! -f ProjectSettings/ProjectVersion.txt ]; then
  bad "Это не корень Unity-проекта"
  exit 1
fi

echo
echo "Проверка правок"
echo "---------------------------------------------"

# --- 1. что в истории ------------------------------------------------------
echo
echo "Последние коммиты:"
git log --oneline -3 2>/dev/null | sed 's/^/    /' || echo "    (git недоступен)"

# --- 2. применён ли патч 03 ------------------------------------------------
echo
echo "Правки в файлах:"

MISSING=0

if [ -f Assets/Scripts/RecordBook.cs ]; then
  ok "RecordBook.cs на месте"
else
  bad "RecordBook.cs нет — патч 03 не применён"
  MISSING=1
fi

if grep -q "WinSummary" Assets/Scripts/RoundUI.cs 2>/dev/null; then
  ok "RoundUI пишет итог через WinSummary"
else
  bad "в RoundUI нет WinSummary — патч 03 не применён"
  MISSING=1
fi

if grep -q "RecordBook.RegisterWin" Assets/Scripts/GameManager.cs 2>/dev/null; then
  ok "GameManager засчитывает рекорд"
else
  bad "в GameManager нет RegisterWin — патч 03 не применён"
  MISSING=1
fi

# --- 3. собрала ли Unity ---------------------------------------------------
echo
echo "Сборка:"

DLL="Library/ScriptAssemblies/Assembly-CSharp.dll"

if [ ! -f "$DLL" ]; then
  warn "сборки нет: Unity ещё ни разу не компилировал проект"
  STALE=1
else
  NEWER=$(find Assets -name '*.cs' -newer "$DLL" 2>/dev/null | head -5)

  if [ -n "$NEWER" ]; then
    bad "есть скрипты новее сборки — Unity их ещё не скомпилировал"
    printf '%s\n' "$NEWER" | sed 's/^/      /'
    STALE=1
  else
    ok "сборка свежее всех скриптов"
    STALE=0
  fi
fi

# --- 4. лишнее в дереве ----------------------------------------------------
echo
echo "Рабочее дерево:"

DIRTY=$(git status --porcelain 2>/dev/null)
if [ -z "$DIRTY" ]; then
  ok "чисто"
else
  printf '%s\n' "$DIRTY" | head -10 | sed 's/^/    /'
fi

# --- 5. вывод --------------------------------------------------------------
echo
echo "---------------------------------------------"

if [ "$MISSING" = "1" ]; then
  echo "Патч не применён к файлам. Накатите его:"
  echo "    git apply ~/Downloads/Nutcracker_03_records.patch"
  echo
  exit 1
fi

if [ "${STALE:-0}" = "1" ]; then
  echo "Файлы обновлены, но сборка старая. Порядок:"
  echo "    1. Выйти из Play Mode (кнопка Stop в Unity)"
  echo "    2. Переключиться в Unity — он увидит правки и пересоберёт"
  echo "    3. Дождаться, пока внизу справа исчезнет кружок компиляции"
  echo "    4. Запустить Play заново"
  echo
  echo "Во время игры Unity скрипты не компилирует — это и есть причина,"
  echo "по которой правки не видно, пока идёт Play Mode."
  echo
  exit 2
fi

echo "Всё на месте: файлы обновлены, сборка свежая."
echo "Если в игре правок всё равно нет — запустите Play заново,"
echo "старая сцена могла остаться в памяти редактора."
echo
