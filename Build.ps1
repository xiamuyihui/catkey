param([string]$Destination = (Join-Path $PSScriptRoot 'KeyPaw.exe'))

$ErrorActionPreference = 'Stop'
$frameworkParent = Join-Path $env:WINDIR 'Microsoft.NET'
$framework = Join-Path $frameworkParent 'Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $frameworkParent 'Framework\v4.0.30319'
}

$sourcePath = Join-Path $PSScriptRoot 'src'
$assetsPath = Join-Path $PSScriptRoot 'assets'
$compiler = Join-Path $framework 'csc.exe'
$wpfPath = Join-Path $framework 'WPF'
$references = @(
    (Join-Path $wpfPath 'WindowsBase.dll')
    (Join-Path $wpfPath 'PresentationCore.dll')
    (Join-Path $wpfPath 'PresentationFramework.dll')
    (Join-Path $framework 'System.Windows.Forms.dll')
    (Join-Path $framework 'System.Drawing.dll')
    (Join-Path $framework 'System.Xaml.dll')
)
$sources = @(Get-ChildItem -LiteralPath $sourcePath -Filter '*.cs' -File | ForEach-Object FullName)
$resources = @{
    'cat-avatar.png' = 'Avatar'
    'cat-variants.png' = 'Cats'
    'paw-avatar.png' = 'AvatarPaw'
    'paw-variants.png' = 'Paws'
    'frame-key-inbetweens.png' = 'KeyInbetweens'
    'frame-mouse-inbetweens.png' = 'MouseInbetweens'
    'frame-yawn.png' = 'FramesYawn'
    'frame-coffee.png' = 'FramesCoffee'
    'black-keys.png' = 'BlackKeys'
    'black-between-head.png' = 'Between-head'
    'black-between-leftKey.png' = 'Between-leftKey'
    'black-between-rightKey.png' = 'Between-rightKey'
    'black-between-yawn.png' = 'Between-yawn'
    'black-between-drink.png' = 'Between-drink'
    'black-yawn.png' = 'BlackYawn'
    'black-coffee.png' = 'BlackCoffee'
    'black-mouse-four.png' = 'BlackMouseFour'
    'black-mouse-six.png' = 'BlackMouseSix'
    'black-head.png' = 'BlackHead'
}
$resourceArgs = @($resources.GetEnumerator() | ForEach-Object {
    $assetPath = Join-Path $assetsPath $_.Key
    "/resource:$assetPath,KeyPaw.$($_.Value).png"
})
$icon = Join-Path $assetsPath 'pet.ico'
$manifest = Join-Path $sourcePath 'app.manifest'
$referenceArgs = @($references | ForEach-Object { "/reference:$_" })
$flags = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', "/out:$destination",
    "/win32manifest:$manifest", "/win32icon:$icon")
& $compiler $flags $referenceArgs $resourceArgs $sources
if ($LASTEXITCODE -ne 0) {
    throw "KeyPaw build failed with exit code $LASTEXITCODE."
}
Write-Output $destination
