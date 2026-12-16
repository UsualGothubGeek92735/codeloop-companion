# CodeLoop Companion

A small cross-platform app that manages the permissions and capabilities of
[CodeLoop](https://github.com/UsualGothubGeek92735/codeloop), the local AI coding agent.

CodeLoop can run shell commands, edit files, use SSH, drive a browser and talk to hardware.
The companion decides what it is allowed to do: which tools are enabled, which actions need
confirmation, which folders and SSH hosts are off-limits, and whether the agent runs in
read-only mode. It also lets you browse CodeLoop's audit log and launch the agent.

Written in C# with no external dependencies.

## Install

Download the archive for your platform from the **Releases** section:

| Platform | Asset |
|---|---|
| Windows x86_64 | `codeloop-companion-windows-x86_64.exe` or `.zip` |
| Linux x86_64 | `codeloop-companion-linux-x86_64` or `.tar.gz` |
| Linux arm64 | `codeloop-companion-linux-arm64` or `.tar.gz` |
| macOS arm64 | `codeloop-companion-macos-arm64` or `.tar.gz` |
| Source code | `codeloop-companion-source.tar.gz` |

Each archive holds a single self-contained executable - no loose `.dll` files and no .NET
install needed. On macOS/Linux use the archive (it keeps the executable bit) or `chmod +x`
the downloaded binary.

Extract and run `codeloop-companion` (`codeloop-companion.exe` on Windows).

CodeLoop itself is installed separately from
[the CodeLoop repository](https://github.com/UsualGothubGeek92735/codeloop).

## Interactive manager

Run without arguments:

```bash
codeloop-companion
```

```
 1  Read-only mode ............. off
 2  Allow dangerous tools ..... on
 3  Auto-approve dangerous ... off
 4  No Admin mode ............. off
 5  Offline mode .............. off
 ...
 0  Save & exit
 x  Exit without saving
```

Navigate with **↑/↓ (or a/d)**, press **Enter** to select an option, **s** to save and exit,
**q** to quit without saving, or **0** to save and exit.

Permission changes are held in memory until you save. Changes in the Voice and **AI settings**
sections (model, Ollama URL, temperature, max steps, review rounds, auto-approve, wake word,
voice, voice chat) are written to CodeLoop's `config.json` immediately.

## Command line

```bash
codeloop-companion --show                   # print effective permissions
codeloop-companion --path                   # where permissions.json lives
codeloop-companion --profile safe           # apply a profile and save
codeloop-companion --reset                  # back to the standard profile
codeloop-companion --audit 50                # last 50 CodeLoop tool calls
codeloop-companion --set network=false
codeloop-companion --set allowedSshHosts=myserver,*.example.com
codeloop-companion --set deniedPaths="~/.ssh,~/secrets"
codeloop-companion --set confirmTools=run_shell,ssh_exec
```

Multiple `--set` flags can be combined. Lists are comma separated; an empty value clears the
list. Booleans accept `true/false`, `on/off`, `yes/no` and `1/0`.

## Profiles

| Profile | Meaning |
|---|---|
| `readonly` | Only read-only tools (file reads, web search/fetch, browser snapshot, port listing) |
| `safe` | File access limited to the working directory; dangerous actions always confirmed |
| `standard` | Defaults: all tools, sensitive folders blocked, dangerous actions confirmed |
| `full` | No blocked paths or command rules, dangerous tools auto-approved (trusted machines only) |

## Permission settings

| Setting | Effect |
|---|---|
| `readOnly` | Blocks every tool that changes something |
| `allowDangerousTools` | If off, shell/SSH/delete/hardware-write tools are denied entirely |
| `autoApproveDangerous` | Skips the confirmation prompt for dangerous tools |
| `network` | Blocks web search/fetch and browser tools |
| `ssh` | Blocks SSH command and file-transfer tools |
| `browser` | Blocks browser automation |
| `hardware` | Blocks serial hardware tools |
| `allowAdmin` | Whether commands needing root/admin are allowed. The **No Admin** toggle turns this off. |
| `offlineMode` | Blocks web search/fetch, browser tools and software installation. Local Ollama, files and shell still work. |
| `allowedTools` | If non-empty, only these tools may run |
| `deniedTools` | Always blocked |
| `confirmTools` | Always ask for confirmation |
| `allowedPaths` | If non-empty, local file access must stay under these paths |
| `deniedPaths` | Always blocked paths (`~` is expanded) |
| `allowedSshHosts` | If non-empty, SSH is limited to these hosts (`*.example.com` works) |
| `deniedCommandPatterns` | Regexes that block shell/SSH commands |

CodeLoop reads the same file, so changes apply the next time it runs.

## Audit log

CodeLoop records every tool call (allowed, confirmed, denied or declined) in
`audit.jsonl` next to the permissions file. The companion's **View audit log** option and the
`--audit` flag show the latest entries.

## Voice settings

The **Voice** section of the menu manages CodeLoop's voice options in its `config.json`:

- **21 Wake word** - the name CodeLoop listens for during voice chat.
- **22 Voice chat** - turns voice chat off or back on.
- **23 Voice** - lists the available text-to-speech voices, saves your choice and plays an
  audio example with it.

## Appearance

Menu item **31 (Appearance → Liquid glass)** turns the glass effect on or off. It is saved as
`liquidGlass` in CodeLoop's `config.json`; the desktop app and web UI honor it the next time
they start.

## Chats

Menu item **30 (Chats → Manage chats)** lists the conversations saved by the CodeLoop desktop
app and lets you rename or delete them. Chat files live in CodeLoop's config directory under
`chats/`, so the desktop app picks up the changes the next time it starts.

## Development

```bash
dotnet run --project tests/CodeLoop.Companion.Tests/CodeLoop.Companion.Tests.csproj
dotnet run --project src/CodeLoop.Companion/CodeLoop.Companion.csproj
```

Helper scripts:

| Script | Purpose |
|---|---|
| `scripts/dev.sh` | Run the companion from source |
| `scripts/test.sh` | Run the test suite |
| `scripts/install.sh` | Publish, install the launcher and desktop entry |
| `scripts/uninstall.sh` | Remove the installation (settings are kept) |

Configuration lives in:

- Linux/macOS: `~/.config/codeloop/`
- Windows: `%APPDATA%\codeloop\`

## Versioning

Releases are tagged with semantic versions (`v1.0.0`). The `VERSION` file is the base: edit
it to bump the minor or major version (`1.1.0`, `2.0.0`); otherwise each push releases the next
unused patch (`1.0.1`, `1.0.2`, ...).

## Releases

Every push to `main` runs the tests, publishes single-file self-contained executables for
Windows, macOS and Linux, and creates a new GitHub release with the executables, archives,
source code and detailed release notes.

## License

MIT
