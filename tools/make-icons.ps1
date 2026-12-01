# Gera src/Galatica/Icon.ico e src/Galatica/Icon.bmp (32x32) a partir do sprite da nave do jogador.
# Uso: pwsh -File tools/make-icons.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'src/Galatica'

$rows = @(
    '.......W.......',
    '.......W.......',
    '......WWW......',
    '......WCW......',
    '......WCW......',
    '..R...WWW...R..',
    '..R..WWWWW..R..',
    '..W..WWRWW..W..',
    'R.W.WWRRRWW.W.R',
    'R.WWWWWRWWWWW.R',
    'WWWWWWWWWWWWWWW',
    'WW.WWWWWWWWW.WW',
    'W...BWWWWWB...W',
    '....BB.W.BB....',
    '.....B...B.....',
    '...............'
)
$palette = @{
    'W' = @(236, 236, 246); 'C' = @(90, 205, 255); 'R' = @(236, 52, 52); 'B' = @(70, 112, 255)
}

$size = 32
# BGRA, linha 0 = topo
$pixels = New-Object 'byte[]' ($size * $size * 4)
for ($y = 0; $y -lt $size; $y++) {
    for ($x = 0; $x -lt $size; $x++) {
        $i = ($y * $size + $x) * 4
        # fundo: azul-noite opaco com borda, para boa leitura na barra de tarefas
        $pixels[$i] = 40; $pixels[$i + 1] = 12; $pixels[$i + 2] = 10; $pixels[$i + 3] = 255
    }
}
for ($sy = 0; $sy -lt $rows.Count; $sy++) {
    for ($sx = 0; $sx -lt 15; $sx++) {
        $ch = [string]$rows[$sy][$sx]
        if (-not $palette.ContainsKey($ch)) { continue }
        $c = $palette[$ch]
        for ($dy = 0; $dy -lt 2; $dy++) {
            for ($dx = 0; $dx -lt 2; $dx++) {
                $px = 1 + $sx * 2 + $dx; $py = 1 + $sy * 2 + $dy
                if ($px -ge $size -or $py -ge $size) { continue }
                $i = ($py * $size + $px) * 4
                $pixels[$i] = [byte]$c[2]; $pixels[$i + 1] = [byte]$c[1]; $pixels[$i + 2] = [byte]$c[0]; $pixels[$i + 3] = 255
            }
        }
    }
}

function Get-BottomUp([byte[]]$src) {
    $dst = New-Object 'byte[]' $src.Length
    $stride = $size * 4
    for ($y = 0; $y -lt $size; $y++) {
        [Array]::Copy($src, $y * $stride, $dst, ($size - 1 - $y) * $stride, $stride)
    }
    return , $dst
}
$bottomUp = Get-BottomUp $pixels

function New-InfoHeader([int]$height, [int]$imageSize) {
    $ms = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter($ms)
    $w.Write([int]40); $w.Write([int]$size); $w.Write([int]$height)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]0); $w.Write([int]$imageSize)
    $w.Write([int]2835); $w.Write([int]2835); $w.Write([int]0); $w.Write([int]0)
    $w.Flush()
    return , $ms.ToArray()
}

# ---- Icon.bmp
$bmpInfo = New-InfoHeader $size $bottomUp.Length
$fileSize = 14 + $bmpInfo.Length + $bottomUp.Length
$ms = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($ms)
$w.Write([byte][char]'B'); $w.Write([byte][char]'M'); $w.Write([int]$fileSize); $w.Write([int]0); $w.Write([int](14 + $bmpInfo.Length))
$w.Write($bmpInfo); $w.Write($bottomUp); $w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $outDir 'Icon.bmp'), $ms.ToArray())

# ---- Icon.ico (DIB 32 bpp + máscara AND)
$mask = New-Object 'byte[]' ($size * 4)   # 32 px por linha = 4 bytes, todos opacos
$icoInfo = New-InfoHeader ($size * 2) ($bottomUp.Length + $mask.Length)
$imageBytes = $icoInfo.Length + $bottomUp.Length + $mask.Length
$ms = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($ms)
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]1)
$w.Write([byte]$size); $w.Write([byte]$size); $w.Write([byte]0); $w.Write([byte]0)
$w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$imageBytes); $w.Write([int]22)
$w.Write($icoInfo); $w.Write($bottomUp); $w.Write($mask); $w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $outDir 'Icon.ico'), $ms.ToArray())

Write-Host "Icons written to $outDir"
