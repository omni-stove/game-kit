#!/bin/sh
# Assets/kits/core/Tools~/gamekit のテスト。一時ディレクトリに、土台をパッケージのキャッシュに、ジャンルのキットを Packages に
# 埋め込んだ Unity プロジェクトを作って読ませる。
set -eu
cd "$(dirname "$0")/.."
script="$PWD/Assets/kits/core/Tools~/gamekit"
work="$(mktemp -d)"
# 入口はプロジェクトの外から呼んだときも確かめるので、プロジェクトとは別の所に置く
bin="$(mktemp -d)"
trap 'rm -rf "$work" "$bin"' EXIT
fail=0

check() {
	if [ "$2" != "$3" ]; then
		printf 'FAIL %s: got\n%s\nexpected\n%s\n' "$1" "$2" "$3"
		fail=1
	fi
}

# $1 以降を gamekit に渡し、標準出力を $out、終了コードを $status に入れる
run() {
	status=0
	out="$(GAMEKIT_ROOT="$work" sh "$script" "$@" 2>"$work/err")" || status=$?
}

base="$work/Library/PackageCache/com.omnistove.game-kit@1a2b"
arena="$work/Packages/com.omnistove.game-kit.arena"
stale="$work/Library/PackageCache/com.omnistove.game-kit.arena@3c4d"
other="$work/Library/PackageCache/com.unity.other@5e6f"
mkdir -p "$base/Scripts/Core" "$base/Scripts/Editor" "$base/Scripts/Tests" "$base/Samples~/Demo/Scripts" "$base/Tools~" \
	"$arena/Scripts/Runtime" "$stale/Scripts/Runtime" "$other/Scripts" "$work/Assets/Game"
echo '{ "dependencies": {} }' >"$work/Packages/manifest.json"
cp "$script" "$base/Tools~/gamekit"
cat >"$base/package.json" <<'EOF'
{ "name": "com.omnistove.game-kit", "displayName": "Base Kit", "version": "1.0.0" }
EOF
cat >"$arena/package.json" <<'EOF'
{ "name": "com.omnistove.game-kit.arena", "displayName": "Arena Kit", "version": "0.1.0" }
EOF
cat >"$stale/package.json" <<'EOF'
{ "name": "com.omnistove.game-kit.arena", "displayName": "Cached Arena Kit", "version": "0.0.1" }
EOF
echo '{ "name": "Arena.Runtime" }' >"$stale/Scripts/Runtime/Arena.Runtime.asmdef"
printf 'namespace Arena.Runtime\n{\n    public sealed class Cached\n    {\n        public void Go() { }\n    }\n}\n' >"$stale/Scripts/Runtime/Cached.cs"
echo '{ "name": "com.unity.other", "displayName": "Other" }' >"$other/package.json"
echo '{ "name": "Other" }' >"$other/Scripts/Other.asmdef"
printf 'namespace Other\n{\n    public sealed class Thing\n    {\n        public void Go() { }\n    }\n}\n' >"$other/Scripts/Thing.cs"
echo '{ "name": "Base.Core", "references": [] }' >"$base/Scripts/Core/Base.Core.asmdef"
echo '{ "name": "Base.Editor", "references": ["Base.Core"], "includePlatforms": ["Editor"] }' >"$base/Scripts/Editor/Base.Editor.asmdef"
echo '{ "name": "Base.Core.Tests", "references": ["Base.Core"] }' >"$base/Scripts/Tests/Base.Core.Tests.asmdef"
echo '{ "name": "Arena.Runtime", "references": ["Base.Core", "Unity.InputSystem"] }' >"$arena/Scripts/Runtime/Arena.Runtime.asmdef"

cat >"$base/Scripts/Core/Health.cs" <<'EOF'
using System;

namespace Base.Core
{
    // public int NotAMember; はコメントなので載らない
    public sealed class Health : IDisposable
    {
        public const string LogTag = "[Health]";
        public const string Format = "[Health {x}]";
        private int _current;

        public Health(int max)
        {
            Max = max;
        }

        public event Action<int> Changed;

        public int Max { get; private set; }

        public int Shield { get; set; }

        public bool IsDead => _current <= 0;

        public int Damage(
            int amount,
            bool critical = false)
        {
            var text = "{ not a brace";
            return amount;
        }

        private void Heal() { }

        public void Dispose() { }

        public override string ToString() => "health";

        public override int GetHashCode() => 0;

        public enum Kind
        {
            Flesh,
            Armor = 2,
        }

        internal sealed class Cache
        {
            public int Hidden;
        }
    }

    internal static class Secret
    {
        public static void Leak() { }
    }
}
EOF
cat >"$base/Scripts/Core/HealthLog.cs" <<'EOF'
namespace Base.Core
{
    public struct HealthLog
    {
        public HealthLog(int count)
        {
            Count = count;
        }

        public int Count;
        public float Total = 1.5f;
    }
}
EOF
cat >"$base/Scripts/Editor/HealthBuilder.cs" <<'EOF'
namespace Base.Editor
{
    public static class HealthBuilder
    {
        public static void Build() { }
    }
}
EOF
cat >"$base/Scripts/Tests/HealthTests.cs" <<'EOF'
namespace Base.Core.Tests
{
    public sealed class HealthTests { }
}
EOF
cat >"$base/Samples~/Demo/Scripts/DemoHealth.cs" <<'EOF'
namespace Demo
{
    public sealed class DemoHealth { }
}
EOF
cat >"$arena/Scripts/Runtime/ArenaBootstrap.cs" <<'EOF'
using Base.Core;
using UnityEngine;

namespace Arena.Runtime
{
    public interface IArenaRule
    {
        bool Allows(Health health);

        int Rounds { get; }
    }

    public sealed class ArenaBootstrap : MonoBehaviour
    {
        [SerializeField]
        private TextAsset _rules;

        [SerializeField] private GameObject _arena;

        [Tooltip("seconds"), SerializeField]
        private float _delay = 2f;

        private AudioSource _audio;

        public Health Player { get; private set; }

        protected virtual void Begin() { }

        private protected void Hidden() { }
    }

}

namespace Arena.Extra
{
    public sealed class Pool<T>
    {
        public T Take() => default;
    }
}
EOF

run
check "no argument exits 0" "$status" "0"
check "no argument lists every kit package, the embedded one over the cached one, and no other package" "$out" "arena	Arena Kit
core	Base Kit"

run core
check "a genre lists only its types with methods to call under their namespace, not enums, data or editor, test and sample code" "$out" "Base.Core
  Health"

run Health HealthLog
check "types show their kind, base and public members in source order, without read-only accessors, ToString, GetHashCode, LogTag or an asmdef named as the namespace" "$out" "class Base.Core.Health : IDisposable
  const string Format = \"[Health {x}]\"
  Health(int max)
  event Action<int> Changed
  int Max
  int Shield { get; set; }
  bool IsDead
  int Damage(int amount, bool critical = false)
  void Dispose()

struct Base.Core.HealthLog
  HealthLog(int count)
  int Count
  float Total"

run Base.Core.Health.Kind
check "a nested type by its full name shows enum values" "$out" "enum Base.Core.Health.Kind
  Flesh
  Armor = 2"

run ArenaBootstrap
check "a MonoBehaviour shows its [SerializeField] fields and protected members, not other private ones" "$out" "class Arena.Runtime.ArenaBootstrap : MonoBehaviour
  [SerializeField] TextAsset _rules
  [SerializeField] GameObject _arena
  [SerializeField] float _delay
  Health Player
  protected virtual void Begin()"

run IArenaRule Pool
check "a generic type is found without its type arguments, in the order asked, with its asmdef when it differs from the namespace" "$(printf '%s\n' "$out" | grep -v '^ ' | grep .)" "interface Arena.Runtime.IArenaRule
class Arena.Extra.Pool<T>  (asmdef Arena.Runtime)"

run core Nope
check "a genre with another name is read as type names" "$status" "1"
check "an unknown name is reported" "$(cat "$work/err")" "gamekit: no genre or type named core
gamekit: no genre or type named Nope"

run Health.Kind --json
check "--json prints the types as JSON" "$(printf '%s' "$out" | jq -c '{scope, types: [.types[] | {fullName, kit, module, kind, members}], unknown}')" \
	'{"scope":"types","types":[{"fullName":"Base.Core.Health.Kind","kit":"core","module":"Base.Core","kind":"enum","members":["Flesh","Armor = 2"]}],"unknown":[]}'

run --json arena
check "--json with a genre gives its type names" "$(printf '%s' "$out" | jq -c .)" \
	'{"scope":"genre","genre":"arena","namespaces":[{"namespace":"Arena.Extra","types":["Pool<T>"]},{"namespace":"Arena.Runtime","types":["ArenaBootstrap"]}]}'

status=0
out="$(cd "$work/Assets/Game" && sh "$script" core 2>&1)" || status=$?
check "without GAMEKIT_ROOT it finds the project above the current directory" "$status:$out" "0:Base.Core
  Health"

status=0
out="$(cd "$work/Packages" && sh "$script" install "$bin" 2>&1)" || status=$?
check "install puts the entry point in the given directory and warns when it is not on PATH" "$status:$out" "0:gamekit: installed $bin/gamekit
gamekit: $bin is not on PATH; add it to call gamekit"

status=0
out="$(cd "$work/Assets/Game" && PATH="$bin:$PATH" gamekit Pool 2>&1)" || status=$?
check "the entry point runs the gamekit of the project's Game Kit package" "$status:$out" "0:class Arena.Extra.Pool<T>  (asmdef Arena.Runtime)
  T Take()"

status=0
out="$(cd "$bin" && PATH="$bin:$PATH" gamekit 2>&1)" || status=$?
check "the entry point outside a Unity project exits 1" "$status:$out" "1:gamekit: not inside a Unity project (no Packages/manifest.json above $bin)"

run --bogus
check "an unknown option exits 2" "$status" "2"

[ "$fail" = 0 ] && echo "gamekit-test: all passed"
exit "$fail"
