#!/usr/bin/env bats

setup() {
  repo="$BATS_TEST_TMPDIR/repo"
  mkdir -p "$repo/.claude/hooks" "$repo/.agents/refs"
  cp "$BATS_TEST_DIRNAME/readme-rules.sh" "$repo/.claude/hooks/"
  echo "THE README RULES" > "$repo/.agents/refs/readme-rules.md"
  HOOK="$repo/.claude/hooks/readme-rules.sh"
}

hook_with_path() {
  jq -n --arg p "$1" '{tool_input: {file_path: $p}}' | sh "$HOOK"
}

injected() {
  [ "$status" -eq 0 ]
  [ "$(printf '%s' "$output" | jq -r .hookSpecificOutput.hookEventName)" = "PreToolUse" ]
  [ "$(printf '%s' "$output" | jq -r .hookSpecificOutput.additionalContext)" = "THE README RULES" ]
}

passed() {
  [ "$status" -eq 0 ]
  [ -z "$output" ]
}

@test "a README in any directory and a markdown file under docs get the rules" {
  for p in /repo/README.md /repo/Assets/kits/shooter/README.md /repo/docs/getting-started.md README.md docs/rendering.md; do
    run hook_with_path "$p"
    injected
  done
}

@test "other files, package caches and instruction files pass without output" {
  for p in /repo/AGENTS.md /repo/Assets/kits/shooter/Scripts/Runtime/GameSignals.cs /repo/docs/notes.txt /repo/Library/PackageCache/x/README.md /repo/node_modules/y/README.md; do
    run hook_with_path "$p"
    passed
  done
}

@test "input without a path passes without output" {
  run sh -c 'echo "{}" | sh "$0"' "$HOOK"
  passed
}

@test "a missing rules file passes without output" {
  rm "$repo/.agents/refs/readme-rules.md"
  run hook_with_path /repo/README.md
  passed
}
