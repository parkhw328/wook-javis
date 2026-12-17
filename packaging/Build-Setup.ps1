# Build-time only. The resulting installer needs no network, SDK or administrator privileges.
[CmdletBinding()]
param(
    [string]$PublishDir = "$PSScriptRoot\..\artifacts\wjavis-win-x64",
    [switch]$TestInstall,
    [ValidateNotNullOrEmpty()]
    [ValidatePattern('\A[0-9A-Fa-f]{40}\z')]
    [string]$SigningThumbprint
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot\..").Path
$publish = (Resolve-Path -LiteralPath $PublishDir).Path
$tools = Join-Path $root 'artifacts\installer-tools'
$compiler = Join-Path $tools 'compiler\ISCC.exe'
$download = Join-Path $tools 'innosetup-7.1.1-x64.exe'
$url = 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe'
$sha256 = '8A5A6711C3766A6E5FB74F280BA0E3551E719CE94538D901FDBD1F8F9920B3F0'
$exe = Join-Path $publish 'wJavis.exe'
if ((Get-Item -LiteralPath $exe).VersionInfo.ProductName -ne 'wJavis' -or
    (Get-ChildItem -LiteralPath $publish -Recurse -File -Filter '*.dll')) {
    throw 'Publish the self-contained Windows x64 app to a clean folder first.'
}
if (!(Test-Path -LiteralPath $compiler)) {
    New-Item -ItemType Directory -Force -Path $tools | Out-Null
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $download
    if ((Get-FileHash -LiteralPath $download).Hash -ne $sha256 -or
        (Get-AuthenticodeSignature -LiteralPath $download).Status -ne 'Valid') {
        throw 'Inno Setup compiler download verification failed.'
    }
    $dir = Split-Path -Parent $compiler
    $install = Start-Process -FilePath $download -WindowStyle Hidden -Wait -PassThru -ArgumentList (
        '/PORTABLE=1 /CURRENTUSER /VERYSILENT /NORESTART /SUPPRESSMSGBOXES /NOICONS /DIR="{0}"' -f $dir)
    if ($install.ExitCode -ne 0) { throw 'Portable compiler setup failed.' }
}

# Signing is explicit. Developer and CI builds do not need a certificate or Windows SDK.
$flags = @('--no-ide-signtools')
if ($SigningThumbprint) {
    $cert = Get-Item -LiteralPath "Cert:\CurrentUser\My\$SigningThumbprint"
    $now = Get-Date
    if (!$cert.HasPrivateKey -or $now -lt $cert.NotBefore -or $now -ge $cert.NotAfter -or
        $cert.EnhancedKeyUsageList.ObjectId -notcontains '1.3.6.1.5.5.7.3.3') {
        throw 'Select a current code-signing certificate with a private key.'
    }
    $sdk = "${env:ProgramFiles(x86)}\Windows Kits\10\bin"
    $signTool = Get-ChildItem -Path "$sdk\*\x64\signtool.exe" -File |
        Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
    if (!$signTool -or (Get-AuthenticodeSignature -LiteralPath $signTool.FullName).Status -ne 'Valid') {
        throw 'Install the Windows SDK signing tools.'
    }
    if ((Get-AuthenticodeSignature -LiteralPath $exe).Status -ne 'NotSigned') {
        & "$PSScriptRoot\Assert-ReleaseSigner.ps1" -Path $exe -Thumbprint $SigningThumbprint
    }
    # /sha1 selects the certificate. The file and RFC 3161 timestamp digests both use SHA-256.
    $flags += '/DSignRelease'
    $flags += ('--signtool=wjavis=$q{0}$q sign /sha1 {1} /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /d wJavis $f' -f $signTool.FullName, $cert.Thumbprint)
}

# Only ship the public skill files, even if the working directory contains other data.
$files = @('SKILL.md','agents/openai.yaml','assets/wjavis-small.png','assets/wjavis.png',
           'examples/calculator.wook.json','scripts/wook-javis.mjs')
$stage = Join-Path $tools ([guid]::NewGuid().ToString('N'))
$skill = Join-Path $stage 'wook-javis'
foreach ($file in $files) {
    $dest = Join-Path $skill $file
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dest) | Out-Null
    Copy-Item -LiteralPath "$root\skills\wook-javis\$file" -Destination $dest
}
$output = Join-Path $root 'artifacts\setup'
$filename = 'wJavis-Setup.exe'
if ($TestInstall) {
    $output = Join-Path $root 'artifacts\setup-test'
    $filename = 'wJavis-Setup-Test.exe'
    $flags += '/DTestInstall'
}
New-Item -ItemType Directory -Path $output -Force | Out-Null
& $compiler /Q "/O$output" "/DPublishDir=$publish" "/DSkillDir=$skill" @flags "$PSScriptRoot\wJavis.iss"
if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }
if ($SigningThumbprint) {
    & "$PSScriptRoot\Assert-ReleaseSigner.ps1" -Path $exe,"$output\$filename" -Thumbprint $SigningThumbprint
}
Get-Item -LiteralPath "$output\$filename" | Select-Object FullName,Length
