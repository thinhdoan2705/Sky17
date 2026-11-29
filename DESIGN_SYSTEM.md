# Sky 17 — Design System

One visual language for all four portals (customer, store, driver, admin), modelled on Apple's Human Interface Guidelines and tuned for a Vietnamese food-delivery product. Everything lives in **`src/Sky17.Web/wwwroot/css/ios.css`** (loaded after the older `sky17.css` and `app.css`, which now only read the tokens below). How to *use* the system is in [UI_UX_GUIDELINES.md](UI_UX_GUIDELINES.md).

## 1. Tokens (`:root` in ios.css)

### Colour — semantic, light + dark

| Token | Light | Dark | Use |
|---|---|---|---|
| `--brand` | `#FF6B35` | same | Logo mark, promo artwork, focus ring, "new" highlights. **Graphics only** — white text on it is 2.8:1. |
| `--tint` | `#D1470F` | `#FF7A47` | Every interactive element: filled buttons, links, active tab, add buttons, steppers. White on `#D1470F` = **4.55:1** (AA); dark text on `#FF7A47` = 6.6:1. |
| `--tint-press` | `#B83D0C` | `#FF8D60` | Pressed/hover fill; text on `--tint-soft`. |
| `--tint-soft`, `--tint-soft-2` | brand 12 % / 18 % | 16 % / 24 % | Tinted buttons, icon tiles, avatar. |
| `--on-tint` | `#FFFFFF` | `#1C1C1E` | Text/icons on `--tint`. |
| `--label` | `#1C1C1E` | `#F2F2F7` | Primary text. |
| `--label-2` | `#6C6C70` | `#AEAEB2` | Secondary text (5.2:1 on white — the spec's `#8E8E93` is 3.3:1, so it is used for icons/placeholders only). |
| `--label-3` | `#8E8E93` | `#8E8E93` | Tertiary: chevrons, placeholder, disabled. |
| `--bg-grouped` | `#F2F2F7` | `#000000` | Page background. |
| `--surface` / `--surface-2` | `#FFFFFF` / `#F7F7FA` | `#1C1C1E` / `#2C2C2E` | Cards, lists, sheets. |
| `--fill`, `--fill-2` | iOS system fills | iOS dark fills | Inputs, secondary buttons, segmented control track. |
| `--separator` | 16 % gray | 60 % gray | 0.5 px hairlines. |
| `--ios-green/orange/red` + `--success-text`, `--warning-text`, `--danger-text` | `#34C759`/`#FF9500`/`#FF3B30`, AA text variants | dark variants | Status only — never decoration. |

Dark mode follows the OS (`prefers-color-scheme`); `<html data-theme="light">` forces light.

### Typography
System font stack (`-apple-system, BlinkMacSystemFont, "SF Pro Text", system-ui, "Segoe UI", Roboto…`) — SF Pro on Apple devices, the platform font elsewhere.

| Token | Size | Weight | Use |
|---|---|---|---|
| `--fs-large-title` | 34 px (`clamp(28px, 8vw, 34px)`) | 700 | Page title (`PageHeader`) |
| `--fs-title-2` | 22 px | 700 | Section title (`.section-head h2`), promo title, price on product page |
| `--fs-headline` | 17 px | 600 | Card title (`.card h2`), large buttons |
| `--fs-body` / `--fs-callout` | 17 / 15 px | 400–600 | Body, list rows, inputs (inputs are ≥ 16 px so iOS never zooms) |
| `--fs-subhead` | 14 px | 400 | Supporting text |
| `--fs-footnote` | 13 px | 400 | Meta lines |
| `--fs-caption` | 12 px | 500–600 | Captions, status capsules, eyebrow |

Letter-spacing tightens with size (−0.025 em for large titles). Prices use `font-variant-numeric: tabular-nums`.

### Spacing, shape, touch
- 4/8 grid: `--sp-1…--sp-8` (4, 8, 12, 16, 20, 24, 32). Phone gutter `--gutter` = 16 px.
- Radii: cards `--radius-card` 18 px, controls `--radius-ctl` 12 px, sheets `--radius-sheet` 24 px, artwork 14–22 px, capsules 999 px.
- Touch target ≥ 44 × 44 (`--tap`). Visually smaller controls (32 px add button, 36 px pills) extend their hit area with an invisible `::after`.
- Shadows are rare: `--shadow-sm` (steppers), `--shadow-md` (auth card), `--shadow-lg` (menus, sheets). Cards separate by background, not borders.
- Safe areas: bars and the tab bar pad with `env(safe-area-inset-*)`; `viewport-fit=cover`.

### Motion
`--ease` (standard), `--spring` (press/selection overshoot), durations `--dur-1/2/3` = 120/220/320 ms. Page content fades up 6 px on navigation, the floating cart springs in, buttons scale to 0.97 on press, add/stepper buttons to 0.86–0.88, the active tab icon lifts. `prefers-reduced-motion` removes all of it.

## 2. Components

| Component | Markup / class | Notes |
|---|---|---|
| Navigation bar | `.shop-header`, `.topbar`, `.driver-top` | Translucent `--bar` + blur, hairline bottom, wordmark "Sky 17" with brand squircle. Actions are 40 px glyph buttons (`.icon-circle`) with red count capsules. |
| Large title | `PageHeader` → `.page-head h1` | 34 px, subtitle 14 px secondary. |
| Tab bar | `.mobile-tabs` (customer: Trang chủ · Khám phá · Đơn hàng · Tài khoản) | Translucent, 4 items, tint for the active item. Cart lives in the nav bar + floating cart. |
| Search bar | `.search-field` (+ `.home-search`) | Fill background, magnifier glyph, focus ring in tint. |
| Category selector | `.category-pills > .pill` | Neutral capsules; selected = inverted (label colour) so orange stays for actions. |
| Segmented control | `.tabs` (`.segmented.scroll-x` to scroll) | iOS track + raised selected segment. |
| Store card | `StoreCard` → `.store-tile` | 4:3 artwork, name, meta, open/closed capsule. Horizontal rail (`.store-rail`) on phones, grid on desktop. |
| Product card | `ProductCard` → `.product` | Row: 76 px artwork · name/store/price · round add button. Inset grouped list on phones (`.product-list`), cards in columns ≥ 801 px. |
| Artwork | `Thumb` | Photo (`object-fit: cover`, lazy) or, until the store uploads one, the item's illustration centred on a warm neutral tile. Fixed size → no layout shift. |
| Inset list rows | `.inset-list > .list-row`, `a.row-item` with `.row-icon(.tinted)` + `.row-chevron` | Settings/info rows, 48 px min height. |
| Disclosure | `details.list-disclosure` | Row with rotating chevron (e.g. store map). |
| Quantity stepper | `.qty` (`.qty-lg`) | Capsule track, raised round buttons; the minus becomes a trash glyph at quantity 1. |
| Floating cart | `.shop-floating-cart` | Tint bar above the tab bar on shopping pages: count tile · label · chevron. |
| Bottom sheet / dialog | `Modal`, `ConfirmDialog` → `.dialog` | Phones: sheet from the bottom with grabber; desktop: centred alert. |
| Toast | `ToastHost` → `.toast` | Dark capsule at the top, round success/error glyph. |
| Empty state | `EmptyState Icon="tray"` | Icon in a soft circle, title, one line, optional action. `Icon` takes an icon name. |
| Skeleton | `Skeleton`, `.skeleton*` | Shimmer in fill colours; home uses tile/row-shaped skeletons. |
| Order timeline | `OrderTimeline` | Progress steps + history. |
| Status capsule | `.status`, `.tile-status`, `OrderStatusBadge` | Tinted capsule, AA text colours. |
| Icons | `Icon Name="…"` | SF-Symbols-style 24 px line icons (1.8 stroke, round caps) — see `Components/UI/Icon.razor` for names. **No emoji as UI icons.** |

## 3. Files
- `wwwroot/css/ios.css` — tokens (top), base controls, portal layouts, then "Design system v2 — components" and dark-mode overrides.
- `Components/UI/Icon.razor`, `Thumb.razor`, `ProductCard.razor`, `StoreCard.razor`, `EmptyState.razor`, `Skeleton.razor`.
- Screenshots for review: `VIEWPORT=393x852 node tests/e2e/screenshots.js <url> <dir>` (also `430x932`).
