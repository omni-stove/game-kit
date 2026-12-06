#!/usr/bin/env bash
# Unity 非依存の C# ユニットテスト (dotnet/Shooter.Core.Tests) を走らせる。
# --since <base> を付けると、<base> からの変更が及ぶプロジェクト (scripts/affected.sh --tests) だけをビルドしてテストし、及ぶものが無ければ何もせずに終わる。
# 全て通れば何も出さず、落ちたときだけビルドエラーと失敗したテスト (メッセージとスタック) を出して 1 で終わる。
# shellcheck source=scripts/_lib.sh
. "$(dirname "$0")/_lib.sh"

target=dotnet/GameKit.slnx
if [ "${1:-}" = "--since" ]; then
	projects="$(bash scripts/affected.sh --tests "${2:?--since には比べる先のコミットを渡す}")"
	[ -n "$projects" ] || exit 0
	if [ "$projects" != "$target" ]; then
		work="$(mktemp -d)"
		trap 'rm -rf "$work"' EXIT
		target="$work/affected.slnx"
		{
			echo '<Solution>'
			printf '%s\n' "$projects" | while IFS= read -r csproj; do
				printf '  <Project Path="%s/%s" />\n' "$PWD" "$csproj"
			done
			echo '</Solution>'
		} >"$target"
	fi
fi

if ! out="$(dotnet test "$target" -v q --nologo --logger 'console;verbosity=normal' 2>&1)"; then
	# 失敗したテストのブロックは "  Failed <name>" から次のテスト結果か集計までで、ビルドエラーは 1 行ずつ出る。
	printf '%s\n' "$out" | awk '
		/^  Failed / { block = 1 }
		/^  (Passed|Skipped) |^Test Run |^[0-9]+\)/ { block = 0 }
		block && NF || / error [A-Z]+[0-9]+: / { print }
	' | problems >&2
	exit 1
fi
