# Express Sky17 branding

`source/` holds the supplied artwork (Express-Sky17-Assets): `icon-main`, `icon-store`, `icon-driver`, `icon-admin` (1024 px), `logo-web.png`, `favicon.ico`. `icon-customer-1024.png` is the separate "Ship Hoả Tốc Sky17" artwork chosen for the customer app (rounded square on black, no corner badge, so its Android icon fills the mask at 74 dp). The PNGs are RGB with a light background, rounded corners and a soft shadow baked in, and there is no vector source.

`generate.ps1` (Windows PowerShell 5.1 + System.Drawing, helper `BrandTool.cs`) derives everything the apps use:

| Output | From | How |
|---|---|---|
| `src/Sky17.Web/wwwroot/brand/logo.png`, `logo-dark.png` | logo-web.png | Background removed (alpha from distance to white), cropped to the ink; the dark variant turns the grey "Express" lettering light. Used by `BrandLogo` (switches with `prefers-color-scheme`). |
| `brand/mark.png`, `brand/icon-<portal>.png` | icon-*.png | Rounded square detected, corners made transparent, light rim trimmed. Favicon/PNG icon, login page identity icons, download page. |
| `brand/apple-touch-icon.png` | icon-main | Full-bleed square (iOS applies its own rounding). |
| `mobile/Sky17.Android/Resources/mipmap-xxxhdpi/ic_launcher_<app>_fg.png` | icon-<customer/driver/store/admin> | Full-bleed square (corners and edge band rebuilt from inside colours) filling 66 of 108 dp (edge pixels extended outwards), so the role badge in the corner stays visible inside a circular mask and square/squircle masks show no seam. |

Run after changing any source file:
```powershell
powershell -ExecutionPolicy Bypass -File branding/generate.ps1
```
