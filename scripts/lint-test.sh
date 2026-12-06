#!/usr/bin/env bash
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
fail=0

# lint.sh は _lib.sh でリポジトリの根に移るので、本物のリポジトリを汚さないよう使い捨ての git リポジトリに置いて走らせる。
mkdir -p "$work/scripts" "$work/Assets/kits/shooter/Samples~/Demo" "$work/dotnet/Server" "$work/Other"
cp "$here/lint.sh" "$here/_lib.sh" "$work/scripts/"
cd "$work"
git init -q -b main
git config user.email test@example.com
git config user.name test

check() {
	if [ "$2" != "$3" ]; then
		printf 'FAIL %s\n--- expected\n%s\n--- actual\n%s\n' "$1" "$2" "$3"
		fail=1
	fi
}

cat >Assets/kits/shooter/Ok.cs <<'EOF2'
namespace N
{
    // 順に初期化されるので先に置く。
    public class Ok
    {
        public string S = "a///b"; // 行末の // は見ない
    }
}
EOF2
git add . && git commit -qm ok

out="$(bash scripts/lint.sh --comments 2>&1)" && rc=0 || rc=$?
check "// だけなら通る" "0:" "$rc:$out"

cat >Assets/kits/shooter/Samples~/Demo/A.cs <<'EOF2'
namespace N
{
    /// <summary>x</summary>
    public class A
    {
    }
}
EOF2
printf '\357\273\277/// <summary>y</summary>\nclass B {}\n' >dotnet/Server/B.cs
printf '/// <summary>z</summary>\nclass C {}\n' >Other/C.cs
git add Assets/kits/shooter/Samples~/Demo/A.cs Other/C.cs
cat >Assets/kits/shooter/New.cs <<'EOF2'
class New
{
        ///x
}
EOF2

out="$(bash scripts/lint.sh --comments 2>&1)" && rc=0 || rc=$?
check "/// があれば 1 で終わる" "1" "$rc"
check "/// の指摘 (追跡外・未追跡・BOM 付きも見て、Assets と dotnet の外は見ない)" "Assets/kits/shooter/New.cs:3: error COMMENT: /// のコメントがある (理由だけを // で書き、/// と XML タグは使わない)
Assets/kits/shooter/Samples~/Demo/A.cs:3: error COMMENT: /// のコメントがある (理由だけを // で書き、/// と XML タグは使わない)
dotnet/Server/B.cs:1: error COMMENT: /// のコメントがある (理由だけを // で書き、/// と XML タグは使わない)" "$(printf '%s\n' "$out" | LC_ALL=C sort)"

rm Assets/kits/shooter/New.cs dotnet/Server/B.cs
git rm -q --cached Assets/kits/shooter/Samples~/Demo/A.cs && rm Assets/kits/shooter/Samples~/Demo/A.cs
out="$(bash scripts/lint.sh --comments 2>&1)" && rc=0 || rc=$?
check "消すと通る" "0:" "$rc:$out"

echo '# shooter' >Assets/kits/shooter/README.md
git add Assets/kits/shooter/README.md
bash scripts/lint.sh --fix-meta
guid="$(printf '%s' Assets/kits/shooter/README.md | git hash-object --stdin | cut -c1-32)"
# 行末の空白は比べない。書式の整形がこのファイルの行末の空白を落とすため
check "README.md の .meta を TextAsset として作る" "fileFormatVersion: 2
guid: $guid
TextScriptImporter:
  externalObjects: {}
  userData:
  assetBundleName:
  assetBundleVariant:" "$(sed 's/ *$//' Assets/kits/shooter/README.md.meta)"
check "本体が追跡済みなら作った .meta を add する" "Assets/kits/shooter/README.md.meta" "$(git ls-files -- Assets/kits/shooter/README.md.meta)"

# 期待値はリポジトリにある Unity の書いた .meta から GUID の行を除いたもの。
mkdir -p Assets/kits/shooter/Shaders Assets/kits/shooter/UI
touch Assets/kits/shooter/Shaders/A.shader Assets/kits/shooter/Shaders/B.compute \
	Assets/kits/shooter/UI/C.uss Assets/kits/shooter/UI/D.uxml Assets/kits/shooter/UI/E.tss
bash scripts/lint.sh --fix-meta
body() { sed -e '2d' -e 's/ *$//' "$1"; }
check ".shader の .meta" "fileFormatVersion: 2
ShaderImporter:
  externalObjects: {}
  defaultTextures: []
  nonModifiableTextures: []
  userData:
  assetBundleName:
  assetBundleVariant:" "$(body Assets/kits/shooter/Shaders/A.shader.meta)"
check ".compute の .meta" "fileFormatVersion: 2
ComputeShaderImporter:
  externalObjects: {}
  preprocessorOverride: 0
  userData:
  assetBundleName:
  assetBundleVariant:" "$(body Assets/kits/shooter/Shaders/B.compute.meta)"
check ".uss の .meta" "fileFormatVersion: 2
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 2
  userData:
  assetBundleName:
  assetBundleVariant:
  script: {fileID: 12385, guid: 0000000000000000e000000000000000, type: 0}
  disableValidation: 0" "$(body Assets/kits/shooter/UI/C.uss.meta)"
check ".uxml の .meta" "fileFormatVersion: 2
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 2
  userData:
  assetBundleName:
  assetBundleVariant:
  script: {fileID: 13804, guid: 0000000000000000e000000000000000, type: 0}" "$(body Assets/kits/shooter/UI/D.uxml.meta)"
check ".tss の .meta" "fileFormatVersion: 2
ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 2
  userData:
  assetBundleName:
  assetBundleVariant:
  script: {fileID: 12388, guid: 0000000000000000e000000000000000, type: 0}
  disableValidation: 0" "$(body Assets/kits/shooter/UI/E.tss.meta)"
check "未追跡の本体の .meta は add しない" "" "$(git ls-files -- Assets/kits/shooter/Shaders Assets/kits/shooter/UI)"

touch Assets/kits/shooter/Shaders/F.mat
bash scripts/lint.sh --fix-meta
check "取り込み設定の要る種類の .meta は作らない" "no" "$([ -e Assets/kits/shooter/Shaders/F.mat.meta ] && echo yes || echo no)"

# Unity は symlink の先を取り込むので、Assets/Samples から指される Samples~ の中だけ .meta を作る。
mkdir -p "Assets/kits/shooter/Samples~/Demo/Scripts" "Assets/kits/shooter/Samples~/Other" Assets/Samples
echo 'class S {}' >"Assets/kits/shooter/Samples~/Demo/Scripts/S.cs"
echo 'class T {}' >"Assets/kits/shooter/Samples~/Other/T.cs"
ln -s ../kits/shooter/Samples~/Demo Assets/Samples/ShooterKitDemo
git add "Assets/kits/shooter/Samples~" Assets/Samples/ShooterKitDemo
bash scripts/lint.sh --fix-meta
check "symlink の指す Samples~ の中は .meta を作り、指されない所と根より上には作らない" "Assets/Samples.meta
Assets/Samples/ShooterKitDemo.meta
Assets/kits/shooter/Samples~/Demo/Scripts.meta
Assets/kits/shooter/Samples~/Demo/Scripts/S.cs.meta" "$(git -c core.quotepath=off ls-files -- 'Assets/Samples*' 'Assets/kits/shooter/Samples~/*.meta' | grep '\.meta$' | LC_ALL=C sort)"

exit "$fail"
