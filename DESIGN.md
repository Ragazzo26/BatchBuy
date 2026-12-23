# BatchBuy Design Direction (`DESIGN.md`)

**Product:** BatchBuy — Turkish B2B collective group-buying marketplace (`tr-TR`)  
**Dials (Antislop Part 3):** `ENERGY 2 (Balanced)` / `RHYTHM 2 (Structured variety)` / `MOTION 1 (Subtle hover & focus only)`

## Brand Palette
- **Primary Orange:** `#EE4D2D` (hover/dark `#D73211`) — main marketplace header, primary actions, progress bars, discount ribbons.
- **Warm Surface:** `#FFF4EC` / `#FFF5F1` — subtle warm accent washes and empty-state illustration backdrops.
- **Canvas Background:** `#F5F5F5` — light neutral marketplace ground separating crisp white content sections.
- **Card Surface:** `#FFFFFF` — product cards, category grid, white section containers.
- **Charcoal Ink:** `#222222` (headings, prices, body copy) / **Secondary:** `#595959` (captions, metadata; passes WCAG AA on `#FFFFFF`).
- **Semantic Accents:** Success/Cashback `#1F7A4C` (bg `#EEF8F2`), Refund/Alert `#B42318` (bg `#FEF3F2`), Scheduled/Teal `#1D7F73`.

## Typography
- **Font family:** `Inter`, fallback `"Helvetica Neue", Helvetica, Arial, sans-serif`.
- **Hierarchy:** Clear weight/size steps (no arbitrary pixel overrides per element). Turkish locale (`tr-TR`) formatting for prices (`1.250,00 ₺`) and dates (`Europe/Istanbul`).
- **Avoid:** Em dashes (`—`), marketing buzzwords, all-caps emphasis inside paragraphs, manual `<br>` hacks for alignment.

## Layout & Spacing System
- **Container:** Single Bootstrap `.container` edge alignment shared by navbar, hero, benefits strip, category grid, campaign grids, informational pages, and footer.
- **Spacing rhythm (4px base):** `8px`, `12px`, `16px`, `24px`, `32px`.
- **Radii:** Marketplace cards/sections `2px–4px`, buttons/inputs `3px–4px`, progress bars `999px`.
- **Hero composition:** 2:1 desktop split (`col-lg-8` / `col-lg-4`), equal overall height, two equal-height right stacked promotional banners (`gap: 8px`).
- **Product cards:** 1:1 image frame (`object-fit: contain` on `#F7F4F0` neutral background), clamped 2-line title, guaranteed base price + conditional target price, sold-volume progress bar.
- **Logo asset:** Centralized at `ImageHelper.BrandLogoUrl` (`/images/general/batchbuy-logo.png`). Final production logo should be a transparent-background PNG/SVG without a white rectangular box; product photos keep their studio backgrounds.

## Responsive Breakpoints
- Desktop: `1920px`, `1440px`
- Laptop: `1366px`
- Tablet: `768px`
- Mobile: `390px` (zero horizontal overflow, 44px minimum touch targets on primary actions, reflowing grids)

## Accessibility
- Keyboard-accessible controls with visible `:focus-visible` indicator (`2px solid #0055AA`).
- `cursor: pointer` on enabled interactive controls, `cursor: not-allowed` on disabled controls.
- `prefers-reduced-motion: reduce` disables non-essential transitions.
- Informative images include meaningful Turkish `alt`; decorative illustrations use `alt=""`.
- Status indicators never rely on color alone (always paired with Turkish text label).

## Explicit Patterns to Avoid
- Nested bordered boxes inside bordered cards.
- White-on-white dropdown menus or un-scoped topbar link CSS rules.
- Forced `h-100` stretching unrelated Admin panels with unequal content.
- Decorative arrows (`→`) on every link/button.
- Academic/simulation banners plastered across informational pages.
- Fake statistics, fake testimonials, or unverified claims.
