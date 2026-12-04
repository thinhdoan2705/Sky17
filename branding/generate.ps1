<#
.SYNOPSIS
  Regenerates every app icon and web logo from the Express Sky17 artwork in branding/source.

.DESCRIPTION
  Windows PowerShell 5.1 (System.Drawing). Run after replacing any file in branding/source:
    powershell -ExecutionPolicy Bypass -File branding/generate.ps1
  Outputs (all committed):
    src/Sky17.Web/wwwroot/brand/   logo.png, logo-dark.png (wordmark, transparent), mark.png (main icon, transparent
                                   corners), icon-<portal>.png (portal identity), apple-touch-icon.png, favicon.ico
    mobile/Sky17.Android/Resources/mipmap-xxxhdpi/ic_launcher_<app>_fg.png  (adaptive-icon foregrounds)
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $PSScriptRoot 'source'
$web = Join-Path $root 'src/Sky17.Web/wwwroot/brand'
$android = Join-Path $root 'mobile/Sky17.Android/Resources/mipmap-xxxhdpi'
New-Item -ItemType Directory -Force $web, $android | Out-Null

Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot 'BrandTool.cs')

function S([string]$name) { Join-Path $src $name }

# ---- web
[BrandTool]::Logo((S 'logo-web.png'), (Join-Path $web 'logo.png'), 160, $false)
[BrandTool]::Logo((S 'logo-web.png'), (Join-Path $web 'logo-dark.png'), 160, $true)
[BrandTool]::IconTransparent((S 'icon-main-1024.png'), (Join-Path $web 'mark.png'), 192)
foreach ($p in 'customer', 'store', 'driver', 'admin') {
    [BrandTool]::IconTransparent((S "icon-$p-1024.png"), (Join-Path $web "icon-$p.png"), 192)
}
[BrandTool]::IconSquare((S 'icon-main-1024.png'), (Join-Path $web 'apple-touch-icon.png'), 180)
Copy-Item (S 'favicon.ico') (Join-Path $web 'favicon.ico') -Force

# ---- Android adaptive icons: 108dp canvas at xxxhdpi = 432px. The artwork fills 66dp so its corner badge stays inside
#      a circular mask (72dp); the edge pixels are extended outwards so square/squircle masks show no seam.
$apps = @{ customer = 'customer'; driver = 'driver'; seller = 'store'; admin = 'admin' }
foreach ($app in $apps.Keys) {
    # The customer icon (Ship Hoa Toc Sky17 artwork) has no corner badge: let it fill the mask.
    $artDp = if ($app -eq 'customer') { 74 } else { 66 }
    [BrandTool]::AdaptiveForeground((S "icon-$($apps[$app])-1024.png"), (Join-Path $android "ic_launcher_${app}_fg.png"), 432, $artDp)
}

# ---- iOS app icons: one 1024px full-bleed opaque PNG per app (iOS applies its own rounded mask).
foreach ($app in $apps.Keys) {
    $set = Join-Path $root "mobile/Sky17.iOS/Icons/$app/AppIcon.appiconset"
    New-Item -ItemType Directory -Force $set | Out-Null
    [BrandTool]::IconSquareOpaque((S "icon-$($apps[$app])-1024.png"), (Join-Path $set 'icon-1024.png'), 1024)
    Set-Content -Encoding ascii (Join-Path $set 'Contents.json') '{ "images": [ { "filename": "icon-1024.png", "idiom": "universal", "platform": "ios", "size": "1024x1024" } ], "info": { "author": "xcode", "version": 1 } }'
}
Get-ChildItem $web, $android | Select-Object Name, Length | Format-Table -AutoSize
