#!/usr/bin/env bash
# ---------------------------------------------------------------------------
# apply_patch.sh — накатывает патч на проект и коммитит его одним коммитом.
#
#   bash tools/apply_patch.sh                        самый свежий *.patch из ~/Downloads
#   bash tools/apply_patch.sh <файл.patch>           конкретный патч
#   bash tools/apply_patch.sh <файл.patch> "сообщение коммита"
#   bash tools/apply_patch.sh --dry-run <файл.patch>  проверить, ничего не меняя
#   bash tools/apply_patch.sh --undo <файл.patch>     откатить применённый патч
#   bash tools/apply_patch.sh --project ~/путь ...    явно указать корень проекта
#   bash tools/apply_patch.sh --init-git ...          завести git, если его нет
#
# Рассчитан на macOS (штатный bash 3.2), Linux и Git Bash.
# Запускать из любой папки: корень проекта находится сам.
# ---------------------------------------------------------------------------

set -o pipefail

DRY=0
UNDO=0
INIT_GIT=0
PATCH=""
MSG=""
PROJECT=""

want_value() {
  if [ -z "$2" ]; then
    printf 'После %s нужен путь\n' "$1" >&2
    exit 2
  fi
}

while [ $# -gt 0 ]; do
  case "$1" in
    --dry-run) DRY=1 ;;
    --undo)    UNDO=1 ;;
    --init-git) INIT_GIT=1 ;;
    --project) want_value "$1" "${2:-}"; PROJECT="$2"; shift ;;
    -h|--help)
      awk 'NR>1 && /^#/ {line=$0; sub(/^# ?/, "", line); if (line ~ /^-+$/) next; print line; next} NR>1 {exit}' "$0"
      exit 0 ;;
    -*) printf 'Неизвестный ключ: %s\n' "$1"; exit 2 ;;
    *)
      if [ -z "$PATCH" ]; then PATCH="$1"
      elif [ -z "$MSG" ]; then MSG="$1"
      fi ;;
  esac
  shift
done

c_ok()   { printf '  \033[32m✓\033[0m %s\n' "$*"; }
c_bad()  { printf '  \033[31m✗\033[0m %s\n' "$*"; }
c_warn() { printf '  \033[33m!\033[0m %s\n' "$*"; }
c_dim()  { printf '  \033[2m%s\033[0m\n' "$*"; }
die()    { c_bad "$*"; echo; exit 1; }

# --- корень проекта -------------------------------------------------------
ROOT=""
if [ -n "$PROJECT" ]; then
  if [ -d "$PROJECT" ] && [ -f "$PROJECT/ProjectSettings/ProjectVersion.txt" ]; then
    ROOT="$(cd "$PROJECT" && pwd)"
  else
    die "В $PROJECT нет ProjectSettings/ProjectVersion.txt — это не Unity-проект"
  fi
else
  dir="$(pwd)"
  while [ "$dir" != "/" ]; do
    if [ -f "$dir/ProjectSettings/ProjectVersion.txt" ]; then
      ROOT="$dir"
      break
    fi
    dir="$(dirname "$dir")"
  done
fi

if [ -z "$ROOT" ]; then
  c_bad "Не нашёл корень Unity-проекта"
  echo
  echo "  Запустите скрипт из папки проекта, либо укажите её явно:"
  echo "    bash tools/apply_patch.sh --project ~/путь/к/проекту"
  echo
  echo "  Где лежит проект — покажет поиск:"
  echo "    find ~ -maxdepth 5 -name ProjectVersion.txt 2>/dev/null"
  echo
  exit 1
fi

cd "$ROOT" || die "Не могу перейти в $ROOT"

# --- авторство коммитов: до git init, чтобы не оставить полрепозитория ------
SELF="$0"
GIT_NAME="$(git config user.name)"
GIT_MAIL="$(git config user.email)"
if [ -z "$GIT_NAME" ] || [ -z "$GIT_MAIL" ]; then
  c_bad "В git не заданы имя и почта — коммит не пройдёт"
  echo
  echo "  Задайте один раз на весь компьютер:"
  echo "    git config --global user.name \"Ваше Имя\""
  echo "    git config --global user.email \"ваша@почта\""
  echo
  echo "  Затем повторите ту же команду."
  echo
  exit 5
fi

# --- git -------------------------------------------------------------------
if ! git rev-parse --is-inside-work-tree >/dev/null 2>&1; then
  if [ "$INIT_GIT" = "1" ]; then
    c_warn "Проект не под git — создаю репозиторий"
    git init -q || die "git init не удался"
    git add -A || die "git add не удался"
    git commit -q -m "baseline: состояние проекта до патчей" \
      || die "Первый коммит не удался (см. ниже про имя и почту)"
    c_ok "Репозиторий создан, текущее состояние зафиксировано"
  else
    c_bad "Папка проекта не под git"
    echo
    echo "  Без git патчи накатывать нельзя: нечем проверить применимость и нечего откатывать."
    echo "  Создать репозиторий и запомнить текущее состояние как исходное:"
    echo
    echo "    bash \"$SELF\" --init-git $(printf '%q' "${PATCH:-<файл.patch>}")"
    echo
    exit 5
  fi
fi

# --- путь к патчу ----------------------------------------------------------
if [ -z "$PATCH" ]; then
  PATCH="$(ls -t "$HOME"/Downloads/*.patch 2>/dev/null | head -1)"
  [ -n "$PATCH" ] || die "Не указан патч, а в ~/Downloads нет ни одного *.patch"
  c_warn "Патч не указан, беру самый свежий: $(basename "$PATCH")"
fi

[ -f "$PATCH" ] || die "Файла нет: $PATCH"
PATCH_ABS="$(cd "$(dirname "$PATCH")" && pwd)/$(basename "$PATCH")"

[ -z "$MSG" ] && MSG="patch: $(basename "$PATCH" .patch)"

echo
echo "Патч:    $(basename "$PATCH_ABS")"
echo "Проект:  $ROOT"

FILES="$(grep -E '^\+\+\+ b/' "$PATCH_ABS" | sed 's#^+++ b/##')"
if [ -n "$FILES" ]; then
  echo "Файлы:"
  printf '%s\n' "$FILES" | while IFS= read -r f; do
    [ -n "$f" ] && printf '  · %s\n' "$f"
  done
fi
echo

# --- откат -----------------------------------------------------------------
if [ "$UNDO" = "1" ]; then
  git apply -R "$PATCH_ABS" || die "Откат не удался — файлы уже изменены иначе"
  c_ok "Патч откачен"
  echo
  echo "  Изменения остались в рабочей копии, коммит не делался."
  echo "  Вернуть как было: git checkout -- ."
  exit 0
fi

# --- грязное дерево --------------------------------------------------------
if [ -n "$(git status --porcelain)" ]; then
  c_bad "В проекте есть незакоммиченные изменения"
  echo
  git status --short | head -15 | sed 's/^/    /'
  echo
  echo "  Сначала закоммитьте или отложите их:"
  echo "    git stash && bash \"$SELF\" \"$PATCH_ABS\" && git stash pop"
  exit 5
fi

# --- проверка применимости -------------------------------------------------
if git apply --check "$PATCH_ABS" 2>/dev/null; then
  c_ok "Патч применим к текущему состоянию"
elif git apply --check --reverse "$PATCH_ABS" 2>/dev/null; then
  c_warn "Похоже, этот патч уже применён"
  exit 6
else
  c_bad "Патч не ложится на текущее состояние"
  echo
  git apply --check "$PATCH_ABS" 2>&1 | head -10 | sed 's/^/    /'
  echo
  echo "  Причины: проект отстал на шаг, шаг пропущен, или файлы правились вручную."
  echo "  Что уже применено: git log --oneline -5"
  exit 7
fi

if [ "$DRY" = "1" ]; then
  echo
  c_ok "Проверка пройдена, изменений не вносил (--dry-run)"
  exit 0
fi

# --- применение ------------------------------------------------------------
if ! git apply "$PATCH_ABS"; then
  c_warn "Обычное применение не вышло, пробую --3way"
  git apply --3way "$PATCH_ABS" || die "Не удалось применить патч"
fi

if [ -d tools ]; then
  for s in tools/*.sh; do
    [ -f "$s" ] && chmod +x "$s" 2>/dev/null
  done
fi

c_ok "Файлы обновлены"

# --- коммит ----------------------------------------------------------------
git add -A
if git diff --cached --quiet; then
  c_warn "Изменений не появилось — нечего коммитить"
  exit 0
fi

git commit -q -m "$MSG" || die "Коммит не удался"
c_ok "Коммит: $MSG"

echo
git log --oneline -1 | sed 's/^/  /'
echo
