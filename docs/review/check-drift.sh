#!/bin/sh
# Fails when a copy of the code review rules differs from REVIEW.md.
#
#   sh docs/review/check-drift.sh           check every copy
#   sh docs/review/check-drift.sh --write   rewrite every copy from REVIEW.md, then check
#
# The rules live once, in the "## Code Review Rules" section of REVIEW.md. Harness files carry
# that section verbatim, because none of the tools that read them follows a pointer reliably.
set -eu

root=$(CDPATH='' cd -- "$(dirname -- "$0")/../.." && pwd)
cd "$root"

heading='## Code Review Rules'
canonical=REVIEW.md
required=AGENTS.md
# Checked only when they exist and already carry the section.
optional='.gemini/styleguide.md .github/copilot-instructions.md .github/instructions/code-review.instructions.md .agents/rules/code-review.md'

work=$(mktemp -d "${TMPDIR:-/tmp}/check-drift.XXXXXX")
trap 'rm -rf "$work"' EXIT HUP INT TERM

status=0
fail() {
  printf 'check-drift: %s\n' "$*" >&2
  status=1
}

# The section: its heading through the line before the next level-1 or level-2 heading.
section() {
  awk -v heading="$heading" '
    $0 == heading { inside = 1 }
    inside && $0 != heading && /^##? / { exit }
    inside { lines[++count] = $0 }
    END {
      while (count > 0 && lines[count] == "") count--
      for (line = 1; line <= count; line++) print lines[line]
    }' "$1"
}

# Replaces the section of a file with the canonical one, or appends it when the file has none.
rewrite() {
  awk -v heading="$heading" -v canonical="$work/canonical" '
    function emit(   line) {
      while ((getline line < canonical) > 0) print line
      close(canonical)
      written = 1
    }
    $0 == heading { inside = 1; emit(); next }
    inside && /^##? / { inside = 0; print "" }
    !inside { print }
    END { if (!written) { print ""; emit() } }' "$1" > "$work/rewritten"
  cat "$work/rewritten" > "$1"
}

characters() {
  LC_ALL=C tr -d '\200-\277' < "$1" | wc -c | tr -d ' '
}

[ -f "$canonical" ] || { fail "$canonical is missing"; exit 1; }
section "$canonical" > "$work/canonical"
[ -s "$work/canonical" ] || { fail "$canonical has no \"$heading\" section"; exit 1; }

copies=$required
for file in $optional; do
  if [ -f "$file" ] && grep -q -x -F -- "$heading" "$file"; then copies="$copies $file"; fi
done

for file in $copies; do
  [ -f "$file" ] || { fail "$file is missing"; continue; }
  if [ "${1:-}" = --write ]; then rewrite "$file"; fi
  section "$file" > "$work/copy"
  if ! cmp -s "$work/canonical" "$work/copy"; then
    fail "the rules in $file differ from $canonical (run with --write to copy them over):"
    diff "$work/canonical" "$work/copy" >&2 || true
  fi
done

# Every adopted rule in the list has its details and its sources, in the same order. An adopted rule's ID starts
# with R, E or S; the owner's rules (N) are stated in the list alone. A dagger after an ID marks a rule that
# contains share-alike text, and exactly the rules whose sources include that text carry it.
adopted() {
  awk -v prefix="$1" -v marked="$2" '
    index($0, prefix) == 1 {
      rest = substr($0, length(prefix) + 1)
      if (match(rest, /^[RES][0-9][0-9.]*/)) {
        dagger = index(substr(rest, RLENGTH + 1), "\342\200\240") == 1
        if (marked == "" || dagger) print substr(rest, 1, RLENGTH)
      }
    }' "$3"
}
adopted '- ' '' "$work/canonical" > "$work/listed"
adopted '- **' '' "$canonical" > "$work/detailed"
adopted '| ' '' docs/review/TRACEABILITY.md > "$work/traced" 2>/dev/null || : > "$work/traced"
[ -s "$work/listed" ] || fail "$canonical lists no rules"
cmp -s "$work/listed" "$work/detailed" || fail "the rule list and the rule details of $canonical name different rules"
cmp -s "$work/listed" "$work/traced" || fail "docs/review/TRACEABILITY.md and $canonical name different rules"
adopted '- ' marked "$work/canonical" > "$work/marked-listed"
adopted '- **' marked "$canonical" > "$work/marked-detailed"
grep '\[TOB-' docs/review/TRACEABILITY.md 2>/dev/null | adopted '| ' '' - > "$work/marked-traced" || : > "$work/marked-traced"
cmp -s "$work/marked-listed" "$work/marked-detailed" || fail "the rule list and the rule details of $canonical mark different rules as share-alike"
cmp -s "$work/marked-listed" "$work/marked-traced" || fail "the rules marked share-alike in $canonical are not the rules docs/review/TRACEABILITY.md traces to that source"

# The instruction files that only import AGENTS.md still do.
grep -q -x -F '@AGENTS.md' CLAUDE.md 2>/dev/null || fail 'CLAUDE.md does not import @AGENTS.md'
grep -q -x -F '@./AGENTS.md' GEMINI.md 2>/dev/null || fail 'GEMINI.md does not import @./AGENTS.md'

# Size limits the tools impose: see docs/review/SOURCES.md, "Size limits".
bytes=$(wc -c < "$canonical" | tr -d ' ')
[ "$bytes" -lt 24000 ] || fail "$canonical is $bytes bytes; keep it under 24000"
awk '/^### 1\. / { exit } { print }' "$canonical" > "$work/front"
front=$(characters "$work/front")
[ "$front" -le 4000 ] || fail "the requirements and the owner's rules of $canonical end at character $front; keep them within the first 4000"

[ "$status" -eq 0 ] && printf 'check-drift: ok. Copies checked: %s. %s is %s bytes; the adopted rule list starts at character %s.\n' \
  "$copies" "$canonical" "$bytes" "$front"
exit "$status"
