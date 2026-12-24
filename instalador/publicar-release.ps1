<#
.SYNOPSIS
Gera localmente a APK assinada da tag e publica uma GitHub Release.
#>
param(
    [Parameter(Mandatory = $true)]
    [string] $Tag,
    [string] $Remoto = 'origin'
)

$ErrorActionPreference = 'Stop'
if ($Tag -notmatch '^v\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$') {
    throw 'Use uma tag como v1.2.0 ou v1.2.0-beta.1.'
}

$raiz = Split-Path $PSScriptRoot -Parent
$url = (& git -C $raiz remote get-url $Remoto).Trim()
if ($LASTEXITCODE -ne 0 -or $url -notmatch 'github\.com[:/](?<repo>[^/]+/[^/]+?)(\.git)?/?$') {
    throw "O remoto '$Remoto' deve apontar para um repositório GitHub."
}
$repositorio = $Matches.repo
& gh auth status
if ($LASTEXITCODE -ne 0) { throw 'Autentique o GitHub CLI com gh auth login.' }
& git -C $raiz rev-parse --verify "refs/tags/$Tag" | Out-Null
if ($LASTEXITCODE -ne 0) { throw "A tag local $Tag não existe. Crie-a antes de publicar." }

$copia = Join-Path ([IO.Path]::GetTempPath()) ("MinhaComanda-release-" + [Guid]::NewGuid().ToString('N'))
$saida = Join-Path $raiz 'artefatos'
& git -C $raiz worktree add --detach $copia "refs/tags/$Tag"
if ($LASTEXITCODE -ne 0) { throw 'Não foi possível preparar o código da tag.' }
try {
    $gerador = Join-Path $copia 'instalador\gerar-apk.ps1'
    $apk = & $gerador -Versao $Tag.Substring(1) -Saida $saida -ExigirAssinatura | Select-Object -Last 1
} finally {
    & git -C $raiz worktree remove --force $copia
    if ($LASTEXITCODE -ne 0) { Write-Warning "Remova a cópia temporária com git worktree remove: $copia" }
}

& git -C $raiz push $Remoto "refs/tags/$Tag"
if ($LASTEXITCODE -ne 0) { throw 'Falha ao enviar a tag ao remoto.' }
$argumentos = @('release', 'create', $Tag, $apk, '--repo', $repositorio, '--verify-tag', '--title', "Minha Comanda $($Tag.Substring(1))", '--generate-notes')
if ($Tag.Contains('-')) { $argumentos += '--prerelease' }
& gh @argumentos
if ($LASTEXITCODE -ne 0) { throw 'Falha ao criar a Release. A tag e a APK local foram preservadas.' }
Write-Host "Release publicada: https://github.com/$repositorio/releases/tag/$Tag"
