#!/usr/bin/env bash
# PreToolUse(Bash) hook: gates `git commit` in this project behind a confirmation prompt.
#
# Claude must never commit silently. A commit always raises a permission prompt so Pavel
# approves it explicitly; when he has just said "commit", one click lets it through.
# Other git commands (status, add, diff, log, reset, push) are NOT gated.
set -euo pipefail

command_text=$(jq -r '.tool_input.command // empty')

# Match a real `git ... commit` invocation (incl. `git -c k=v commit`, `&& git commit`),
# but not `git log`, `git status`, or the word "commit" inside an echo/message.
if printf '%s' "$command_text" \
  | grep -Eq 'git([[:space:]]+-[^[:space:]]+([[:space:]]+[^[:space:]]+)?)*[[:space:]]+commit([[:space:]]|$|;|&|")'; then
  cat <<'JSON'
{"hookSpecificOutput":{"hookEventName":"PreToolUse","permissionDecision":"ask","permissionDecisionReason":"Tohle je git commit. Potvrď ho jen pokud jsi ho právě výslovně schválil, jinak zamítni."}}
JSON
fi
