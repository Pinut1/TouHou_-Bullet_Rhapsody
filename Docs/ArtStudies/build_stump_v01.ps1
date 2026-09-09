param([switch]$Rebuild)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot=[System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$outputPath=Join-Path $PSScriptRoot 'stump_v01.png'
$comparisonPath=Join-Path $PSScriptRoot 'stump_v01_reisen_rock_comparison.png'
foreach($target in @($outputPath,$comparisonPath)) {
    if((Test-Path -LiteralPath $target) -and !$Rebuild) { throw "Already exists: $target (inspect before -Rebuild)" }
}
# Same editable, deterministic pixel-art workflow as small_rock_v02.
# 0=outline, 1..4=bark planes, 5=cut rings, 6=cut wood, 7=cut highlight.
$palette=@('#292A31','#473932','#654A39','#846046','#A17C53','#A78A62','#C7AD80','#E0C99B' |
    ForEach-Object { [System.Drawing.ColorTranslator]::FromHtml($_) })
$left = @(24,8,5,3,2,2,2,3,3,4,4,4,4,4,4,4,3,2,2,1,0,0,3,24)
$right=@(-1,15,18,20,21,21,21,20,20,19,19,19,19,19,19,19,20,21,21,22,23,23,21,-1)
$pixels=New-Object 'int[,]' 24,24
function Solid([int]$x,[int]$y) {
    if($y -lt 0 -or $y -ge 24 -or $x -lt $left[$y] -or $x -gt $right[$y]) {return $false}
    if($y -eq 21 -and (($x -ge 7 -and $x -le 8) -or ($x -ge 16 -and $x -le 17))) {return $false}
    if($y -eq 22 -and !(($x -ge 3 -and $x -le 5) -or ($x -ge 10 -and $x -le 14) -or ($x -ge 19 -and $x -le 21))) {return $false}
    return $true
}
function Span([int]$y,[int]$start,[int]$end,[int]$color) {
    for($x=$start;$x -le $end;$x++) { if(Solid $x $y) {$pixels[$x,$y]=$color} }
}
for($y=0;$y -lt 24;$y++) { for($x=0;$x -lt 24;$x++) {
    $pixels[$x,$y]=-1
    if(Solid $x $y) {
        $pixels[$x,$y]= if($x -lt 7){4}elseif($x -lt 13){3}elseif($x -lt 18){2}else{1}
    }
} }
# Broad bark grooves, avoiding noisy texture.
foreach($y in 9..18) { Span $y 7 7 1 }
foreach($y in 11..20) { Span $y 13 13 1 }
foreach($y in 9..16) { Span $y 18 18 1 }
Span 10 8 8 2; Span 11 8 8 2; Span 16 6 6 1; Span 17 5 6 1
Span 18 4 5 1; Span 19 3 4 1; Span 20 2 3 1
Span 14 12 12 2; Span 15 12 12 2; Span 18 14 14 2
Span 19 15 15 1; Span 20 15 15 1
Span 17 19 19 2; Span 18 20 20 2; Span 19 21 21 2
# Cut surface: elliptical foreshortening, two readable rings and one small split.
Span 2 6 17 6
Span 3 4 19 6
Span 4 3 20 6
Span 5 3 20 6
Span 6 4 19 6
Span 7 5 18 5
Span 8 7 16 3
Span 2 8 14 7
Span 3 6 8 7
Span 3 9 15 5
Span 4 6 7 5; Span 4 16 17 5
Span 5 6 6 5; Span 5 17 17 5
Span 6 7 16 5
Span 4 10 13 5; Span 5 9 10 5; Span 5 14 14 5
Span 5 11 13 7
Span 3 18 19 2; Span 4 17 18 2; Span 5 16 16 2
# Keep a one-pixel contour; transparent pixels are genuinely alpha zero.
for($y=0;$y -lt 24;$y++) { for($x=0;$x -lt 24;$x++) {
    if((Solid $x $y) -and (!(Solid ($x-1) $y) -or !(Solid ($x+1) $y) -or
        !(Solid $x ($y-1)) -or !(Solid $x ($y+1)))) {$pixels[$x,$y]=0}
} }
$stump=New-Object System.Drawing.Bitmap(24,24,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
try {
    for($y=0;$y -lt 24;$y++) { for($x=0;$x -lt 24;$x++) {
        $color=if($pixels[$x,$y] -lt 0){[System.Drawing.Color]::FromArgb(0,0,0,0)}else{$palette[$pixels[$x,$y]]}
        $stump.SetPixel($x,$y,$color)
    } }
    $stump.Save($outputPath,[System.Drawing.Imaging.ImageFormat]::Png)
    $reisen=[System.Drawing.Bitmap]::FromFile((Join-Path $projectRoot 'Assets/Sprite/Reisen.png'))
    $rock=[System.Drawing.Bitmap]::FromFile((Join-Path $PSScriptRoot 'small_rock_v02.png'))
    $comparison=New-Object System.Drawing.Bitmap(128,40,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $large=New-Object System.Drawing.Bitmap(1024,320,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $background=[System.Drawing.ColorTranslator]::FromHtml('#223D34')
        for($y=0;$y -lt 40;$y++) { for($x=0;$x -lt 128;$x++) {$comparison.SetPixel($x,$y,$background)} }
        # Baseline at y=34; original Reisen_0 is copied, not redrawn or resized.
        for($y=0;$y -lt 27;$y++) { for($x=0;$x -lt 16;$x++) {
            $p=$reisen.GetPixel(4+$x,$reisen.Height-226-27+$y)
            if($p.A -gt 0){$comparison.SetPixel(16+$x,7+$y,$p)}
        } }
        for($y=0;$y -lt 16;$y++) { for($x=0;$x -lt 24;$x++) {
            $p=$rock.GetPixel($x,$y); if($p.A -gt 0){$comparison.SetPixel(48+$x,18+$y,$p)}
        } }
        for($y=0;$y -lt 24;$y++) { for($x=0;$x -lt 24;$x++) {
            $p=$stump.GetPixel($x,$y); if($p.A -gt 0){$comparison.SetPixel(88+$x,11+$y,$p)}
        } }
        for($y=0;$y -lt 320;$y++) { for($x=0;$x -lt 1024;$x++) {
            $large.SetPixel($x,$y,$comparison.GetPixel([int][Math]::Floor($x/8),[int][Math]::Floor($y/8)))
        } }
        $large.Save($comparisonPath,[System.Drawing.Imaging.ImageFormat]::Png)
    } finally {$reisen.Dispose();$rock.Dispose();$comparison.Dispose();$large.Dispose()}
} finally {$stump.Dispose()}
$check=[System.Drawing.Bitmap]::FromFile($outputPath)
try {
    $clear=0;$opaque=0;$partial=0
    $colors=New-Object 'System.Collections.Generic.HashSet[int]'
    for($y=0;$y -lt $check.Height;$y++){for($x=0;$x -lt $check.Width;$x++){
        $p=$check.GetPixel($x,$y)
        if($p.A -eq 0){$clear++}elseif($p.A -eq 255){$opaque++;[void]$colors.Add($p.ToArgb())}else{$partial++}
    }}
    if($check.Width -ne 24 -or $check.Height -ne 24 -or $clear -eq 0 -or $opaque -eq 0 -or $partial -ne 0 -or $colors.Count -gt 8){throw 'PNG validation failed'}
    [pscustomobject]@{Output=$outputPath;Width=24;Height=24;Format=$check.PixelFormat.ToString();
        TransparentPixels=$clear;OpaquePixels=$opaque;PartialAlphaPixels=$partial;OpaqueColors=$colors.Count;Comparison=$comparisonPath} | ConvertTo-Json
} finally {$check.Dispose()}
