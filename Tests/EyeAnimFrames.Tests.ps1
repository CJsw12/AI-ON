$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dir = Join-Path $root 'Assets/Resources/EyeAnim'
function Check([bool]$ok, [string]$message) { if (!$ok) { throw $message } }

$infos = @(Get-ChildItem $dir -Filter '*_Eyes.txt')
Check ($infos.Count -ge 1) 'No eye frame sets in Assets/Resources/EyeAnim.'
Add-Type -AssemblyName System.Drawing
foreach ($info in $infos) {
    $key = $info.Name -replace '_Eyes\.txt$', ''
    $atlasPath = Join-Path $dir "${key}_EyeFrames.jpg"
    Check (Test-Path $atlasPath) "$key has no _EyeFrames.jpg."
    Check (Test-Path "$atlasPath.meta") "$key atlas has no .meta."
    Check (Test-Path "$($info.FullName).meta") "$key info has no .meta."
    Check (Test-Path (Join-Path $root "Assets/Resources/$key.png")) "$key has no source portrait."
    $lines = Get-Content $info.FullName
    $crop = ($lines | Where-Object { $_ -like 'crop *' }) -split ' '
    $grid = ($lines | Where-Object { $_ -like 'grid *' }) -split ' '
    Check ($crop.Count -eq 5 -and $grid.Count -eq 3) "$key info must have 'crop x y w h' and 'grid rows columns'."
    $img = [System.Drawing.Image]::FromFile($atlasPath)
    try {
        Check ($img.Width -eq [int]$crop[3] * [int]$grid[2] -and $img.Height -eq [int]$crop[4] * [int]$grid[1]) "$key atlas size does not match crop x grid."
    } finally { $img.Dispose() }
    $meta = Get-Content "$atlasPath.meta" -Raw
    Check ($meta -match 'nPOTScale: 0' -and $meta -match 'enableMipMap: 0' -and $meta -match 'wrapU: 1' -and $meta -match 'wrapV: 1') "$key atlas must keep its size (nPOTScale 0), no mipmaps, clamped edges."
}
$match = Get-Content (Join-Path $root 'Assets/Scripts/GameController.GazeEyeMatch.cs') -Raw -Encoding UTF8
Check ($match -match '"EyeAnim/" \+ matchPicture \+ "_EyeFrames"') 'Eye match does not load the eye frames.'
Write-Output "PASS eye frames: $($infos.Count) professor sets with matching atlas, info and import settings."
