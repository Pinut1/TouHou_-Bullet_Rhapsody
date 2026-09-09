param([switch]$Rebuild)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

# User-approved deterministic cleanup, not another image generation call.
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourcePath = Join-Path $PSScriptRoot 'small_rock_v01_CONCEPT_ONLY.png'
$outputPath = Join-Path $PSScriptRoot 'small_rock_v02.png'
$comparisonPath = Join-Path $PSScriptRoot 'small_rock_v02_reisen_comparison.png'
foreach ($targetPath in @($outputPath, $comparisonPath)) {
    if ((Test-Path -LiteralPath $targetPath) -and !$Rebuild) {
        throw "Already exists; inspect before opting into -Rebuild: $targetPath"
    }
}

# Each row is the hand-cleaned inclusive silhouette span on a 24x16 grid.
$left  = @(10,8,6,5,3,2,2,1,1,0,0,0,1,1,2,5)
$right = @(12,13,16,19,20,21,21,22,22,23,23,23,22,21,21,18)
$paletteHex = @('#292A31','#44464D','#606169','#747780','#92949A','#B2B4B8','#696D62','#7D8172')
$palette = @($paletteHex | ForEach-Object { [System.Drawing.ColorTranslator]::FromHtml($_) })

function Test-Solid([int]$x, [int]$y) {
    return $y -ge 0 -and $y -lt 16 -and $x -ge $left[$y] -and $x -le $right[$y]
}

$source = [System.Drawing.Bitmap]::FromFile($sourcePath)
$rock = New-Object System.Drawing.Bitmap(24,16,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
try {
    for ($y=0; $y -lt 16; $y++) {
        for ($x=0; $x -lt 24; $x++) {
            if (!(Test-Solid $x $y)) {
                $rock.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(0,0,0,0))
                continue
            }
            # Snap the approved enlarged concept to its intended coarse grid,
            # then quantize to eight solid colors; never retain checkerboard pixels.
            $sx = [int][Math]::Floor(481 + ($x + 0.5) * 574 / 24)
            $sy = [int][Math]::Floor(334 + ($y + 0.5) * 384 / 16)
            $sample = $source.GetPixel($sx,$sy)
            $bestColor = $palette[0]
            $bestDistance = [double]::PositiveInfinity
            foreach ($candidate in $palette) {
                $distance = [Math]::Pow($sample.R-$candidate.R,2) +
                            [Math]::Pow($sample.G-$candidate.G,2) +
                            [Math]::Pow($sample.B-$candidate.B,2)
                if ($distance -lt $bestDistance) { $bestDistance=$distance; $bestColor=$candidate }
            }
            if (!(Test-Solid ($x-1) $y) -or !(Test-Solid ($x+1) $y) -or
                !(Test-Solid $x ($y-1)) -or !(Test-Solid $x ($y+1))) {
                $bestColor = $palette[0]
            }
            $rock.SetPixel($x,$y,$bestColor)
        }
    }
    $rock.Save($outputPath,[System.Drawing.Imaging.ImageFormat]::Png)

    # Existing Reisen_0 frame copied pixel-for-pixel for local reference only.
    # Unity's bottom-left rect (4,226,16,27) => PNG top-left (4,3).
    $reisen = [System.Drawing.Bitmap]::FromFile((Join-Path $projectRoot 'Assets/Sprite/Reisen.png'))
    $compare = New-Object System.Drawing.Bitmap(96,40,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $large = New-Object System.Drawing.Bitmap(768,320,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $backdrop=[System.Drawing.ColorTranslator]::FromHtml('#223D34')
        for ($y=0; $y -lt 40; $y++) { for ($x=0; $x -lt 96; $x++) { $compare.SetPixel($x,$y,$backdrop) } }
        # Same baseline (y=34) and same one-source-pixel scale for both objects.
        for ($y=0; $y -lt 27; $y++) { for ($x=0; $x -lt 16; $x++) {
            $pixel=$reisen.GetPixel(4+$x,$reisen.Height-226-27+$y)
            if ($pixel.A -gt 0) { $compare.SetPixel(20+$x,7+$y,$pixel) }
        } }
        for ($y=0; $y -lt 16; $y++) { for ($x=0; $x -lt 24; $x++) {
            $pixel=$rock.GetPixel($x,$y)
            if ($pixel.A -gt 0) { $compare.SetPixel(52+$x,18+$y,$pixel) }
        } }
        # Exact nearest-neighbor enlargement for inspection; no filtering.
        for ($y=0; $y -lt 320; $y++) { for ($x=0; $x -lt 768; $x++) {
            $large.SetPixel($x,$y,$compare.GetPixel([int][Math]::Floor($x/8),[int][Math]::Floor($y/8)))
        } }
        $large.Save($comparisonPath,[System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $reisen.Dispose(); $compare.Dispose(); $large.Dispose() }
} finally { $source.Dispose(); $rock.Dispose() }

# Validate the file that was actually written, not just the in-memory bitmap.
$check=[System.Drawing.Bitmap]::FromFile($outputPath)
try {
    $clear=0; $opaque=0; $partial=0
    $colors=New-Object 'System.Collections.Generic.HashSet[int]'
    for ($y=0; $y -lt $check.Height; $y++) { for ($x=0; $x -lt $check.Width; $x++) {
        $pixel=$check.GetPixel($x,$y)
        if ($pixel.A -eq 0) { $clear++ }
        elseif ($pixel.A -eq 255) { $opaque++; [void]$colors.Add($pixel.ToArgb()) }
        else { $partial++ }
    } }
    if ($check.Width -ne 24 -or $check.Height -ne 16 -or $clear -eq 0 -or
        $opaque -eq 0 -or $partial -ne 0 -or $colors.Count -gt 8) { throw 'Sprite validation failed' }
    [pscustomobject]@{Output=$outputPath; Width=$check.Width; Height=$check.Height;
        Format=$check.PixelFormat.ToString(); TransparentPixels=$clear; OpaquePixels=$opaque;
        PartialAlphaPixels=$partial; OpaqueColors=$colors.Count; Comparison=$comparisonPath} | ConvertTo-Json
} finally { $check.Dispose() }
