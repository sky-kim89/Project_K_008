$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$floorRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path
$floorDestination = Join-Path $floorRoot 'Assets/_project/3.Textures/SoulFloors'
$floorRuntime = Get-Content -Raw -Encoding UTF8 (Join-Path $floorRoot 'Assets/_project/1.Script/InGame/SoulMercenaries/View/SoulSprites.cs')
$floorMasks = [regex]::Match($floorRuntime, 'public static int ReduceWallMask\(int mask\)\s*\{[\s\S]*?\n        \}').Value
$floorConstants = [regex]::Match($floorRuntime, 'public const int WallN = [^;]+;').Value
if (!$floorMasks -or !$floorConstants) { throw 'Missing runtime wall rules.' }
$floorWalls = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'WallCompiler.cs')
$floorWalls = $floorWalls.Replace('__MASK_CONSTANTS__', $floorConstants).Replace('__MASK_METHOD__', $floorMasks)
$floorWalls = $floorWalls.Replace('Build(string directory)', 'Build(string directory, string destination, int floorNumber)')
$floorWalls = $floorWalls.Replace('"ground-source.png"', '"A-source.png"').Replace('Resize(floorSource, 256)', 'Resize(floorSource, 32)')
$floorWalls = $floorWalls.Replace('floor.Save(Path.Combine(directory, "floor1_ground.png"), ImageFormat.Png);', '')
$floorWalls = $floorWalls.Replace('Path.Combine(directory, "floor1_walls.png")', 'Path.Combine(destination, "floor" + floorNumber + "_walls.png")')
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition $floorWalls
$floorMaterials = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot 'MaterialCompiler.cs')
$floorMaterials = $floorMaterials.Replace('Build(string directory, string destination)', 'Build(string directory, string destination, int floorNumber)')
$floorMaterials = $floorMaterials.Replace('"floor1_', '"floor" + floorNumber + "_')
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition $floorMaterials
foreach ($floorNumber in 9..10) {
    $floorSource = Join-Path $PSScriptRoot "../Sources/floor$floorNumber"
    $floorSheet = [System.Drawing.Bitmap]::FromFile((Join-Path $floorSource 'materials-source.png'))
    try {
        for ($floorPart = 0; $floorPart -lt 4; $floorPart++) {
            $floorRect = [System.Drawing.Rectangle]::new(($floorPart % 2) * ($floorSheet.Width / 2), [math]::Floor($floorPart / 2) * ($floorSheet.Height / 2), $floorSheet.Width / 2, $floorSheet.Height / 2)
            $floorTile = $floorSheet.Clone($floorRect, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try { $floorTile.Save((Join-Path $floorSource "$([char](65 + $floorPart))-source.png"), [System.Drawing.Imaging.ImageFormat]::Png) }
            finally { $floorTile.Dispose() }
        }
    } finally { $floorSheet.Dispose() }
    [FloorVariationAssets]::Build($floorSource, $floorDestination, $floorNumber)
    [GeneratedFloorTiles]::Build($floorSource, $floorDestination, $floorNumber)
    Write-Output "Floor ${floorNumber}: 4 seamless materials / 8 decorations / 47 connected wall shapes verified."
}
