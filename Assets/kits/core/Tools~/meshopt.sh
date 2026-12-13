#!/bin/sh
# GameKit.Mesh (MeshLodBuilder) が読む meshoptimizer のネイティブのライブラリを、Unity プロジェクトに置く。
#   meshopt.sh                     今の OS 向けに meshoptimizer を meshopt/meshopt.lock の版でビルドする
#   --project <dir>                Unity プロジェクトの根 (既定は今いる所)
#   --library-dir <dir>            ライブラリの置き場所 (既定 <project>/Assets/Plugins/Meshopt/<OS>)
#   --native                       今の CPU だけで動く速い命令でビルドする (配るビルドには使わない)
# 2 度目からは、同じ版で作ったライブラリがあれば作り直さない。
# 作業の場所は <project>/Library/Meshopt。MESHOPT_LOCK・MESHOPT_REPO で版の表・取ってくる先を替えられる。
set -eu

here="$(cd "$(dirname "$0")" && pwd)"
shim="$here/meshopt"
lock="${MESHOPT_LOCK:-$shim/meshopt.lock}"
repo="${MESHOPT_REPO:-https://github.com/zeux/meshoptimizer.git}"

log() { printf 'meshopt: %s\n' "$*"; }
die() {
	printf 'meshopt: %s\n' "$*" >&2
	exit 1
}

project="$PWD"
library_dir=""
native=0
while [ $# -gt 0 ]; do
	case "$1" in
	-h | --help)
		sed -n '2,8p' "$0" | sed 's/^# \{0,1\}//'
		exit 0
		;;
	--project | --library-dir)
		[ $# -ge 2 ] && [ -n "$2" ] || die "$1 needs a directory"
		case "$1" in
		--project) project="$2" ;;
		--library-dir) library_dir="$2" ;;
		esac
		shift 2
		;;
	--native)
		native=1
		shift
		;;
	-*) die "unknown option $1 (see --help)" ;;
	*) die "unexpected argument $1 (see --help)" ;;
	esac
done

[ -f "$lock" ] || die "no version table at $lock"
[ -d "$project/Assets" ] || die "$project is not a Unity project (no Assets folder); pass --project <dir>"
project="$(cd "$project" && pwd)"

case "$(uname -s)" in
Darwin)
	os=macOS
	lib=libgamekit_meshopt.dylib
	;;
Linux)
	os=Linux
	lib=libgamekit_meshopt.so
	;;
MINGW* | MSYS* | CYGWIN*)
	os=Windows
	lib=gamekit_meshopt.dll
	;;
*) die "$(uname -s) is not supported; build meshoptimizer yourself and place the library by hand" ;;
esac
arch="$(uname -m)"

library_dir="${library_dir:-$project/Assets/Plugins/Meshopt/$os}"
work="$project/Library/Meshopt"
mkdir -p "$work"

sha1_stream() {
	if command -v sha1sum >/dev/null 2>&1; then
		sha1sum | awk '{ print $1 }'
	elif command -v shasum >/dev/null 2>&1; then
		shasum -a 1 | awk '{ print $1 }'
	elif command -v openssl >/dev/null 2>&1; then
		openssl dgst -sha1 | awk '{ print $NF }'
	else
		die "needs sha1sum, shasum or openssl to check the build"
	fi
}

lock_value() {
	awk -v key="$1" '$1 == key { print $2; exit }' "$lock"
}

need() {
	command -v "$1" >/dev/null 2>&1 || die "$1 is not installed; $2"
}

fetch_source() {
	src="$work/meshoptimizer-$version"
	if [ ! -d "$src/.git" ]; then
		rm -rf "$src"
		log "fetching meshoptimizer $version from $repo"
		git clone --quiet --depth 1 --branch "$version" -c advice.detachedHead=false "$repo" "$src" \
			|| die "could not fetch meshoptimizer $version from $repo"
	fi

	got="$(git -C "$src" rev-parse "$version^{commit}" 2>/dev/null)" || die "$src has no tag $version; delete it to fetch again"
	head="$(git -C "$src" rev-parse HEAD)"
	[ "$got" = "$head" ] || die "$src is not checked out at $version; delete it to fetch again"
	[ -z "$(git -C "$src" status --porcelain)" ] || die "$src has local changes; delete it to fetch again"
	# 空の commit を取得結果で埋めると、付け替えられたタグをそのまま信じてしまうため、空なら止めて確かめる値だけを出す
	[ -n "$commit" ] || die "$lock has no commit for meshoptimizer $version; the tag points at $got, check it on $repo and write it on the commit line"
	if [ "$got" != "$commit" ]; then
		die "meshoptimizer $version is commit $got, but $lock pins $commit; not building"
	fi
}

version="$(lock_value version)"
commit="$(lock_value commit)"
[ -n "$version" ] || die "$lock has no version line"
shim_sha="$(cat "$shim/CMakeLists.txt" "$shim/gamekit_meshopt.c" | sha1_stream)"
stamp="$work/$os.stamp"
placed="$library_dir/$lib"
expected_stamp="version=$version commit=$commit shim=$shim_sha arch=$arch native=$native"
if [ -n "$commit" ] && [ -f "$placed" ] && [ -f "$stamp" ] && [ "$(cat "$stamp")" = "$expected_stamp" ]; then
	log "library $placed is built from meshoptimizer $version ($commit); skipping the build"
	exit 0
fi

need git "install git to fetch meshoptimizer"
need cmake "install CMake 3.15 or later and a C/C++ compiler to build meshoptimizer"
fetch_source

build="$work/build-$os-$arch"
set -- -DMESHOPT_SOURCE_DIR="$src" -DCMAKE_BUILD_TYPE=Release
if [ "$native" = 1 ]; then
	case "$os" in
	Windows) ;;
	*) set -- "$@" -DCMAKE_C_FLAGS=-march=native -DCMAKE_CXX_FLAGS=-march=native ;;
	esac
fi

jobs="$(getconf _NPROCESSORS_ONLN 2>/dev/null || sysctl -n hw.ncpu 2>/dev/null || echo 4)"
log "building $lib from meshoptimizer $version for $os $arch"
cmake -S "$shim" -B "$build" "$@" >"$work/cmake-configure.log" 2>&1 \
	|| die "cmake could not configure the build; see $work/cmake-configure.log"
cmake --build "$build" --config Release --target gamekit_meshopt -j "$jobs" \
	|| die "the build failed"

built="$(find "$build" -type f -name "$lib" | head -n 1)"
[ -n "$built" ] || die "the build made no $lib under $build"
mkdir -p "$library_dir"
# 読み込み中のライブラリを上書きすると、開いている Editor が落ちることがあるので、消してから新しいファイルとして置く
rm -f "$placed" || die "could not replace $placed; close the Unity editor and run again"
cp "$built" "$placed"
printf '%s\n' "$expected_stamp" >"$stamp"
log "placed $placed"
log "done; select a mesh and use Assets/Game Kit/Mesh/Create LODs (restart the Unity editor if it already loaded an older library)"
