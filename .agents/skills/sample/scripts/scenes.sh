#!/bin/sh
# Lists every scene a kit or its samples can build, then prints what the reader does next.
# Usage: scenes.sh [word...]   (run from the repository root; words narrow the list, case ignored)
# Output: one tab-separated line per scene: menu path, builder source file, the folder holding
# its code, data and tests, and where the sample is imported ("-" for a scene the kit itself builds).
set -eu
. "$(dirname -- "$0")/../../../refs/prompt.sh"

[ -d Assets/kits ] || { echo "run from the root of the game-kit repository (no Assets/kits here)" >&2; exit 1; }

grep -rlE 'const string MenuPath = "[^"]*/Build [^"/]*Scene' Assets/kits --include='*.cs' | grep -v '/Tests/' | sort | while IFS= read -r file; do
  menu="$(sed -nE 's/.*const string MenuPath = "([^"]*)".*/\1/p' "$file" | head -n 1)"
  case "$file" in
    */Samples~/*)
      root="$(printf '%s' "$file" | sed -E 's#(/Samples~/[^/]+)/.*#\1#')"
      imported=
      for link in Assets/Samples/*; do
        [ -L "$link" ] && [ "$(readlink "$link")" = "../${root#Assets/}" ] && imported="$link"
      done
      imported="${imported:-not imported}"
      ;;
    *)
      root="$(printf '%s' "$file" | sed -E 's#^(Assets/kits/[^/]+)/.*#\1#')"
      imported=-
      ;;
  esac
  line="$(printf '%s\t%s\t%s\t%s' "$menu" "$file" "$root" "$imported")"
  matched=yes
  for word in "$@"; do
    printf '%s' "$line" | grep -qiF -- "$word" || matched=
  done
  if [ -n "$matched" ]; then printf '%s\n' "$line"; fi
done

prompt read
