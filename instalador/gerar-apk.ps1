<#
.SYNOPSIS
Gera a APK Android de release do Minha Comanda.

.DESCRIPTION
Use uma versão semântica (por exemplo, 1.2.0). A assinatura de distribuição é opcional
localmente; sem keystore, o Android assina com a chave de depuração, que não serve para
atualizar uma instalação distribuída anteriormente.
#>
param(
    [Parameter(Mandatory = $true)]
    [string] $Versao,
    [string] $Saida = (Join-Path (Split-Path $PSScriptRoot -Parent) 'artefatos'),
    [switch] $ExigirAssinatura
)

$ErrorActionPreference = 'Stop'

if ($Versao -notmatch '^(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)(?:-[0-9A-Za-z.-]+)?$') {
    throw "Versão inválida: '$Versao'. Use o formato 1.2.0 ou 1.2.0-beta.1."
}

if ([int]$Matches.minor -gt 99 -or [int]$Matches.patch -gt 99) {
    throw "Versão '$Versao': os componentes menor e correção devem ser menores ou iguais a 99."
}

$codigoVersao = [int]$Matches.major * 10000 + [int]$Matches.minor * 100 + [int]$Matches.patch
$versaoExibida = ($Versao -split '-')[0]
$keystore = "$env:MINHACOMANDA_ANDROID_KEYSTORE".Trim()
$alias = "$env:MINHACOMANDA_ANDROID_ALIAS".Trim()
$senha = "$env:MINHACOMANDA_ANDROID_KEYSTORE_PASSWORD"
$publicacao = Join-Path ([IO.Path]::GetTempPath()) ("MinhaComanda-apk-" + [Guid]::NewGuid().ToString('N'))
$projeto = Join-Path (Split-Path $PSScriptRoot -Parent) 'MinhaComanda\MinhaComanda.csproj'

if ($ExigirAssinatura -and (-not $keystore -or -not $alias -or -not $senha)) {
    throw 'Defina MINHACOMANDA_ANDROID_KEYSTORE, MINHACOMANDA_ANDROID_ALIAS e MINHACOMANDA_ANDROID_KEYSTORE_PASSWORD para uma APK assinada de distribuição.'
}

$parametrosAssinatura = @()
if ($keystore -or $alias -or $senha) {
    if (-not ($keystore -and $alias -and $senha)) {
        throw 'A configuração de assinatura está incompleta. Informe caminho, alias e senha.'
    }
    if (-not (Test-Path -LiteralPath $keystore -PathType Leaf)) {
        throw "Keystore Android não encontrado: $keystore"
    }

    $parametrosAssinatura = @(
        '-p:AndroidKeyStore=true'
        "-p:AndroidSigningKeyStore=$keystore"
        "-p:AndroidSigningKeyAlias=$alias"
        '-p:AndroidSigningStorePass=env:MINHACOMANDA_ANDROID_KEYSTORE_PASSWORD'
        '-p:AndroidSigningKeyPass=env:MINHACOMANDA_ANDROID_KEYSTORE_PASSWORD'
    )
} elseif ($ExigirAssinatura) {
    throw 'A assinatura de distribuição é obrigatória neste modo.'
} else {
    Write-Warning 'Sem keystore configurado: será gerada uma APK assinada com a chave de depuração, adequada apenas para validação local.'
}

try {
    & dotnet publish $projeto -f net11.0-android -c Release -o $publicacao --nologo `
        "-p:ApplicationDisplayVersion=$versaoExibida" `
        "-p:ApplicationVersion=$codigoVersao" `
        '-p:PublishTrimmed=false' `
        '-p:AndroidPackageFormat=apk' @parametrosAssinatura
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish falhou com código $LASTEXITCODE."
    }

    $gerado = Get-ChildItem -LiteralPath $publicacao -Filter '*-Signed.apk' -File | Select-Object -First 1
    if (-not $gerado) {
        $gerado = Get-ChildItem -LiteralPath $publicacao -Filter '*.apk' -File | Select-Object -First 1
    }
    if (-not $gerado) {
        throw "Nenhuma APK foi encontrada em '$publicacao'."
    }

    New-Item -ItemType Directory -Path $Saida -Force | Out-Null
    $destino = Join-Path $Saida "MinhaComanda-$Versao-android.apk"
    Copy-Item -LiteralPath $gerado.FullName -Destination $destino -Force
    Write-Host ("APK gerada: {0} ({1:N1} MB)" -f $destino, ((Get-Item $destino).Length / 1MB))
    return $destino
} finally {
    if (Test-Path -LiteralPath $publicacao) {
        Remove-Item -LiteralPath $publicacao -Recurse -Force
    }
}
