#!/bin/sh
# Assets/kits/core/Tools~/meshopt.sh のテスト。一時ディレクトリの Unity プロジェクトに、作った版の表で動かす。
# ネットにもつながず、meshoptimizer もビルドしない。
set -eu
cd "$(dirname "$0")/.."
tools="$PWD/Assets/kits/core/Tools~"
script="$tools/meshopt.sh"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
fail=0

check() {
	if [ "$2" != "$3" ]; then
		printf 'FAIL %s: got\n%s\nexpected\n%s\n' "$1" "$2" "$3"
		fail=1
	fi
}

contains() {
	case "$2" in
	*"$3"*) ;;
	*)
		printf 'FAIL %s: %s\ndoes not contain\n%s\n' "$1" "$2" "$3"
		fail=1
		;;
	esac
}

sha1() {
	if command -v sha1sum >/dev/null 2>&1; then
		sha1sum | awk '{ print $1 }'
	else
		shasum -a 1 | awk '{ print $1 }'
	fi
}

# 配る版の表は、空でない 40 桁のコミットで版を留める
shipped_commit="$(awk '$1 == "commit" { print $2; exit }' "$tools/meshopt/meshopt.lock")"
case "$shipped_commit" in
*[!0-9a-f]* | "") check "the shipped table pins a commit" "$shipped_commit" "a 40-digit hex commit" ;;
*) check "the shipped commit has 40 digits" "${#shipped_commit}" "40" ;;
esac
check "the shipped table pins v0.22" "$(awk '$1 == "version" { print $2; exit }' "$tools/meshopt/meshopt.lock")" "v0.22"

project="$work/Game"
mkdir -p "$project/Assets"
lock="$work/meshopt.lock"
commit=0123456789abcdef0123456789abcdef01234567
cat >"$lock" <<EOF
version v0.0.1
commit $commit
EOF

# $1 以降を meshopt.sh に渡し、標準出力と標準エラーを $out、終了コードを $status に入れる
run() {
	status=0
	out="$(cd "$project" && MESHOPT_LOCK="$lock" MESHOPT_REPO="$work/no-repo" sh "$script" "$@" 2>&1)" \
		|| status=$?
}

run --help
check "--help succeeds" "$status" "0"
contains "--help lists the options" "$out" "--library-dir <dir>"

run --bogus
check "an unknown option fails" "$status" "1"
contains "an unknown option is named" "$out" "unknown option --bogus"

run small
check "an argument fails" "$status" "1"
contains "an argument is named" "$out" "unexpected argument small"

run --project
check "--project without a directory fails" "$status" "1"
contains "--project without a directory says so" "$out" "--project needs a directory"

status=0
out="$(cd "$work" && MESHOPT_LOCK="$lock" sh "$script" 2>&1)" || status=$?
check "outside a Unity project it fails" "$status" "1"
contains "outside a Unity project it says so" "$out" "is not a Unity project"

status=0
out="$(cd "$project" && MESHOPT_LOCK="$work/missing.lock" sh "$script" 2>&1)" || status=$?
check "a missing version table fails" "$status" "1"
contains "a missing version table is named" "$out" "no version table at $work/missing.lock"

printf 'commit %s\n' "$commit" >"$work/noversion.lock"
status=0
out="$(cd "$project" && MESHOPT_LOCK="$work/noversion.lock" sh "$script" 2>&1)" || status=$?
check "a table without a version fails" "$status" "1"
contains "a table without a version says so" "$out" "has no version line"

case "$(uname -s)" in
Darwin) os=macOS lib=libgamekit_meshopt.dylib ;;
Linux) os=Linux lib=libgamekit_meshopt.so ;;
*) os="" lib="" ;;
esac
if [ -n "$os" ]; then
	shim="$(cat "$tools/meshopt/CMakeLists.txt" "$tools/meshopt/gamekit_meshopt.c" | sha1)"
	stamp="$project/Library/Meshopt/$os.stamp"

	# 同じ版で作った印とライブラリがあれば、git も cmake も使わずに終わる
	mkdir -p "$project/Assets/Plugins/Meshopt/$os" "$project/Library/Meshopt"
	printf 'built\n' >"$project/Assets/Plugins/Meshopt/$os/$lib"
	printf '%s\n' "version=v0.0.1 commit=$commit shim=$shim arch=$(uname -m) native=0" >"$stamp"
	run
	check "a library built from the pinned version is kept" "$status" "0"
	contains "the second build is skipped" "$out" "skipping the build"
	check "the kept library is untouched" "$(cat "$project/Assets/Plugins/Meshopt/$os/$lib")" "built"

	# 置き場所を替えたら、そこにライブラリが無いので作り直そうとする
	if command -v git >/dev/null 2>&1 && command -v cmake >/dev/null 2>&1; then
		run --library-dir "$work/elsewhere"
		check "another library place is built" "$status" "1"
		contains "another library place fetches the pinned version" "$out" "could not fetch meshoptimizer v0.0.1 from $work/no-repo"

		# --native で作ったものは、--native でない印とは別のものとして作り直す
		run --native
		check "a native build is not the kept one" "$status" "1"
		contains "a native build fetches the pinned version" "$out" "could not fetch meshoptimizer v0.0.1"
	fi

	# 印の版が違えば作り直そうとし、取ってこられなければ止まる
	printf '%s\n' "version=v0.0.0 commit=x shim=$shim arch=$(uname -m) native=0" >"$stamp"
	if command -v git >/dev/null 2>&1 && command -v cmake >/dev/null 2>&1; then
		run
		check "another version is rebuilt" "$status" "1"
		contains "the rebuild fetches the pinned version" "$out" "could not fetch meshoptimizer v0.0.1"
		check "a failed rebuild keeps the old library" "$(cat "$project/Assets/Plugins/Meshopt/$os/$lib")" "built"

		# commit が空の表では、印があっても飛ばさず、取ってきたタグのコミットを出して止まる
		upstream="$work/upstream"
		git init --quiet "$upstream"
		git -C "$upstream" -c user.name=t -c user.email=t@example.invalid commit --quiet --allow-empty -m init
		git -C "$upstream" tag v0.0.1
		tagged="$(git -C "$upstream" rev-parse HEAD)"
		printf 'version v0.0.1\ncommit\n' >"$work/nocommit.lock"
		printf '%s\n' "version=v0.0.1 commit= shim=$shim arch=$(uname -m) native=0" >"$stamp"
		status=0
		out="$(cd "$project" && MESHOPT_LOCK="$work/nocommit.lock" MESHOPT_REPO="$upstream" sh "$script" 2>&1)" || status=$?
		check "a table without a commit fails" "$status" "1"
		contains "a table without a commit shows the tag's commit" "$out" "the tag points at $tagged"

		# 表の commit とタグのコミットが違えば、ビルドせずに止まる
		status=0
		out="$(cd "$project" && MESHOPT_LOCK="$lock" MESHOPT_REPO="$upstream" sh "$script" 2>&1)" || status=$?
		check "a moved tag fails" "$status" "1"
		contains "a moved tag names both commits" "$out" "is commit $tagged, but $lock pins $commit"
	fi
fi

exit "$fail"
