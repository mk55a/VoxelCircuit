# Turns a Unity Recorder clip into a README GIF, matching the ones in Docs/Media (640 px wide, 15 fps, own palette).
# Needs ffmpeg on the PATH.
#
# Example: .\Tools\Media\make_gif.ps1 Recordings\Movie_011.mp4 menu-ring -Start 2 -Length 8
# Gameplay with the city scrolling behind changes every pixel every frame, so it makes big GIFs. For those use
# -Fps 12 -Width 560 -Colors 128 -Dither none and keep it under about 10 s.
param(
    [Parameter(Mandatory = $true)][string]$Clip,      # the recorded .mp4
    [Parameter(Mandatory = $true)][string]$Name,      # GIF name without extension, saved to Docs/Media
    [double]$Start = 0,                               # seconds to skip at the beginning
    [double]$Length = 0,                              # seconds to keep (0 = to the end)
    [int]$Fps = 15,
    [int]$Width = 640,
    [int]$Colors = 256,                               # fewer colours = smaller file
    [ValidateSet('bayer', 'none', 'sierra2_4a')][string]$Dither = 'bayer'
)

$out = Join-Path (Join-Path $PSScriptRoot '..\..\Docs\Media') "$Name.gif"
$use = if ($Dither -eq 'bayer') { 'dither=bayer:bayer_scale=4' } else { "dither=$Dither" }
$filter = "fps=$Fps,scale=${Width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=${Colors}:stats_mode=diff[p];[b][p]paletteuse=${use}:diff_mode=rectangle"
$timing = @('-ss', "$Start")
if ($Length -gt 0) { $timing += @('-t', "$Length") }

ffmpeg -v error -y @timing -i $Clip -filter_complex $filter $out
if ($LASTEXITCODE -eq 0) {
    $size = (Get-Item $out).Length / 1MB
    'Saved {0} ({1:N1} MB)' -f (Resolve-Path $out), $size
    if ($size -gt 10) { 'Over 10 MB: try a shorter -Length, or -Fps 12 / -Width 560.' }
}
