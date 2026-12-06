#!/bin/sh
# whisper.cpp の認識器 (WhisperSpeechRecognizer) が読むネイティブのライブラリとモデルを、Unity プロジェクトに置く。
#   whisper.sh [<size>]            今の OS 向けに whisper.cpp を whisper/whisper.lock の版でビルドし、ggml-<size>.bin (既定 small) を落とす
#   --project <dir>                Unity プロジェクトの根 (既定は今いる所)
#   --library-dir <dir>            ライブラリの置き場所 (既定 <project>/Assets/Plugins/Whisper/<OS>)
#   --model-dir <dir>              モデルの置き場所 (既定 <project>/Assets/StreamingAssets/Whisper)
#   --model-only                   ライブラリを作らず、モデルだけを置く
#   --native                       今の CPU だけで動く速い命令でビルドする (配るビルドには使わない)
# 2 度目からは、同じ版で作ったライブラリと、ハッシュの合うモデルがあれば作り直さない。
# 作業の場所は <project>/Library/Whisper。WHISPER_LOCK・WHISPER_REPO・WHISPER_MODEL_URL で版の表・取ってくる先を替えられる。
set -eu

here="$(cd "$(dirname "$0")" && pwd)"
shim="$here/whisper"
lock="${WHISPER_LOCK:-$shim/whisper.lock}"
repo="${WHISPER_REPO:-https://github.com/ggml-org/whisper.cpp.git}"
model_url="${WHISPER_MODEL_URL:-https://huggingface.co/ggerganov/whisper.cpp/resolve/main}"

log() { printf 'whisper: %s\n' "$*"; }
die() {
	printf 'whisper: %s\n' "$*" >&2
	exit 1
}

size=small
project="$PWD"
library_dir=""
model_dir=""
model_only=0
native=0
while [ $# -gt 0 ]; do
	case "$1" in
	-h | --help)
		sed -n '2,10p' "$0" | sed 's/^# \{0,1\}//'
		exit 0
		;;
	--project | --library-dir | --model-dir)
		[ $# -ge 2 ] && [ -n "$2" ] || die "$1 needs a directory"
		case "$1" in
		--project) project="$2" ;;
		--library-dir) library_dir="$2" ;;
		--model-dir) model_dir="$2" ;;
		esac
		shift 2
		;;
	--model-only)
		model_only=1
		shift
		;;
	--native)
		native=1
		shift
		;;
	-*) die "unknown option $1 (see --help)" ;;
	*)
		size="$1"
		shift
		;;
	esac
done

[ -f "$lock" ] || die "no version table at $lock"
[ -d "$project/Assets" ] || die "$project is not a Unity project (no Assets folder); pass --project <dir>"
project="$(cd "$project" && pwd)"

case "$(uname -s)" in
Darwin)
	os=macOS
	lib=libgamekit_whisper.dylib
	;;
Linux)
	os=Linux
	lib=libgamekit_whisper.so
	;;
MINGW* | MSYS* | CYGWIN*)
	os=Windows
	lib=gamekit_whisper.dll
	;;
*) die "$(uname -s) is not supported; build whisper.cpp yourself and place the library by hand" ;;
esac
arch="$(uname -m)"

library_dir="${library_dir:-$project/Assets/Plugins/Whisper/$os}"
model_dir="${model_dir:-$project/Assets/StreamingAssets/Whisper}"
work="$project/Library/Whisper"
mkdir -p "$work"

sha1_stream() {
	if command -v sha1sum >/dev/null 2>&1; then
		sha1sum | awk '{ print $1 }'
	elif command -v shasum >/dev/null 2>&1; then
		shasum -a 1 | awk '{ print $1 }'
	elif command -v openssl >/dev/null 2>&1; then
		openssl dgst -sha1 | awk '{ print $NF }'
	else
		die "needs sha1sum, shasum or openssl to check the hashes"
	fi
}

sha1_of() {
	sha1_stream <"$1"
}

lock_value() {
	awk -v key="$1" '$1 == key { print $2; exit }' "$lock"
}

need() {
	command -v "$1" >/dev/null 2>&1 || die "$1 is not installed; $2"
}

place_model() {
	expected="$(awk -v s="$size" '$1 == "model" && $2 == s { print $3; exit }' "$lock")"
	if [ -z "$expected" ]; then
		die "unknown model size '$size'; choose one of:$(awk '$1 == "model" { printf " %s", $2 }' "$lock")"
	fi

	name="ggml-$size.bin"
	target="$model_dir/$name"
	if [ -f "$target" ] && [ "$(sha1_of "$target")" = "$expected" ]; then
		log "model $target is in place (sha1 $expected); skipping the download"
		return
	fi

	need curl "install curl to download the model"
	# 落とし途中のファイルを Unity が Assets に取り込まないよう、Library で落としてから移す
	part="$work/$name.part"
	rm -f "$part"
	log "downloading $name from $model_url"
	if ! curl -fL --retry 3 -o "$part" "$model_url/$name"; then
		rm -f "$part"
		die "could not download $model_url/$name"
	fi

	actual="$(sha1_of "$part")"
	if [ "$actual" != "$expected" ]; then
		rm -f "$part"
		die "$name has sha1 $actual but $lock expects $expected; not placed"
	fi

	mkdir -p "$model_dir"
	mv -f "$part" "$target"
	log "placed $target (sha1 $actual)"
}

fetch_source() {
	src="$work/whisper.cpp-$version"
	if [ ! -d "$src/.git" ]; then
		rm -rf "$src"
		log "fetching whisper.cpp $version from $repo"
		git clone --quiet --depth 1 --branch "$version" -c advice.detachedHead=false "$repo" "$src" \
			|| die "could not fetch whisper.cpp $version from $repo"
	fi

	got="$(git -C "$src" rev-parse "$version^{commit}" 2>/dev/null)" || die "$src has no tag $version; delete it to fetch again"
	head="$(git -C "$src" rev-parse HEAD)"
	[ "$got" = "$head" ] || die "$src is not checked out at $version; delete it to fetch again"
	[ -z "$(git -C "$src" status --porcelain)" ] || die "$src has local changes; delete it to fetch again"
	if [ -z "$commit" ]; then
		# 版を決めた後の初めての取得で、タグが指すコミットを表に書き、以後タグが付け替えられても気付けるようにする
		awk -v c="$got" '$1 == "commit" { print "commit " c; next } { print }' "$lock" >"$lock.tmp"
		mv -f "$lock.tmp" "$lock"
		log "pinned whisper.cpp $version to commit $got in $lock; commit that file"
		commit="$got"
	elif [ "$got" != "$commit" ]; then
		die "whisper.cpp $version is commit $got, but $lock pins $commit; not building"
	fi
}

build_library() {
	version="$(lock_value version)"
	commit="$(lock_value commit)"
	[ -n "$version" ] || die "$lock has no version line"
	shim_sha="$(cat "$shim/CMakeLists.txt" "$shim/gamekit_whisper.c" | sha1_stream)"
	stamp="$work/$os.stamp"
	placed="$library_dir/$lib"
	if [ -n "$commit" ] && [ -f "$placed" ] && [ -f "$stamp" ] \
		&& [ "$(cat "$stamp")" = "version=$version commit=$commit shim=$shim_sha arch=$arch native=$native" ]; then
		log "library $placed is built from whisper.cpp $version ($commit); skipping the build"
		return
	fi

	need git "install git to fetch whisper.cpp"
	need cmake "install CMake 3.15 or later and a C/C++ compiler to build whisper.cpp"
	fetch_source

	build="$work/build-$os-$arch"
	# 配るライブラリが、ビルドした機械より古い CPU で落ちないよう、既定では今の CPU の命令を使わない
	set -- -DWHISPER_SOURCE_DIR="$src" -DCMAKE_BUILD_TYPE=Release -DGGML_OPENMP=OFF -DGGML_NATIVE=OFF
	case "$arch" in
	x86_64 | amd64 | AMD64) set -- "$@" -DGGML_AVX=ON -DGGML_AVX2=ON -DGGML_FMA=ON -DGGML_F16C=ON ;;
	esac
	if [ "$native" = 1 ]; then
		set -- "$@" -DGGML_NATIVE=ON
	fi

	jobs="$(getconf _NPROCESSORS_ONLN 2>/dev/null || sysctl -n hw.ncpu 2>/dev/null || echo 4)"
	log "building $lib from whisper.cpp $version for $os $arch"
	cmake -S "$shim" -B "$build" "$@" >"$work/cmake-configure.log" 2>&1 \
		|| die "cmake could not configure the build; see $work/cmake-configure.log"
	cmake --build "$build" --config Release --target gamekit_whisper -j "$jobs" \
		|| die "the build failed"

	built="$(find "$build" -type f -name "$lib" | head -n 1)"
	[ -n "$built" ] || die "the build made no $lib under $build"
	mkdir -p "$library_dir"
	# 読み込み中のライブラリを上書きすると、開いている Editor が落ちることがあるので、消してから新しいファイルとして置く
	rm -f "$placed" || die "could not replace $placed; close the Unity editor and run again"
	cp "$built" "$placed"
	printf '%s\n' "version=$version commit=$commit shim=$shim_sha arch=$arch native=$native" >"$stamp"
	log "placed $placed"
}

place_model
if [ "$model_only" = 0 ]; then
	build_library
fi
log "done; add WhisperSpeechRecognizer next to VoiceCommandInput and press Play"
