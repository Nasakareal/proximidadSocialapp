$ErrorActionPreference = "Stop"

Set-Location $PSScriptRoot

$keystore = "$env:USERPROFILE\AndroidKeys\proximidadsocial.keystore"
$expectedSha1 = "C0:40:E9:6A:AB:B8:F3:4A:8E:63:C4:B9:AA:47:88:A2:B5:87:60:C1"

if (!(Test-Path $keystore)) {
    throw "No se encontro el Keystore de publicacion."
}

$password = Read-Host "Contrasena del Keystore" -AsSecureString
$passwordFile = [System.IO.Path]::GetTempFileName()

try {
    $plain = [System.Net.NetworkCredential]::new("", $password).Password
    [System.IO.File]::WriteAllText($passwordFile, $plain)
    $plain = $null

    dotnet publish .\ProximidadSocialApp.csproj `
        -f net10.0-android `
        -c Release `
        -p:AndroidPackageFormats=aab `
        -p:AndroidKeyStore=true `
        "-p:AndroidSigningKeyStore=$keystore" `
        -p:AndroidSigningKeyAlias=proximidadsocial `
        "-p:AndroidSigningKeyPass=file:$passwordFile" `
        "-p:AndroidSigningStorePass=file:$passwordFile"

    if ($LASTEXITCODE -ne 0) {
        throw "Error durante la publicacion."
    }

    $aab = Join-Path $PSScriptRoot "bin\Release\net10.0-android\publish\mx.gob.michoacan.proximidadsocial-Signed.aab"

    if (!(Test-Path $aab)) {
        throw "No se encontro el AAB firmado."
    }

    jarsigner -verify $aab

    if ($LASTEXITCODE -ne 0) {
        throw "La firma del AAB no es valida."
    }

    $certificate = keytool -printcert -jarfile $aab | Out-String

    if ($LASTEXITCODE -ne 0 -or !$certificate.Contains($expectedSha1)) {
        throw "La firma no coincide con Google Play."
    }

    Write-Host "AAB firmado correctamente" -ForegroundColor Green

    explorer.exe "/select,`"$aab`""
}
finally {
    Remove-Item $passwordFile -Force
    $password.Dispose()
}