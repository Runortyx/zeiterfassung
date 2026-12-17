# Spiegelt den Stand von main ins öffentliche Repo – ohne CLAUDE.md, auch nicht in der Historie.
# Aufruf aus dem Projektordner:  powershell -File tools\publish-source.ps1 [-Push]
# Erwartet das öffentliche Repo (Runortyx/zeiterfassung) als Klon in public-repo\.
param([string]$Public = "$PSScriptRoot\..\public-repo", [switch]$Push)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..").Path
$Public = (Resolve-Path $Public).Path
if (git -C $root status --porcelain) { throw "Privates Repo hat uncommittete Änderungen – erst committen." }
if (git -C $Public status --porcelain) { throw "public-repo hat uncommittete Änderungen." }

$tmp = Join-Path ([IO.Path]::GetTempPath()) "zeit-spiegel-$([guid]::NewGuid().ToString('N'))"
try {
    # Eigene Kopie, damit das Umschreiben das private Repo nicht berührt.
    git clone --quiet --no-local --single-branch --branch main --no-tags $root $tmp
    if ($LASTEXITCODE) { throw "clone fehlgeschlagen" }
    $env:FILTER_BRANCH_SQUELCH_WARNING = '1'
    # Deterministisch: gleiche Commits ergeben jedes Mal dieselben Hashes, spätere Läufe hängen nur Neues an.
    git -C $tmp filter-branch --force --index-filter 'git rm --cached --ignore-unmatch --quiet CLAUDE.md' -- main | Out-Null
    if ($LASTEXITCODE) { throw "filter-branch fehlgeschlagen" }
    if (git -C $tmp log --all --format=%H -- CLAUDE.md) { throw "CLAUDE.md ist noch in der Historie – Abbruch." }

    git -C $Public fetch --quiet --no-tags $tmp main
    if ($LASTEXITCODE) { throw "fetch fehlgeschlagen" }
    $src = git -C $Public rev-parse FETCH_HEAD
    git -C $Public merge-base --is-ancestor $src HEAD
    if ($LASTEXITCODE -eq 0) { "Öffentliches Repo ist schon aktuell."; return }

    # Inhalt exakt vom privaten Stand übernehmen (auch gelöschte Dateien), Historie per Merge verbinden.
    git -C $Public merge --quiet --no-commit -s ours --allow-unrelated-histories $src
    git -C $Public read-tree -u --reset $src
    git -C $Public commit --quiet -m "Quellcode-Stand $(git -C $root describe --tags --always) übernehmen"
    if ($LASTEXITCODE) { throw "commit fehlgeschlagen" }
    if (Test-Path (Join-Path $Public 'CLAUDE.md')) { throw "CLAUDE.md im öffentlichen Stand – Abbruch." }
    "Gespiegelt: $(git -C $Public log --oneline -1)"
    if ($Push) { git -C $Public push --quiet; if ($LASTEXITCODE) { throw "push fehlgeschlagen" }; "Gepusht." }
    else { "Noch nicht gepusht. Prüfen, dann: git -C public-repo push" }
}
finally { Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue }
