param([Parameter(Mandatory=$true)][string]$AssetDir, [string]$OutDir, [string]$OutPreview)
Add-Type -AssemblyName System.Drawing

# Builds the Order amulet sprites: the Cross Necklace chain recolored to the MultiEquip gold,
# holding a round medallion whose center carries the Order's color and a small glyph.
# Prints each Order's light color, which OrderRules.GlowColor uses for the companions' glow.
# Note: PowerShell variable names are case-insensitive, so no $C/$c style pairs here.

function Hex([string]$hex) { [System.Drawing.Color]::FromArgb(255, [Convert]::ToInt32($hex.Substring(0,2),16), [Convert]::ToInt32($hex.Substring(2,2),16), [Convert]::ToInt32($hex.Substring(4,2),16)) }
function Lum($col) { 0.299 * $col.R + 0.587 * $col.G + 0.114 * $col.B }

function Hsv([double]$hue, [double]$sat, [double]$val) {
    $hue = (($hue % 360) + 360) % 360
    $chroma = $val * $sat
    $x = $chroma * (1 - [Math]::Abs((($hue / 60) % 2) - 1))
    $m = $val - $chroma
    $rgb = switch ([int][Math]::Floor($hue / 60)) {
        0 { @($chroma, $x, 0) } 1 { @($x, $chroma, 0) } 2 { @(0, $chroma, $x) }
        3 { @(0, $x, $chroma) } 4 { @($x, 0, $chroma) } default { @($chroma, 0, $x) }
    }
    [System.Drawing.Color]::FromArgb(255, [int](($rgb[0] + $m) * 255), [int](($rgb[1] + $m) * 255), [int](($rgb[2] + $m) * 255))
}

$Outline = Hex '1F1D29'
$Gold = @('6B3F17','A0621F','D08F2C','F2C14E','FFE69A') | ForEach-Object { Hex $_ }
$GlyphColor = Hex 'F4F0FA'

# Order -> hue (degrees), saturation, glyph (7x7, 'x' = lit). Order matches OrderKind.
$Orders = [ordered]@{
    SwordOrderAmulet = @(0, 0.75, @(
        '......x',
        '.....xx',
        '....xx.',
        '.x.xx..',
        '..xx...',
        '.x.x...',
        'x......'))
    SpearOrderAmulet = @(18, 0.75, @(
        '....xxx',
        '.....xx',
        '....x.x',
        '...x...',
        '..x....',
        '.x.....',
        'x......'))
    YoyoOrderAmulet = @(52, 0.8, @(
        'x......',
        '.x.xxx.',
        '..xxxxx',
        '..xx.xx',
        '..xxxxx',
        '...xxx.',
        '.......'))
    FlailOrderAmulet = @(215, 0.25, @(
        'x......',
        '.x.....',
        '..x.x.x',
        '...xxx.',
        '..xxxxx',
        '...xxx.',
        '..x.x.x'))
    BoomerangOrderAmulet = @(38, 0.45, @(
        '...xx..',
        '..xxx..',
        '.xxx...',
        'xxx....',
        '.xxx...',
        '..xxx..',
        '...xx..'))
    WhipOrderAmulet = @(330, 0.65, @(
        'xx.....',
        'xx.....',
        '..x..x.',
        '...xx.x',
        '......x',
        '.....x.',
        '....x..'))
    MagicOrderAmulet = @(230, 0.7, @(
        '...x...',
        '...x...',
        '..xxx..',
        'xxxxxxx',
        '..xxx..',
        '...x...',
        '...x...'))
    BowOrderAmulet = @(125, 0.6, @(
        '.xx....',
        'x..x...',
        'x...x.x',
        'xxxxxxx',
        'x...x.x',
        'x..x...',
        '.xx....'))
    GunOrderAmulet = @(80, 0.45, @(
        '.......',
        'xxxxxxx',
        'xxxxxxx',
        'xx.x...',
        'xx.....',
        'xx.....',
        '.......'))
    MarksmanOrderAmulet = @(155, 0.6, @(
        '...x...',
        '..xxx..',
        '.x.x.x.',
        'xxx.xxx',
        '.x.x.x.',
        '..xxx..',
        '...x...'))
    SummonOrderAmulet = @(262, 0.6, @(
        '..xxx..',
        '.xxxxx.',
        'xx.x.xx',
        'xxxxxxx',
        'xxxxxxx',
        'x.x.x.x',
        '.......'))
    SentryOrderAmulet = @(280, 0.35, @(
        '...x...',
        '..xxx..',
        '..x.x..',
        '..xxx..',
        '.xxxxx.',
        '.x...x.',
        'xxxxxxx'))
    PickaxeOrderAmulet = @(185, 0.7, @(
        '..xxx..',
        '.x.x.x.',
        'x..x..x',
        '...x...',
        '...x...',
        '...x...',
        '...x...'))
    AxeOrderAmulet = @(28, 0.8, @(
        '..x.xx.',
        '..xxxxx',
        '..xxxxx',
        '..x.xx.',
        '..x....',
        '..x....',
        '..x....'))
    HammerOrderAmulet = @(300, 0.6, @(
        '.xxxxx.',
        'xxxxxxx',
        '.xxxxx.',
        '...x...',
        '...x...',
        '...x...',
        '..xxx..'))
    # Negative hue: the field sweeps every Order's color around the center.
    OrderOfEverything = @(-1, 0.65, @(
        '.......',
        '...x...',
        '..xxx..',
        '.xxxxx.',
        '..xxx..',
        '...x...',
        '.......'))
}

$ChainRows = 8
$MedallionSize = 13
$Width = 13
$Height = $ChainRows + $MedallionSize

# Chain: top rows of the Cross Necklace (a 2x-upscaled sprite), ranked by brightness onto the gold ramp.
$necklace = [System.Drawing.Bitmap]::FromFile("$AssetDir\Item_554.png")
$chain = New-Object 'object[,]' $Width, $ChainRows
$shades = @{}
for ($y = 0; $y -lt $ChainRows; $y++) { for ($x = 0; $x -lt $Width; $x++) {
    $col = $necklace.GetPixel($x * 2, $y * 2)
    if ($col.A -lt 128) { continue }
    $chain[$x, $y] = $col
    if ((Lum $col) -ge 40) { $shades[$col.ToArgb()] = Lum $col }
} }
$necklace.Dispose()

$sorted = @($shades.GetEnumerator() | Sort-Object Value)
$chainMap = @{}
for ($i = 0; $i -lt $sorted.Count; $i++) {
    $t = if ($sorted.Count -eq 1) { 0.5 } else { $i / ($sorted.Count - 1) }
    $chainMap[$sorted[$i].Key] = $Gold[[int][Math]::Round($t * ($Gold.Count - 1))]
}

function Get-Ramp([double]$hue, [double]$sat) {
    return @((Hsv $hue $sat 0.42), (Hsv $hue ($sat * 0.95) 0.68), (Hsv $hue ($sat * 0.75) 0.92))
}

function New-Amulet([string]$name) {
    $spec = $Orders[$name]
    $ramp = Get-Ramp $spec[0] $spec[1]
    $glyph = $spec[2]
    $rainbow = $spec[0] -lt 0
    $shadow = if ($rainbow) { $null } else { $ramp[0] }
    $canvas = New-Object 'object[,]' $Width, $Height

    for ($y = 0; $y -lt $ChainRows; $y++) { for ($x = 0; $x -lt $Width; $x++) {
        $col = $chain[$x, $y]
        if ($null -eq $col) { continue }
        $canvas[$x, $y] = if ((Lum $col) -lt 40) { $Outline } else { $chainMap[$col.ToArgb()] }
    } }

    # Medallion: outline ring, gold rim lit from the top-left, colored field shaded the same way.
    $mid = ($MedallionSize - 1) / 2.0
    $left = [int](($Width - $MedallionSize) / 2)
    for ($y = 0; $y -lt $MedallionSize; $y++) { for ($x = 0; $x -lt $MedallionSize; $x++) {
        $dx = $x - $mid; $dy = $y - $mid
        $dist = [Math]::Sqrt($dx * $dx + $dy * $dy)
        if ($dist -gt 6.4) { continue }
        $light = -($dx + $dy) / 8.0
        $shade = [int][Math]::Max(0, [Math]::Min(2, [Math]::Round(1 + $light)))
        $col = if ($dist -gt 5.5) { $Outline }
            elseif ($dist -gt 4.4) { $Gold[[int][Math]::Max(0, [Math]::Min(4, [Math]::Round(2 + $light * 2)))] }
            elseif ($rainbow) { (Get-Ramp ((([Math]::Atan2($dy, $dx) * 180 / [Math]::PI) + 360) % 360) $spec[1])[$shade] }
            else { $ramp[$shade] }
        $canvas[($left + $x), ($ChainRows + $y)] = $col
    } }

    # Glyph centered on the field, shadow first so the lit pixels sit on top.
    $gx = $left + 3; $gy = $ChainRows + 3
    for ($pass = 0; $pass -lt 2; $pass++) {
        for ($y = 0; $y -lt 7; $y++) { for ($x = 0; $x -lt 7; $x++) {
            if ($glyph[$y][$x] -ne 'x') { continue }
            if ($pass -eq 0) { if ($shadow) { $canvas[($gx + $x + 1), ($gy + $y + 1)] = $shadow } }
            else { $canvas[($gx + $x), ($gy + $y)] = $GlyphColor }
        } }
    }

    return , $canvas
}

function Save-Scaled($canvas, [string]$path, [int]$scale) {
    $bmp = New-Object System.Drawing.Bitmap ($Width * $scale), ($Height * $scale), ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    for ($y = 0; $y -lt $Height; $y++) { for ($x = 0; $x -lt $Width; $x++) {
        $col = $canvas[$x, $y]
        if ($null -eq $col) { continue }
        for ($j = 0; $j -lt $scale; $j++) { for ($i = 0; $i -lt $scale; $i++) { $bmp.SetPixel($x * $scale + $i, $y * $scale + $j, $col) } }
    } }
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

$sheetScale = 6
$perRow = 8
$rows = [Math]::Ceiling($Orders.Count / $perRow)
$sheet = $null
if ($OutPreview) {
    $sheet = New-Object System.Drawing.Bitmap ($perRow * ($Width + 2) * $sheetScale), ($rows * ($Height + 2) * $sheetScale)
    $graphics = [System.Drawing.Graphics]::FromImage($sheet)
    $graphics.Clear([System.Drawing.Color]::FromArgb(255, 63, 82, 151))
    $graphics.InterpolationMode = 'NearestNeighbor'
    $graphics.PixelOffsetMode = 'Half'
}

$index = 0
foreach ($name in $Orders.Keys) {
    $canvas = New-Amulet $name
    $file = Join-Path $OutDir "$name.png"
    Save-Scaled $canvas $file 2

    $light = (Get-Ramp $Orders[$name][0] $Orders[$name][1])[2]
    "{0,-22} {1:X2}{2:X2}{3:X2}" -f $name, $light.R, $light.G, $light.B

    if ($sheet) {
        $img = [System.Drawing.Image]::FromFile($file)
        $cx = ($index % $perRow) * ($Width + 2) + 1
        $cy = [Math]::Floor($index / $perRow) * ($Height + 2) + 1
        $graphics.DrawImage($img, $cx * $sheetScale, $cy * $sheetScale, $Width * $sheetScale, $Height * $sheetScale)
        $img.Dispose()
    }
    $index++
}

if ($sheet) {
    $graphics.Dispose()
    $sheet.Save($OutPreview)
    $sheet.Dispose()
}
