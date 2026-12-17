# Exercises a test-only build with a private profile and no registry, shortcut or launch actions.
[CmdletBinding()]
param(
    [string]$PublishDir = "$PSScriptRoot\..\artifacts\wjavis-win-x64",
    [ValidateNotNullOrEmpty()]
    [string]$SigningThumbprint
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..").Path
$publish = (Resolve-Path -LiteralPath $PublishDir).Path
& "$root\packaging\Build-Setup.ps1" @PSBoundParameters -TestInstall
$setup = "$root\artifacts\setup-test\wJavis-Setup-Test.exe"
$target = Join-Path "$root\artifacts\setup-test" ("install with spaces " + [Guid]::NewGuid().ToString('N'))
$codex = "$target\test-user\.agents\skills\wook-javis"
$claude = "$target\test-user\.claude\skills\wook-javis"
$app = Join-Path $target 'wJavis.exe'

function Invoke-SetupTestProcess([string]$File, [string]$Options, [switch]$ExpectFailure) {
    $log = Join-Path "$root\artifacts\setup-test" ('setup-' + [Guid]::NewGuid().ToString('N') + '.log')
    $argsLine = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG="{0}" {1}' -f $log, $Options
    $original = $env:PATH
    try {
        $env:PATH = [Environment]::SystemDirectory
        $result = Start-Process -FilePath $File -WindowStyle Hidden -Wait -PassThru -ArgumentList $argsLine
        if ($ExpectFailure) {
            if ($result.ExitCode -eq 0) { throw "Setup should have stopped. See $log" }
            return
        }
        if ($result.ExitCode -ne 0) { throw "Setup test failed with exit code $($result.ExitCode). See $log" }
    } finally { $env:PATH = $original }
}

function Assert-Identical([string]$Expected, [string]$Actual) {
    if ((Get-FileHash -LiteralPath $Expected).Hash -ne (Get-FileHash -LiteralPath $Actual).Hash) {
        throw "Unexpected content in $Actual"
    }
}

$directory = '/DIR="{0}"' -f $target
Invoke-SetupTestProcess $setup $directory
Assert-Identical "$publish\wJavis.exe" $app
if ($SigningThumbprint) {
    & "$root\packaging\Assert-ReleaseSigner.ps1" -Path $app,"$target\unins000.exe" -Thumbprint $SigningThumbprint
    Write-Output 'PASS installed app and uninstaller carry the expected signer and timestamp'
}
if ((Test-Path -LiteralPath $codex) -or (Test-Path -LiteralPath $claude)) { throw 'Unexpected agent install' }
Write-Output 'PASS app-only setup without optional agent files'

Invoke-SetupTestProcess $setup "$directory /TASKS=codex"
Assert-Identical "$root\skills\wook-javis\SKILL.md" "$codex\SKILL.md"
if (Test-Path -LiteralPath $claude) { throw 'Unexpected Claude install' }
Set-Content -LiteralPath "$codex\SKILL.md" -Value 'local customization' -NoNewline
Set-Content -LiteralPath "$codex\keep.txt" -Value 'untouched' -NoNewline

# Simulate an unavailable backup folder, without changing any permissions.
Set-Content -LiteralPath "$target\Backups" -Value 'occupied' -NoNewline
Invoke-SetupTestProcess $setup "$directory /TASKS=codex,claude" -ExpectFailure
if ((Get-Content -LiteralPath "$codex\SKILL.md" -Raw) -ne 'local customization' -or (Test-Path -LiteralPath $claude)) {
    throw 'Agent files changed after a failed backup'
}
Rename-Item -LiteralPath "$target\Backups" -NewName 'backup-test.txt'
Write-Output 'PASS blocked upgrade when a backup cannot be written'

Invoke-SetupTestProcess $setup "$directory /TASKS=codex,claude"
foreach ($dir in @($codex, $claude)) {
    foreach ($file in @('SKILL.md','agents/openai.yaml','assets/wjavis-small.png','assets/wjavis.png',
            'examples/calculator.wook.json','scripts/wook-javis.mjs')) {
        Assert-Identical "$root\skills\wook-javis\$file" "$dir\$file"
    }
}
$backup = Get-ChildItem -LiteralPath "$target\Backups" -File -Filter SKILL.md -Recurse |
    Where-Object { (Get-Content -LiteralPath $_.FullName -Raw) -eq 'local customization' } | Select-Object -First 1
if (!$backup) { throw 'Could not verify local skill backup' }
Write-Output 'PASS single-agent setup, upgrade, backup and both agent packages'

Invoke-SetupTestProcess "$target\unins000.exe" ''
foreach ($file in @($app, "$codex\SKILL.md", "$claude\SKILL.md")) {
    if (Test-Path -LiteralPath $file) { throw "Uninstall failed for $file" }
}
if (!(Test-Path -LiteralPath $backup.FullName) -or (Get-Content -LiteralPath "$codex\keep.txt" -Raw) -ne 'untouched') {
    throw 'Uninstall removed the backup or unrelated files'
}
Write-Output 'PASS uninstalled while retaining backup and unrelated files'
