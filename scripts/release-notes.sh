#!/usr/bin/env bash
# Generate detailed release notes from the commits since the previous release tag.
set -euo pipefail

run_number="${1:-0.1.0}"
tag="v${run_number}"
repo_url="https://github.com/UsualGothubGeek92735/scriptgpt-companion"

previous_tag="$(git describe --tags --abbrev=0 2>/dev/null || true)"
if [ -n "${previous_tag}" ]; then
  range="${previous_tag}..HEAD"
  compare="${repo_url}/compare/${previous_tag}...${tag}"
else
  range="HEAD"
  compare=""
fi

notes="$(
  git log "${range}" --no-merges --pretty=format:'- **%s**%n%b' \
    | awk 'NF { if ($0 ~ /^- /) print; else print "  " $0 }'
)"
if [ -z "${notes}" ]; then
  notes="- Maintenance release."
fi

cat <<EOF
## ScriptGPT Companion ${tag}

The permission and capability manager for [ScriptGPT](https://github.com/UsualGothubGeek92735/scriptgpt).

### What's new

${notes}

### Downloads

| Platform | Executable | Archive |
|---|---|---|
| Linux x86_64 | \`scriptgpt-companion-linux-x86_64\` | \`scriptgpt-companion-linux-x86_64.tar.gz\` |
| Linux arm64 | \`scriptgpt-companion-linux-arm64\` | \`scriptgpt-companion-linux-arm64.tar.gz\` |
| macOS arm64 | \`scriptgpt-companion-macos-arm64\` | \`scriptgpt-companion-macos-arm64.tar.gz\` |
| Windows x86_64 | \`scriptgpt-companion-windows-x86_64.exe\` | \`scriptgpt-companion-windows-x86_64.zip\` |
| Source code | | \`scriptgpt-companion-source.tar.gz\` |

Each archive contains a single self-contained executable - no separate \`.dll\` files and no
.NET install required. On macOS/Linux prefer the archive (it preserves the executable bit)
or run \`chmod +x\` on the bare executable after downloading.

### Usage

\`\`\`bash
scriptgpt-companion               # interactive permission manager
scriptgpt-companion --profile safe
scriptgpt-companion --audit 50
\`\`\`

${compare:+Full diff: ${compare}}
EOF
