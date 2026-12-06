#!/bin/sh
# Assets/kits/core/Tools~/whisper.sh のテスト。一時ディレクトリの Unity プロジェクトに、作った版の表と手元のモデルで置かせる。
# ネットにもつながず、whisper.cpp もビルドしない。
set -eu
cd "$(dirname "$0")/.."
tools="$PWD/Assets/kits/core/Tools~"
script="$tools/whisper.sh"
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

project="$work/Game"
mkdir -p "$project/Assets" "$work/models"
printf 'fake model\n' >"$work/models/ggml-tiny.bin"
printf 'another model\n' >"$work/models/ggml-base.bin"
good="$(sha1 <"$work/models/ggml-tiny.bin")"
lock="$work/whisper.lock"
cat >"$lock" <<EOF
version v0.0.1
commit 0123456789abcdef0123456789abcdef01234567
model tiny $good
model base 0000000000000000000000000000000000000000
EOF

# $1 以降を whisper.sh に渡し、標準出力と標準エラーを $out、終了コードを $status に入れる
run() {
	status=0
	out="$(cd "$project" && WHISPER_LOCK="$lock" WHISPER_MODEL_URL="file://$work/models" WHISPER_REPO="$work/no-repo" sh "$script" "$@" 2>&1)" \
		|| status=$?
}

run --bogus
check "an unknown option fails" "$status" "1"
contains "an unknown option is named" "$out" "unknown option --bogus"

status=0
out="$(cd "$work" && WHISPER_LOCK="$lock" sh "$script" tiny --model-only 2>&1)" || status=$?
check "outside a Unity project it fails" "$status" "1"
contains "outside a Unity project it says so" "$out" "is not a Unity project"

run huge --model-only
check "an unknown size fails" "$status" "1"
contains "an unknown size lists the sizes" "$out" "choose one of: tiny base"

run tiny --model-only
check "a model with the pinned hash is placed" "$status" "0"
check "the placed model is the downloaded one" "$(cat "$project/Assets/StreamingAssets/Whisper/ggml-tiny.bin" 2>/dev/null)" "fake model"
contains "the download is logged" "$out" "placed $project/Assets/StreamingAssets/Whisper/ggml-tiny.bin"

run tiny --model-only
check "the second run succeeds" "$status" "0"
contains "the second run skips the download" "$out" "skipping the download"

run base --model-only
check "a model with another hash fails" "$status" "1"
contains "the mismatch names both hashes" "$out" "expects 0000000000000000000000000000000000000000"
check "a mismatching model is not placed" "$(ls "$project/Assets/StreamingAssets/Whisper")" "ggml-tiny.bin"
check "no partial download is left" "$(ls "$project/Library/Whisper" | grep -c '\.part$' || true)" "0"

run tiny --model-only --model-dir "$work/elsewhere"
check "the model place can be changed" "$(cat "$work/elsewhere/ggml-tiny.bin" 2>/dev/null)" "fake model"

case "$(uname -s)" in
Darwin) os=macOS lib=libgamekit_whisper.dylib ;;
Linux) os=Linux lib=libgamekit_whisper.so ;;
*) os="" lib="" ;;
esac
if [ -n "$os" ]; then
	# 同じ版で作った印とライブラリがあれば、git も cmake も使わずに終わる
	mkdir -p "$project/Assets/Plugins/Whisper/$os"
	printf 'built\n' >"$project/Assets/Plugins/Whisper/$os/$lib"
	shim="$(cat "$tools/whisper/CMakeLists.txt" "$tools/whisper/gamekit_whisper.c" | sha1)"
	printf '%s\n' "version=v0.0.1 commit=0123456789abcdef0123456789abcdef01234567 shim=$shim arch=$(uname -m) native=0" \
		>"$project/Library/Whisper/$os.stamp"
	run tiny
	check "a library built from the pinned version is kept" "$status" "0"
	contains "the second build is skipped" "$out" "skipping the build"
	check "the kept library is untouched" "$(cat "$project/Assets/Plugins/Whisper/$os/$lib")" "built"

	# 印の版が違えば作り直そうとし、取ってこられなければ止まる
	printf '%s\n' "version=v0.0.0 commit=x shim=$shim arch=$(uname -m) native=0" >"$project/Library/Whisper/$os.stamp"
	if command -v git >/dev/null 2>&1 && command -v cmake >/dev/null 2>&1; then
		run tiny
		check "another version is rebuilt" "$status" "1"
		contains "the rebuild fetches the pinned version" "$out" "could not fetch whisper.cpp v0.0.1"
	fi
fi

exit "$fail"
