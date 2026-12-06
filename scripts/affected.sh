#!/usr/bin/env bash
# <base> から今の作業ツリーまでに変わったファイル (未追跡の新規ファイルを含む) から、CI の lint と test のどこまでを回すかを決める。
#   scripts/affected.sh <base>       full= test= format= を true か false で 1 行ずつ出す ($GITHUB_OUTPUT にそのまま足せる形)
#   scripts/affected.sh --cs <base>  変わって今もある Assets/kits の下のキットと dotnet の .cs を 1 行ずつ出す (lint.sh --since が書式を見る範囲)
#   scripts/affected.sh --tests <base>  test.sh --since がビルドしてテストする csproj を 1 行ずつ出す。全部なら dotnet/GameKit.slnx の 1 行、test が false なら何も出さない
# full: 全部の検査の前提 (ビルド設定・書式の規則・CI とそのスクリプト) が変わったか、<base> を引けないとき。
# test: dotnet のテストに影響しないと確かなファイル (no_test_effect) の外が変わったとき。full なら true。
# format: .cs が変わったとき。full なら true。
# --tests の範囲: 変わったファイルを取り込むプロジェクト、キットの中のデータならそのキットのプロジェクトと core のテスト (layout_tests)、
# Assets/Samples のリンクなら core のテストを起点に、それらを参照するプロジェクトをたどった全部。
# どのプロジェクトにもキットにも入らないファイル (server-data など) が変わったら全部を回す。
# shellcheck source=scripts/_lib.sh
. "$(dirname "$0")/_lib.sh"

mode=flags
case "${1:-}" in
--cs | --tests)
	mode="${1#--}"
	shift
	;;
esac
base="${1:?usage: scripts/affected.sh [--cs | --tests] <base>}"

# core のテストは全キットの README・package.json・asmdef と、Assets/Samples のサンプルへのリンクを読んで並びを確かめるので、そのどれが変わっても回す。
layout_tests=dotnet/GameKit.Core.Tests/GameKit.Core.Tests.csproj

# dotnet の外から取り込むフォルダは csproj の Compile Include="../../<dir>/**" から引き、プロジェクトを足しても書き直さずに済むようにする。
compile_roots() {
	echo dotnet/
	local csproj
	while IFS= read -r csproj; do
		sed -nE 's#.*Include="\.\./\.\./([^"*]*)\*\*.*#\1#p' "$csproj"
	done < <(git ls-files -- 'dotnet/*.csproj')
}

# 各 csproj が取り込むパスを「csproj<TAB>パス」で 1 行ずつ出す。パスはプロジェクトのフォルダと、Compile Include の先のフォルダかファイル。
project_roots() {
	local csproj
	while IFS= read -r csproj; do
		printf '%s\t%s/\n' "$csproj" "${csproj%/*}"
		sed -nE 's#.*Compile Include="(\.\./[^"*]*).*#\1#p' "$csproj" | sed -E 's#^\.\./\.\./##; s#^\.\./#dotnet/#' | while IFS= read -r root; do
			printf '%s\t%s\n' "$csproj" "$root"
		done
	done < <(git ls-files -- 'dotnet/*.csproj')
}

# 「参照される csproj<TAB>参照する csproj」を 1 行ずつ出す。
project_references() {
	local csproj
	while IFS= read -r csproj; do
		sed -nE 's#.*ProjectReference Include="\.\./([^"]+)".*#dotnet/\1#p' "$csproj" | while IFS= read -r ref; do
			printf '%s\t%s\n' "$ref" "$csproj"
		done
	done < <(git ls-files -- 'dotnet/*.csproj')
}

# テストはリポジトリのあちこちの JSON・.asset・dll を読むので、読むものを並べるのではなく、読まないと確かなものだけを並べる。
# ビルドに入らない .cs (と、その .cs.meta) と、文書・CI の設定・スクリプト。キットとプロジェクトの中の .md はテストが手順を照らし合わせて読むので外さない。
no_test_effect() {
	local root
	case "$1" in
	Assets/kits/*.md | dotnet/*.md) return 1 ;;
	*.md | docs/* | .github/* | scripts/*) return 0 ;;
	*.cs | *.cs.meta)
		while IFS= read -r root; do
			case "$1" in "$root"*) return 1 ;; esac
		done <<<"$roots"
		return 0
		;;
	esac
	return 1
}

is_full() {
	case "$1" in
	.editorconfig | */.editorconfig | global.json | */global.json | Directory.Build.* | */Directory.Build.* | \
		dotnet/*.props | dotnet/*.slnx | dotnet/*.csproj | mise.toml | .mise/* | .github/workflows/ci.yml | \
		scripts/_lib.sh | scripts/affected.sh | scripts/install.sh | scripts/lint.sh | scripts/test.sh)
		return 0
		;;
	esac
	return 1
}

# 消したファイルもビルドを変えるので、改名は消した側と足した側の 2 つのパスとして数える。
if ! changed="$(git -c core.quotepath=off diff --name-only --no-renames "$base" -- 2>/dev/null)"; then
	case "$mode" in
	flags) printf 'full=true\ntest=true\nformat=true\n' ;;
	tests) echo dotnet/GameKit.slnx ;;
	esac
	exit 0
fi
changed="$(
	printf '%s\n' "$changed"
	git -c core.quotepath=off ls-files --others --exclude-standard
)"

if [ "$mode" = cs ]; then
	printf '%s\n' "$changed" | while IFS= read -r path; do
		case "$path" in
		Assets/kits/*.cs | dotnet/*.cs)
			if [ -f "$path" ]; then printf "%s\n" "$path"; fi
			;;
		esac
	done
	exit 0
fi

roots="$(compile_roots)"

if [ "$mode" = tests ]; then
	tmp="$(mktemp -d)"
	trap 'rm -rf "$tmp"' EXIT
	git ls-files -- 'dotnet/*.csproj' | LC_ALL=C sort >"$tmp/all"
	project_roots >"$tmp/roots"
	project_references >"$tmp/references"
	: >"$tmp/seeds"
	whole=false
	while IFS= read -r path; do
		[ -n "$path" ] || continue
		if is_full "$path"; then
			whole=true
			break
		fi
		no_test_effect "$path" && continue
		owners="$(awk -F '\t' -v p="$path" 'index(p, $2) == 1 { print $1 }' "$tmp/roots")"
		if [ -n "$owners" ]; then
			printf '%s\n' "$owners" >>"$tmp/seeds"
			# キットの asmdef は Compile Include の先にもあり、core のテストがその references を読むので、持ち主が見つかっても起点に足す。
			case "$path" in Assets/kits/*) printf '%s\n' "$layout_tests" >>"$tmp/seeds" ;; esac
			continue
		fi
		case "$path" in
		Assets/kits/*/*)
			kit="${path#Assets/kits/}"
			kit="Assets/kits/${kit%%/*}/"
			awk -F '\t' -v k="$kit" 'index($2, k) == 1 { print $1 }' "$tmp/roots" >>"$tmp/seeds"
			printf '%s\n' "$layout_tests" >>"$tmp/seeds"
			;;
		Assets/Samples/*)
			printf '%s\n' "$layout_tests" >>"$tmp/seeds"
			;;
		*)
			whole=true
			break
			;;
		esac
	done <<<"$changed"
	[ -s "$tmp/seeds" ] || [ "$whole" = true ] || exit 0
	selected="$(awk -F '\t' '
		FILENAME == ARGV[1] { users[$1] = users[$1] " " $2; next }
		NF { if (!($1 in seen)) { seen[$1] = 1; queue[++n] = $1 } }
		END {
			for (i = 1; i <= n; i++) {
				m = split(users[queue[i]], next_, " ")
				for (j = 1; j <= m; j++) if (!(next_[j] in seen)) { seen[next_[j]] = 1; queue[++n] = next_[j] }
			}
			for (p in seen) print p
		}' "$tmp/references" "$tmp/seeds" | LC_ALL=C sort | LC_ALL=C comm -12 - "$tmp/all")"
	if [ "$whole" = true ] || [ "$selected" = "$(cat "$tmp/all")" ]; then
		echo dotnet/GameKit.slnx
	else
		printf '%s\n' "$selected"
	fi
	exit 0
fi

full=false test=false format=false
while IFS= read -r path; do
	[ -n "$path" ] || continue
	if is_full "$path"; then full=true; fi
	case "$path" in *.cs) format=true ;; esac
	if ! no_test_effect "$path"; then test=true; fi
done <<<"$changed"

if [ "$full" = true ]; then
	test=true format=true
fi
printf 'full=%s\ntest=%s\nformat=%s\n' "$full" "$test" "$format"
