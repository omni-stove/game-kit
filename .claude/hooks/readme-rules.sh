#!/bin/sh
set -eu

rules="$(dirname "$0")/../../.agents/refs/readme-rules.md"
path="$(jq -r '.tool_input.file_path // .tool_input.path // empty' 2>/dev/null || true)"

case "$path" in
  */Library/*|*/node_modules/*) exit 0 ;;
  */README.md|*/docs/*.md|docs/*.md|README.md) ;;
  *) exit 0 ;;
esac
[ -f "$rules" ] || exit 0

jq -n --rawfile ctx "$rules" '{hookSpecificOutput: {hookEventName: "PreToolUse", additionalContext: $ctx}}'
