#!/bin/sh
# Fails when this repository's copies of the rule pack differ from the pack.
#
#   sh docs/review/check-drift.sh           check every copy
#   sh docs/review/check-drift.sh --write   copy the pack's text into every copy, then check
#
# pack/ holds the one copy of the text the rule pack hands out; INSTALL.md installs it elsewhere. Pack text sits between
# a line "<!-- netagents-pack begin NAME -->" and the line "<!-- netagents-pack end NAME -->". REVIEW.md here is
# pack/REVIEW.md with this repository's rules between its head and rules blocks; AGENTS.md is this repository's own
# text around every block of pack/AGENTS.md, pack/AGENTS.commits.md and pack/AGENTS.csharp.md, with the same
# repository rules. Harness files carry the rules section verbatim, because none of the tools that read them follows a
# pointer reliably. This script is a tool of this repository and is installed nowhere.
set -eu

root=$(CDPATH='' cd -- "$(dirname -- "$0")/../.." && pwd)
cd "$root"

pack=pack
# Checked only when they exist and already carry the rules section.
optional='.gemini/styleguide.md .github/copilot-instructions.md .github/instructions/code-review.instructions.md .agents/rules/code-review.md'

work=$(mktemp -d "${TMPDIR:-/tmp}/check-drift.XXXXXX")
trap 'rm -rf "$work"' EXIT HUP INT TERM

status=0
fail() {
  printf 'check-drift: %s\n' "$*" >&2
  status=1
}

# One block of a file, its begin and end lines included.
block() {
  awk -v name="$1" '
    $0 == "<!-- netagents-pack begin " name " -->" { inside = 1 }
    inside { print }
    inside && $0 == "<!-- netagents-pack end " name " -->" { exit }' "$2"
}

# The names of a file's blocks, in order, on one line.
names() {
  sed -n 's/^<!-- netagents-pack begin \([a-z]*\) -->$/\1/p' "$1" | tr '\n' ' ' | sed 's/ $//'
}

# The rules section: the head block through the rules block, the repository rules between them included.
section() {
  awk '
    $0 == "<!-- netagents-pack begin head -->" { inside = 1 }
    inside { print }
    inside && $0 == "<!-- netagents-pack end rules -->" { exit }' "$1"
}

# A file with the repository rules between its head and rules blocks left out, as the pack has them.
without_own() {
  awk '
    $0 == "<!-- netagents-pack end head -->" { print; skipping = 1; next }
    skipping && $0 == "<!-- netagents-pack begin rules -->" { print ""; skipping = 0 }
    !skipping { print }' "$1"
}

# Replaces every block of a file with the block of the same name in the given pack files.
write_blocks() {
  file=$1
  shift
  cat "$@" > "$work/pack-blocks"
  awk -v blocks="$work/pack-blocks" '
    BEGIN {
      while ((getline line < blocks) > 0) {
        if (line ~ /^<!-- netagents-pack begin [a-z]+ -->$/) { name = substr(line, 27, length(line) - 30); text[name] = "" }
        if (name != "") text[name] = text[name] line "\n"
        if (name != "" && line == "<!-- netagents-pack end " name " -->") name = ""
      }
    }
    skipping { if ($0 == "<!-- netagents-pack end " skipping " -->") skipping = ""; next }
    $0 ~ /^<!-- netagents-pack begin [a-z]+ -->$/ {
      name = substr($0, 27, length($0) - 30)
      if (name in text) { printf "%s", text[name]; skipping = name; next }
    }
    { print }' "$file" > "$work/written"
  cat "$work/written" > "$file"
}

# Replaces a file's rules section with REVIEW.md's.
write_section() {
  awk -v section="$work/section" '
    skipping { if ($0 == "<!-- netagents-pack end rules -->") skipping = 0; next }
    $0 == "<!-- netagents-pack begin head -->" { while ((getline line < section) > 0) print line; skipping = 1; next }
    { print }' "$1" > "$work/written"
  cat "$work/written" > "$1"
}

characters() {
  LC_ALL=C tr -d '\200-\277' < "$1" | wc -c | tr -d ' '
}

for file in "$pack/REVIEW.md" "$pack/AGENTS.md" "$pack/AGENTS.commits.md" "$pack/AGENTS.csharp.md" "$pack/REVIEW-NOTICE.md" \
  "$pack/CLAUDE.md" "$pack/GEMINI.md" REVIEW.md AGENTS.md INSTALL.md; do
  [ -f "$file" ] || { fail "$file is missing"; exit 1; }
done

# A pack file holds nothing but blocks: INSTALL.md copies it whole, and an update replaces blocks only, so text outside
# them would reach a repository once and never change again.
for file in "$pack/REVIEW.md" "$pack/AGENTS.md" "$pack/AGENTS.commits.md" "$pack/AGENTS.csharp.md"; do
  stray=$(awk '
    /^<!-- netagents-pack begin [a-z]+ -->$/ { inside = 1; next }
    /^<!-- netagents-pack end [a-z]+ -->$/ { inside = 0; next }
    !inside && NF { print FNR ": " $0; exit }' "$file")
  [ -z "$stray" ] || fail "$file has text outside its blocks, line $stray"
done

# The blocks AGENTS.md carries, in order: the first block of pack/AGENTS.md, the blocks INSTALL.md inserts after it,
# then the other blocks of pack/AGENTS.md.
pack_agents=$(names "$pack/AGENTS.md")
agents_blocks="${pack_agents%% *} $(names "$pack/AGENTS.commits.md") $(names "$pack/AGENTS.csharp.md") ${pack_agents#* }"

copies=
for file in $optional; do
  if [ -f "$file" ] && grep -q -x -F -- '<!-- netagents-pack begin head -->' "$file"; then copies="$copies $file"; fi
done

if [ "${1:-}" = --write ]; then
  write_blocks REVIEW.md "$pack/REVIEW.md"
  write_blocks AGENTS.md "$pack/AGENTS.md" "$pack/AGENTS.commits.md" "$pack/AGENTS.csharp.md"
  section REVIEW.md > "$work/section"
  for file in AGENTS.md $copies; do write_section "$file"; done
  for file in REVIEW-NOTICE.md CLAUDE.md GEMINI.md; do cp "$pack/$file" "$file"; done
fi

# REVIEW.md is the pack's, with only the repository rules added. A block the pack gained is added by hand, where
# INSTALL.md puts it; --write only copies the blocks a file already has.
[ "$(names REVIEW.md)" = "$(names "$pack/REVIEW.md")" ] ||
  fail "REVIEW.md carries the blocks '$(names REVIEW.md)'; $pack/REVIEW.md has '$(names "$pack/REVIEW.md")': add a missing block by hand"
without_own REVIEW.md > "$work/review"
if ! cmp -s "$pack/REVIEW.md" "$work/review"; then
  fail "REVIEW.md differs from $pack/REVIEW.md outside the repository rules (run with --write to copy the pack over):"
  diff "$pack/REVIEW.md" "$work/review" >&2 || true
fi

# AGENTS.md carries every block, in order, each as the pack has it.
[ "$(names AGENTS.md)" = "$agents_blocks" ] ||
  fail "AGENTS.md carries the blocks '$(names AGENTS.md)'; the pack has '$agents_blocks': add a missing block by hand"
for name in $agents_blocks; do
  : > "$work/pack-block"
  for file in "$pack/AGENTS.md" "$pack/AGENTS.commits.md" "$pack/AGENTS.csharp.md"; do
    block "$name" "$file" >> "$work/pack-block"
  done
  block "$name" AGENTS.md > "$work/copy-block"
  cmp -s "$work/pack-block" "$work/copy-block" || fail "the $name block of AGENTS.md differs from the pack's (run with --write)"
done

# The rules section, repository rules included, is the same wherever it is copied.
section REVIEW.md > "$work/section"
[ -s "$work/section" ] || fail "REVIEW.md has no rules section"
for file in AGENTS.md $copies; do
  section "$file" > "$work/copy"
  if ! cmp -s "$work/section" "$work/copy"; then
    fail "the rules in $file differ from REVIEW.md's (run with --write to copy them over):"
    diff "$work/section" "$work/copy" >&2 || true
  fi
done

for file in REVIEW-NOTICE.md CLAUDE.md GEMINI.md; do
  cmp -s "$pack/$file" "$file" 2>/dev/null || fail "$file differs from $pack/$file (run with --write)"
done

# The import lines INSTALL.md adds to a repository's own CLAUDE.md and GEMINI.md are the ones the pack's files hold.
grep -q -x -F -- '@AGENTS.md' "$pack/CLAUDE.md" || fail "$pack/CLAUDE.md does not import @AGENTS.md"
grep -q -x -F -- '@./AGENTS.md' "$pack/GEMINI.md" || fail "$pack/GEMINI.md does not import @./AGENTS.md"
grep -q -F -- 'line `@AGENTS.md`' INSTALL.md || fail "INSTALL.md no longer adds the line @AGENTS.md"
grep -q -F -- 'line `@./AGENTS.md`' INSTALL.md || fail "INSTALL.md no longer adds the line @./AGENTS.md"

# Every adopted rule in the list has its details and its sources, in the same order. An adopted rule's ID starts
# with R, E or S; a repository rule (N here) is stated in the list alone. A dagger after an ID marks a rule that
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
adopted '- ' '' "$work/section" > "$work/listed"
adopted '- **' '' REVIEW.md > "$work/detailed"
adopted '| ' '' docs/review/TRACEABILITY.md > "$work/traced" 2>/dev/null || : > "$work/traced"
[ -s "$work/listed" ] || fail "REVIEW.md lists no rules"
cmp -s "$work/listed" "$work/detailed" || fail "the rule list and the rule details of REVIEW.md name different rules"
cmp -s "$work/listed" "$work/traced" || fail "docs/review/TRACEABILITY.md and REVIEW.md name different rules"
adopted '- ' marked "$work/section" > "$work/marked-listed"
adopted '- **' marked REVIEW.md > "$work/marked-detailed"
grep '\[TOB-' docs/review/TRACEABILITY.md 2>/dev/null | adopted '| ' '' - > "$work/marked-traced" || : > "$work/marked-traced"
cmp -s "$work/marked-listed" "$work/marked-detailed" || fail "the rule list and the rule details of REVIEW.md mark different rules as share-alike"
cmp -s "$work/marked-listed" "$work/marked-traced" || fail "the rules marked share-alike in REVIEW.md are not the rules docs/review/TRACEABILITY.md traces to that source"
sed -n 's/.*the rules marked †, \(.*\), are licensed CC BY-SA 4\.0.*/\1/p' INSTALL.md | sed 's/ and /, /' | tr ',' '\n' |
  tr -d ' ' | sed '/^$/d' > "$work/marked-reported"
cmp -s "$work/marked-listed" "$work/marked-reported" ||
  fail "the rules INSTALL.md's report names as CC BY-SA 4.0 are not the rules REVIEW.md marks share-alike"

# Size limits the tools impose: see docs/review/SOURCES.md, "Size limits". They hold here, with this repository's
# rules, and the room INSTALL.md promises every other repository for its own must still be there.
bytes=$(wc -c < REVIEW.md | tr -d ' ')
[ "$bytes" -lt 24000 ] || fail "REVIEW.md is $bytes bytes; keep it under 24000"
awk '/^### 1\. / { exit } { print }' REVIEW.md > "$work/front"
front=$(characters "$work/front")
[ "$front" -le 4000 ] || fail "the requirements and the repository rules of REVIEW.md end at character $front; keep them within the first 4000"
pack_bytes=$(wc -c < "$pack/REVIEW.md" | tr -d ' ')
awk '/^### 1\. / { exit } { print }' "$pack/REVIEW.md" > "$work/pack-front"
pack_front=$(characters "$work/pack-front")
room=$((23999 - pack_bytes))
promised=$(sed -n 's/.*Keep the list under \([0-9,]*\) bytes.*/\1/p' INSTALL.md | tr -d ',')
if [ -z "$promised" ]; then
  fail "INSTALL.md no longer says how long the repository rules may be"
else
  [ "$promised" -le "$room" ] || fail "INSTALL.md promises $promised bytes of repository rules; the pack leaves $room"
  [ $((pack_front + promised + 1)) -le 4000 ] || fail "INSTALL.md promises $promised bytes of repository rules; they would end past character 4000"
fi

[ "$status" -eq 0 ] && printf 'check-drift: ok. Copies checked: REVIEW.md AGENTS.md%s. REVIEW.md is %s bytes; the adopted rule list starts at character %s; the pack leaves %s bytes for a repository'"'"'s rules.\n' \
  "$copies" "$bytes" "$front" "$room"
exit "$status"
