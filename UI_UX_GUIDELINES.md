# Sky 17 — UI/UX Guidelines

Rules for building and reviewing screens. Tokens and components: [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md).

## Principles
1. **Content first.** Food, prices, distance and order state carry the screen; chrome stays quiet (neutral surfaces, hairlines, no decorative gradients or glows).
2. **One accent.** Orange (`--tint`) means "you can act here". Selection that is not an action (category filter, segmented control) uses neutral inversion. Status colours only for status.
3. **One-handed.** Primary actions sit in the lower half: add buttons at the row's trailing edge, floating cart above the tab bar, sticky checkout button. Every target ≥ 44 pt.
4. **Native feel.** Large titles, inset grouped lists, translucent bars, sheets from the bottom, capsule toasts, system font, spring feedback on press.
5. **Honest content.** Show only data the system has (no invented ratings, ETAs or promotions). Vietnamese copy, sentence case, no trailing arrows (use a chevron icon), no emoji as icons.

## Layout
- Phones (375–430 pt): 16 px gutter, single column, horizontal rails for browsing (stores, categories) with `scroll-padding` so the first item aligns with the gutter.
- ≥ 801 px: header search + nav appear, tab bar hides, rails become grids, dish rows become cards in 2–3 columns, checkout/cart use two columns (details · summary).
- No horizontal page scroll at any width (the E2E test fails on overflow). Long text truncates with ellipsis (names, addresses) or clamps to 2 lines (dish names).
- Respect safe areas: bars, tab bar, floating cart and toasts use `env(safe-area-inset-*)`.

## Screen patterns
| Screen | Pattern |
|---|---|
| Home | "Giao đến" address row → search → one promo card → category pills → featured store rail → dish list for the selected category. Floating cart when the cart has items. |
| Explore / search | Search field → distance origin row → results grouped by store (store header with km capsule, dish rows inside). |
| Store | Artwork + large name + open capsule → info rows (address, hours, map disclosure) → segmented menu categories → dish list. |
| Product | Large artwork → info card (store link, name, price, description, stock) → stepper + "Thêm vào giỏ · price". |
| Cart | One card per store (header with add-more + delete) → lines with artwork and stepper → summary card with one primary button per store. |
| Checkout | Address card (saved addresses as radio rows, form, map pin) → payment row → order summary with sticky "Đặt hàng ngay". |
| Tracking | Live status card → map + timeline → items → delivery / store / driver cards with call buttons. |

## States (every list/screen)
- **Loading:** skeletons shaped like the content (tiles, rows), never a bare spinner page.
- **Empty:** `EmptyState` with an icon name, a short title, one helpful line and, if possible, the next action.
- **Error:** inline alert with an icon and a plain-language fix; field errors under the field in `--danger-text`.
- **Success:** toast (capsule, top) for quick confirmations; inline success alert after placing an order.
- **Disabled:** 40 % opacity, no hover; explain why nearby (e.g. "Cửa hàng hiện không nhận đơn").

## Accessibility (WCAG 2.2 AA)
- Text contrast ≥ 4.5:1 (secondary text uses `--label-2`, actions use `--tint`, not `--brand`); icons/graphics ≥ 3:1.
- Every icon-only button has an `aria-label` (e.g. "Thêm Cà phê sữa đá vào giỏ", "Xóa giỏ hàng Sky Coffee"); decorative SVGs are `aria-hidden`.
- Visible focus ring (`:focus-visible`, brand at 55 %); Blazor's programmatic focus on `h1` shows no ring.
- Inputs ≥ 16 px font, labelled with `<label for>`; selected pills expose `aria-pressed`.
- `prefers-reduced-motion` disables transitions/animations; `prefers-color-scheme: dark` is fully supported.

## Review checklist
Capture `393×852` and `430×932` (light + dark) with `tests/e2e/screenshots.js` and check: alignment to the 16 px gutter, one primary action per view, no emoji icons, no clipped text, no horizontal scroll, tap targets ≥ 44, loading/empty states present, and the full flow still passes (`tests/e2e/full-flow.js`).
