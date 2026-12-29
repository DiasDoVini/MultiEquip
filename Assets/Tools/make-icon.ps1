param([Parameter(Mandatory=$true)][string]$AssetDir, [string]$OutItem, [string]$OutIcon, [string]$OutPreview, [int]$Size = 24, [int]$ClipMargin = 1)
Add-Type -AssemblyName System.Drawing

# Note: PowerShell variable names are case-insensitive, so no $C/$c style pairs here.
$Center = ($Size - 1) / 2.0

function Hex([string]$hex) { [System.Drawing.Color]::FromArgb(255, [Convert]::ToInt32($hex.Substring(0,2),16), [Convert]::ToInt32($hex.Substring(2,2),16), [Convert]::ToInt32($hex.Substring(4,2),16)) }

$Outline = Hex '1F1D29'
$MetalRamp  = @('3C3A48','535064','68647E','9989A5','CDC6DA') | ForEach-Object { Hex $_ }
$AccentRamp = @('6B3F17','A0621F','D08F2C','F2C14E','FFE69A') | ForEach-Object { Hex $_ }

function Lum($col) { 0.299 * $col.R + 0.587 * $col.G + 0.114 * $col.B }

# Loads a 2x-upscaled sprite as a native-resolution grid of colors ($null = transparent).
function Load-Native([string]$path) {
    $bmp = [System.Drawing.Bitmap]::FromFile($path)
    $w = [int]($bmp.Width / 2); $h = [int]($bmp.Height / 2)
    $grid = New-Object 'object[,]' $w, $h
    for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) {
        $col = $bmp.GetPixel($x * 2, $y * 2)
        if ($col.A -ge 128) { $grid[$x, $y] = $col }
    } }
    $bmp.Dispose()
    return @{ W = $w; H = $h; Px = $grid }
}

# Near-black stays outline; other colors are ranked by brightness inside their region
# (handle or head) and spread over that region's ramp, so shading survives the recolor.
function Recolor($sprite, [scriptblock]$isHandle) {
    $regions = @{ head = @{}; handle = @{} }
    for ($y = 0; $y -lt $sprite.H; $y++) { for ($x = 0; $x -lt $sprite.W; $x++) {
        $col = $sprite.Px[$x, $y]
        if ($null -eq $col -or (Lum $col) -lt 40) { continue }
        $region = if (& $isHandle $x $y $col) { 'handle' } else { 'head' }
        $regions[$region][$col.ToArgb()] = Lum $col
    } }

    $maps = @{}
    foreach ($region in 'head', 'handle') {
        $ramp = if ($region -eq 'handle') { $AccentRamp } else { $MetalRamp }
        $sorted = @($regions[$region].GetEnumerator() | Sort-Object Value)
        $map = @{}
        for ($i = 0; $i -lt $sorted.Count; $i++) {
            $t = if ($sorted.Count -eq 1) { 0.5 } else { $i / ($sorted.Count - 1) }
            $map[$sorted[$i].Key] = $ramp[[int][Math]::Round($t * ($ramp.Count - 1))]
        }
        $maps[$region] = $map
    }

    $out = New-Object 'object[,]' $sprite.W, $sprite.H
    for ($y = 0; $y -lt $sprite.H; $y++) { for ($x = 0; $x -lt $sprite.W; $x++) {
        $col = $sprite.Px[$x, $y]
        if ($null -eq $col) { continue }
        if ((Lum $col) -lt 40) { $out[$x, $y] = $Outline; continue }
        $region = if (& $isHandle $x $y $col) { 'handle' } else { 'head' }
        $out[$x, $y] = $maps[$region][$col.ToArgb()]
    } }
    return @{ W = $sprite.W; H = $sprite.H; Px = $out }
}

# Quarter turns counter-clockwise; 90 degree steps keep pixel art crisp.
function Rotate($sprite, [int]$turns) {
    $cur = $sprite
    for ($k = 0; $k -lt $turns; $k++) {
        $w = $cur.W; $h = $cur.H
        $out = New-Object 'object[,]' $h, $w
        for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) { $out[$y, ($w - 1 - $x)] = $cur.Px[$x, $y] } }
        $cur = @{ W = $h; H = $w; Px = $out }
    }
    return $cur
}

$canvas = New-Object 'object[,]' $Size, $Size

# Puts the sprite's tip in the corner given by the outward diagonal ($dx, $dy) and cuts
# whatever would cross the center into the opposite arm.
function Place($sprite, [int]$dx, [int]$dy, [int]$margin = $ClipMargin) {
    $ox = if ($dx -gt 0) { $Size - $sprite.W } else { 0 }
    $oy = if ($dy -gt 0) { $Size - $sprite.H } else { 0 }
    for ($y = 0; $y -lt $sprite.H; $y++) { for ($x = 0; $x -lt $sprite.W; $x++) {
        $col = $sprite.Px[$x, $y]
        if ($null -eq $col) { continue }
        $px = $ox + $x; $py = $oy + $y
        if ((($px - $Center) * $dx + ($py - $Center) * $dy) -lt -$margin) { continue }
        $script:canvas[$px, $py] = $col
    } }
}

$isRed = { param($x, $y, $col) $col.R -gt ($col.G + 40) }

# Original sprites all point up-right. Handle regions picked from the native pixel dumps.
$sword  = Recolor (Load-Native "$AssetDir\Item_653.png") { param($x, $y, $col) ($x - $y) -le -5 }
$hammer = Recolor (Load-Native "$AssetDir\Item_654.png") { param($x, $y, $col) $y -ge 10 -and $x -le 10 }
$wrench = Recolor (Load-Native "$AssetDir\Item_509.png") $isRed
$pliers = Recolor (Load-Native "$AssetDir\Item_510.png") $isRed

Place (Rotate $hammer 1) -1 -1    # up-left
Place (Rotate $wrench 2) -1  1    # down-left
Place (Rotate $pliers 3)  1  1    # down-right
Place $sword              1 -1 5  # up-right, drawn last so its hilt reaches the center

# Small gold hub over the crossing handles.
$hub = @(
    '.oo.',
    'oxbo',
    'obmo',
    '.oo.')
$hubColors = @{ o = $Outline; x = $AccentRamp[4]; b = $AccentRamp[3]; m = $AccentRamp[1] }
$hubStart = [int][Math]::Floor($Center - 1)
for ($y = 0; $y -lt $hub.Count; $y++) { for ($x = 0; $x -lt $hub.Count; $x++) {
    $ch = [string]$hub[$y][$x]
    if ($ch -ne '.') { $canvas[($hubStart + $x), ($hubStart + $y)] = $hubColors[$ch] }
} }

function Save-Scaled([string]$path, [int]$scale, [int]$outSize = $Size * $scale) {
    $pad = [int](($outSize - $Size * $scale) / 2)
    $bmp = New-Object System.Drawing.Bitmap $outSize, $outSize, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    for ($y = 0; $y -lt $Size; $y++) { for ($x = 0; $x -lt $Size; $x++) {
        $col = $canvas[$x, $y]
        if ($null -eq $col) { continue }
        for ($j = 0; $j -lt $scale; $j++) { for ($i = 0; $i -lt $scale; $i++) { $bmp.SetPixel($pad + $x * $scale + $i, $pad + $y * $scale + $j, $col) } }
    } }
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

if ($OutItem) { Save-Scaled $OutItem 2 }
# The mod browser wants exactly 80x80; use the largest whole scale and center it.
if ($OutIcon) { Save-Scaled $OutIcon ([int][Math]::Floor(80 / $Size)) 80 }
if ($OutPreview) { Save-Scaled $OutPreview 10 }
"ok"
