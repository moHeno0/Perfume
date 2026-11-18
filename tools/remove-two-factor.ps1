# Deletes the files that belonged to two-factor authentication and removes the QR package.
# Run from the solution root:  powershell -ExecutionPolicy Bypass -File .\tools\remove-two-factor.ps1
$ErrorActionPreference = 'Continue'

$files = @(
    'src\Perfume.Web\Security\AdminMfaResultHandler.cs',
    'src\Perfume.Web\Features\Manage\Views\TwoFactor.cshtml',
    'src\Perfume.Web\Features\Manage\Views\RecoveryCodes.cshtml',
    'src\Perfume.Web\Features\Account\Views\LoginWith2fa.cshtml',
    'src\Perfume.Web\Features\Account\Views\LoginWithRecoveryCode.cshtml'
)

foreach ($file in $files) {
    if (Test-Path $file) {
        Remove-Item $file -Force
        Write-Host "Removed $file"
    }
}

dotnet remove src/Perfume.Web package QRCoder
Write-Host "`nDone. Now run: dotnet build"
