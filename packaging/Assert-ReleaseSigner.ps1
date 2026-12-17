# Match the requested Authenticode signer without adding trust to the Windows account.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string[]]$Path,
    [Parameter(Mandatory)][ValidatePattern('\A[0-9A-Fa-f]{40}\z')][string]$Thumbprint
)
$ErrorActionPreference = 'Stop'
foreach ($file in $Path) {
    $sig = Get-AuthenticodeSignature -LiteralPath $file
    $cert = $sig.SignerCertificate
    if ($sig.SignatureType -ne 'Authenticode' -or $cert.Thumbprint -ne $Thumbprint -or !$sig.TimeStamperCertificate) {
        throw "Unexpected Authenticode signer or missing timestamp on $file"
    }
    # Windows PowerShell reports CERT_E_UNTRUSTEDROOT as UnknownError.
    # Match the localized Windows error, never accept an arbitrary UnknownError.
    $selfSigned = $cert.Subject -eq $cert.Issuer -and
        $sig.Status -in 'UnknownError','NotTrusted' -and
        $sig.StatusMessage -eq ([ComponentModel.Win32Exception]0x800B0109).Message
    if ($sig.Status -ne 'Valid' -and !$selfSigned) {
        throw "Signature check failed for $file. $($sig.StatusMessage)"
    }
}
