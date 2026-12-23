# BatchBuy Design Direction (`DESIGN.md`)

**Product:** BatchBuy, Turkish B2B collective group-buying marketplace (`tr-TR`)  
**Dials (Antislop Part 3):** `ENERGY 2 (Balanced)` / `RHYTHM 2 (Structured variety)` / `MOTION 1 (Subtle hover & focus only)`

## 1. Brand Palette
- **Primary Orange:** `#EE4D2D` (hover/dark `#D73211`) — main marketplace header, primary CTAs, active tab indicator, progress bars, discount ribbons.
- **Warm Surface:** `#FFF4EC` / `#FFF5F1` — subtle warm accent washes, active hover states, and empty-state illustration backdrops.
- **Canvas Background:** `#F5F5F5` — light neutral marketplace ground separating crisp white content sections.
- **Card Surface:** `#FFFFFF` — product cards, category grid, order cards, white section containers.
- **Charcoal Ink:** `#222222` (headings, prices, body copy) / **Secondary Ink:** `#595959` (captions, metadata; passes WCAG AA >= 7.0:1 on `#FFFFFF`).
- **Semantic Accents:**
  - Cashback / Completed: `#1F7A4C` on `#EEF8F2`
  - Refund / Alert / Cancel: `#B42318` on `#FEF3F2`
  - Scheduled / Info: `#1D7F73` on `#EDF7F6`
  - Pending / Warning: `#854D0E` on `#FEF9C3`

## 2. Typography & Copy Hygiene
- **Font family:** `Inter`, fallback `"Helvetica Neue", Helvetica, Arial, sans-serif`.
- **Scale:**
  - Page title (`h1`): `clamp(1.35rem, 2.2vw, 1.75rem)`, weight `700`
  - Section title (`h2`): `1.1rem`, weight `700`
  - Card title (`h3`/`h6`): `0.95rem`, weight `600`, 2-line clamp on product cards
  - Body / Form controls: `0.94rem` (`14px–15px` base)
  - Metadata / Badges: `0.78rem`, weight `500–600`
- **Locale:** Turkish (`tr-TR`) prices (`1.250,00 ₺`) and `Europe/Istanbul` timestamps.
- **Copy rules (Antislop R-02, R-15, R-16):**
  - Zero em dashes (`—`) in UI text; use middle dot (`•`), colon (`:`), comma, or parentheses.
  - Zero academic/simulation banners on ordinary browsing, profile, or dashboard pages; test-payment notice appears discreetly only on the checkout payment action and admin payout release note.
  - Specific Turkish action verbs on buttons (`Rezerve Et`, `Hemen Öde`, `Hazırlamaya Başla`, `Paketleme Tamamlandı`, `Kargoya Ver`, `Teslim Aldım, Onayla`).

## 3. Global Layout, Alignment & Spacing
- **Single container alignment:** Navbar, hero grid, benefits strip, category grid, campaign grids, order dashboards, and footer share Bootstrap `.container` edges with zero negative-margin mismatch.
- **Spacing scale (4px base):** `4px`, `8px`, `12px`, `16px`, `24px`, `32px`.
- **Border & Radius:** `1px solid #EFEFEF` (or `rgba(0,0,0,0.09)`), radius `4px` on cards/panels/inputs/buttons, `999px` on progress bars.
- **Navbar alignment:**
  - Row 1 (utility bar): left marketplace links (all reachable on mobile via collapsible menu), right account/role links + `Hesabım` dropdown (`z-index: 1085`, dark ink items).
  - Row 2 (main bar): Logo, Search Input + Button, and Cart Icon (with live item count badge) vertically centered on the same horizontal axis; quick search links placed in a sub-row beneath the search input so they never push the search box off-center.
- **Hero grid:** 2:1 desktop CSS grid (`2fr 1fr`, `gap: 8px`), equal column heights, two equal-height stacked promotional banners on the right (`flex: 1 1 0`).
- **Benefits strip:** 4 equal columns on desktop (`col-6 col-lg-3`), identical icon size (`1.2rem`), aligned text baseline, consistent `12px 16px` internal padding.

## 4. Component Proportions
- **Product & Campaign Cards:** 1:1 square media frame (`aspect-ratio: 1 / 1`, `object-fit: contain`, `#F7F4F0` studio backdrop), supplier name, base guaranteed price, conditional target price, sold-volume progress bar.
- **How It Works (`Nasıl Çalışır?`):** 4 equal desktop columns, standardized `128×104px` centered illustration container, aligned titles, natural text wrapping; followed by 2 equal-width flat comparison cards (`Cashback` vs `İade`) with semantic top accent borders and zero nested boxes.
- **Status Filter Tabs (Buyer & Seller Orders):** Clean horizontal scrollable pill/underline tab bar (`overflow-x: auto`, minimum `40px–44px` tap height) with live counts per status.
- **Order Timeline (`OrderDetails`):** Vertical chronological step list showing actor, Turkish status badge, Istanbul timestamp, and optional note.
- **Logo Asset:** Centralized at `ImageHelper.BrandLogoUrl`. Once the transparent PNG/SVG is supplied, remove `.sp-brand-logo-wrap` white background box while keeping `object-fit: contain`. Product/banner photos retain their natural studio backgrounds.

## 5. Responsive Breakpoints & Accessibility
- **Verified targets:** `1920px`, `1440px`, `1366px`, `768px`, `390px`.
- **Mobile (`390px`):** 2-column product card grid, stacked hero banners, accessible mobile navigation links for `Nasıl Çalışır?` & `Kurumsal Çözümler`, `>= 44px` primary touch targets, zero horizontal overflow.
- **Accessibility:** `:focus-visible` (`2px solid #0055AA`), `cursor: pointer` on enabled interactive elements, `prefers-reduced-motion: reduce`, Turkish `alt` text on informative images (`alt=""` on decorative SVGs), status badges always include text labels.
