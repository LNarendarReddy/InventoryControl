# NSRetail Web UI style specification

Apply this specification to all existing and future NSRetail Web screens. It defines the blue and navy design shown in the original mockups. The named colors are normalized design values sampled from or chosen to match those references. The dark palette is the specified counterpart. All dimensions are CSS pixels at 100% zoom.

## Reference screenshots

| Screen | Local PNG |
| --- | --- |
| Dashboard | `C:\Users\Naren Reddy\.codex\generated_images\01a2c119-a541-7690-8268-83ad38ebe014\exec-a0e201f2-c1da-42e2-9bae-8d4f2b58d458.png` |
| Sales report with F3 open | `C:\Users\Naren Reddy\.codex\generated_images\01a2c119-a541-7690-8268-83ad38ebe014\exec-68a2c908-a00e-4065-a14c-bc98f7271c90.png` |
| Users with Edit access open | `C:\Users\Naren Reddy\.codex\generated_images\01a2c119-a541-7690-8268-83ad38ebe014\exec-77513982-4bf9-46af-9cf2-d50a5f0d5cf4.png` |
| Stock Dispatch concept | `C:\Users\Naren Reddy\.codex\generated_images\01a2c119-a541-7690-8268-83ad38ebe014\exec-605bf914-2a0e-4a6f-9492-d8d02e2d3129.png` |

Open the first three references before styling. Use Stock Dispatch as a layout reference where that workflow exists in the web app. Use the tables below for exact styles and the existing application for branding, fields, permissions, and behavior. The PNGs contain sample content and simplified screen states.

## Typography

Use **Instrument Sans Variable** throughout, with this exact fallback stack: `"Instrument Sans", "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif`. Load the local WOFF2 through a shared `@font-face` with weights `400 700` and `font-display: swap`. Keep the font's license with the asset. Check `document.fonts.check('16px "Instrument Sans"')` after `document.fonts.ready` and confirm that the headings, labels, and ₹ glyph render in the intended font. Use the same font in both themes.

| Role | Font size / line height | Weight | Letter spacing |
| --- | --- | --- | --- |
| Dashboard page title | 40 / 48 | 700 | -0.035em |
| Page title, e.g. Sales or Users | 36 / 44 | 700 | -0.03em |
| Major section or editor title | 24 / 32 | 700 | -0.025em |
| Card or dialog title | 20 / 28 | 700 | -0.02em |
| Dashboard live sales total | 56 / 60 | 700 | -0.04em |
| Period KPI value | 32 / 38 | 700 | -0.03em |
| Live supporting figures | 20 / 26 | 700 | -0.02em |
| Top navigation | 16 / 22 | 500 inactive, 700 active | -0.01em |
| Sidebar entries and body | 14 / 20 | 400 body, 500 entry, 700 selected | 0 |
| Input, select and button | 14 / 20 | 500 field, 600 action | 0 |
| Field labels and table headers | 13 / 18 | 600 | 0 |
| Table cells and totals | 14 / 20 | 400 cells, 700 totals | 0 |
| Captions, helper text, and status bar | 12 / 16 | 500 | 0 |

Use sentence case. Use `font-variant-numeric: tabular-nums lining-nums` for KPIs, totals, amounts, quantities and chart figures. At widths below 768px use 28/34 for page titles, 20/28 for major section titles, 40/44 for the live total and 24/30 for period values. Keep table text at 14px.

## Color tokens

Define these roles in `web/src/index.css` with light and `.dark` values. Map the roles to the existing CSS and Tailwind variables. Add named variables for missing roles and use them through shared components. Use solid surfaces, except for the dashboard sales strip, chart fill, and scrim specified below.

| Role | Light | Dark | Use |
| --- | --- | --- | --- |
| Workspace | `#EDF4FA` | `#111923` | Main page background |
| Sidebar | `#F5F9FD` | `#141E2A` | Module navigation surface |
| Surface | `#FFFFFF` | `#182332` | Cards, table body, forms and drawers |
| Popover | `#FFFFFF` | `#202D3D` | Menus, picker panels, chart tooltips |
| Field | `#FFFFFF` | `#111B28` | Editable controls |
| Muted surface | `#F0F5FA` | `#202D3D` | Read-only fields, skeleton base, group rows |
| Table header and totals | `#E6EDF5` | `#243245` | Header and total bands |
| Scope strip | `#DCEAF8` | `#21344B` | Current report scope summary |
| Text | `#101C2C` | `#EDF3FB` | Headings, labels, normal text |
| Muted text | `#526276` | `#A4B3C7` | Secondary text, placeholders, captions |
| Decorative border | `#C5D2E1` | `#35465B` | Panel outlines and separator rules |
| Control border | `#7F91A8` | `#667C96` | Input, outline button and unchecked checkbox edges |
| Subtle hover | `#E8F1FB` | `#213145` | Unselected row, menu and ghost control hover |
| Selected background | `#CCE2FC` | `#243F60` | Selected rows and light sidebar selections |
| Selected hover | `#BBD8FA` | `#2C4B70` | Hover over a selected item |
| Selected text | `#124A91` | `#BBD9FF` | Text and icons on selected background |
| Primary background | `#0757C8` | `#75B2FF` | Primary button, filled report navigation, checked controls |
| Primary hover | `#0649AC` | `#96C5FF` | Hover on primary background |
| Primary pressed | `#053E94` | `#63A4F2` | Pressed primary action |
| Primary text | `#FFFFFF` | `#0A192C` | Label and icons on primary background |
| Link and focus ring | `#1466D8` | `#75B2FF` | Links, keyboard outline, active filter border |
| Chrome | `#142436` | `#0C1420` | App header and existing status bar |
| Chrome text | `#F4F7FB` | `#F4F7FB` | Header wordmark and active nav text |
| Chrome muted text | `#C2CFDE` | `#AFBED0` | Inactive nav and header metadata |
| Chrome hover | `#20364D` | `#1B2B3F` | Header controls and links on hover |
| Chrome indicator | `#258CF4` | `#75B2FF` | Active module bar and chrome focus ring |
| Disabled surface / text | `#E8EDF3` / `#5B697A` | `#263242` / `#9BABBF` | Disabled style with solid fill |
| Scrim | `rgb(13 24 38 / 45%)` | `rgb(0 0 0 / 60%)` | Modal overlays |
| Danger text / tint | `#B51F2E` / `#FDECEF` | `#FF9AA3` / `#442631` | Errors, destructive outlines and destructive hover |
| Warning text / tint | `#815210` / `#FFF3D9` | `#F7CB76` / `#35291A` | Attention counts and warnings |
| Success text / tint | `#1B6B39` / `#E9F7EE` | `#83E0A7` / `#1C382C` | Confirmed success and positive change |
| Chart line / grid | `#1466D8` / `#D9E3EF` | `#75B2FF` / `#3A4B61` | Main series and axes grid |
| Chart comparison | `#A74F12` | `#FFAD73` | Second quantitative series |

Use color with a text label, icon, marker, or line style for every status and chart series. Preserve the meaning of existing chart series, rank scales and legends. Use 4.5:1 minimum contrast for ordinary text and 3:1 for meaningful control boundaries and focus indicators against surrounding surfaces. Use the control border for interactive outlines and the decorative border for separators. Use the muted text token for real text, including graph axes and field hints.

## Layout and common components

| Element | Desktop values |
| --- | --- |
| Spacing scale | 4, 8, 12, 16, 20, 24, 32, 40, 48 |
| App shell | 56px top header, 24px horizontal padding, 28px status bar where the authenticated shell has one |
| Module sidebar | 208px at 1440px viewport, 12px inset, 36px entries, 1px right border |
| Main page | 24px padding, 16px space between panels, 20px between title and content |
| Card or inset editor | 1px border, 10px radius, 16px padding, no default shadow |
| Controls | 36px high, 8px radius, 12px horizontal padding, 8px icon gap. Icon buttons 36 × 36, icons 16 or 18px |
| Filter rows | 12px between fields, 4px between label and field. Bottom-align related actions |
| Data panel | 8px radius, 1px border, 16px between page toolbar and panel. Toolbar 48px minimum height |
| Table | 36px minimum header and body row height, 40px totals row minimum, 12px cell inset, 1px horizontal rules |
| Modals | 12px radius, 20px padding, surface background, `0 12px 32px rgb(0 0 0 / 18%)` shadow, 16px footer gap above actions |
| Menus and tooltips | 8px radius, 1px border, `0 6px 18px rgb(0 0 0 / 12%)` shadow |

- Header stays pinned through the existing shell. Use the current brand asset, a dark navy bar, and horizontal module tabs. Active module uses stronger type plus a 4px bottom blue bar. Navigation hover uses the chrome hover surface. The Dashboard has a full-width workspace. Other modules use the existing shared sidebar where applicable.
- Sidebar entries use transparent backgrounds when idle and subtle hover on pointer hover. The current report gets a filled primary row with primary text. Other modules use the pale selected background and selected text. Both styles use 8px radius and `aria-current` on the active entry.
- Buttons have one clear primary action per action group. Secondary buttons use surface fill, text, and a control border. Ghost buttons use transparent fill and subtle hover. Destructive actions use danger text and a danger outline or tint when secondary, with an explicit action label. Busy buttons maintain width and expose a loading state.
- A focused control has a 2px focus ring with a 2px offset. Use the chrome indicator on navy surfaces. Keep focus visible on selected, disabled-adjacent and checked controls. Inset the focus ring only when clipping otherwise hides it.
- Table rows use the surface token with quiet horizontal separators. Hover uses subtle hover. Selection uses selected background and text, and selected-hover uses its own token so selection persists visually. Put the same state across the whole row. Preserve sticky headers and totals for long grids, right-align numeric columns, and let wide tables scroll within their panel. Keep group rows distinct with a muted background and medium weight.
- Checked boxes and radios use primary background and primary text. Empty controls retain a control border. Use a minus for a mixed checkbox state and a muted em dash for a permission that cannot be granted. Permission cells need accessible names and distinguishable checked, unchecked and unavailable states.
- Inputs use field fill and a control border. Read-only fields use muted fill. Invalid fields use a danger border and an associated message. Apply the same type, radius and spacing to native and custom controls. Place placeholders in muted text and keep the field label visible.
- Panels, dialogs, and sheets use the shared heading scale. Align footer actions to the right on desktop. Use the existing confirm, waiting, empty and error components. Place errors near the affected control or grid. Give loaders and empty states the same content surface as the area they replace.

## Reference screen composition

### Dashboard

- Align the title and period, branch and cost controls in the same top row at desktop widths. Keep the current dashboard controls and report drill-downs.
- Use a full-width live strip with a 10px radius and 24px inset. In light theme use a horizontal gradient from `#0B1D36` to `#113663`. In dark theme use `#192E49` to `#23446C`. Use `#F7FAFF` for values, `#DCE9F9` for secondary labels, and `#A5BDD9` for dividers at 45% opacity. Use `#8DEB6A` on `#10354A` for the Live badge and dot. Place the large live total left, then supporting figures in columns with vertical rules. Keep customer refunds a separate figure.
- Put historical KPIs under Period overview with the historical data date aligned to the right. Use equal-width white or dark-surface KPI cards, 16px gaps, and standard metric styles. Keep range comparison labels adjacent to the compared value where present.
- Place Sales by day and Needs attention in a 3:2 split on wide screens. Use a 2px chart stroke, 6px markers, and a chart fill fading from 16% blue to transparent. Show chart axis labels in muted text. Keep Needs attention scoped to all branches, shown as plain text. Preserve the existing rule for stock received at least 25% above sales and the pending day-closure logic. Keep other existing dashboard sections and expand actions in the same card system.

### Sales and other reports

- Use the Sales mockup as the template for report navigation, heading, filter bar, scope summary and results grid. Keep the report title in the 36px page-title role. Show mode as muted supporting text where applicable.
- Keep the current filters, Search and F3 available. The F3 label uses a small keycap with 12px type, 4px radius, and a muted surface. Use the scope strip for current selections, updating it with the displayed report state.
- At widths of at least 1280px, dock the open F3 panel on the right at 320px with a 1px left border. Leave the results visible and give them back the width when the panel closes. At narrower widths use the existing interaction as an overlay drawer. Keep every existing option, keyboard shortcut, and close or cancel action. Keep results search, grouping, filters, sorting, totals and export accessible in the shared grid.

### User Access and management screens

- Keep the Users title, find field, status filter, and primary Add user action together above the table. Use the same list header and action conventions for Roles and existing administrative lists.
- In the desktop Edit access state, keep the selected user visible in a list at left and the editor at right in an approximately 1:2 split. Apply the selected-row token to that user and retain the standard row hover. Use the 24px editor title and muted identity line. Give the five permission columns equal width and center their controls. Indent each tree level 16px. Keep Cancel and Save changes in the editor footer.
- At widths below 1024px use an overlay or full-width editor. Preserve all user fields, available actions, role behavior and permission confirmations. Apply the same form and dialog styles to the other account and management screens.

### Sign-in and Operations

- Keep the existing sign-in flow and brand. Use the workspace and surface tokens, standard labels and controls, a 36px page title, and a clearly visible primary submit action. Apply the same theme to password dialogs and signed-in account controls.
- For existing Operations and other modules, use the same shell, page title, sidebar, inputs, data panels, buttons and states. If Stock Dispatch is present, group dispatch context above the items grid, dock item entry beside the grid on wide screens, and put the dispatch summary and actions in a clear footer. Treat the Stock Dispatch PNG as design guidance for future migration if the workflow is still Windows-only.

## Responsive behavior and verification

- Below 1024px, use the existing mobile navigation pattern and single-column dashboard cards. Below 768px, use 16px workspace padding and 12px panel padding. Wrap filter bars and live metrics. Keep mobile inputs and main actions at least 44px high. Fit drawers and dialogs to narrow screens and allow their content to scroll. A table may scroll inside its panel, with the rest of the page constrained to the viewport.
- Use the existing theme toggle and saved preference. Use shared components in `web/src/components`, shared controls in `web/src/components/ui`, and the shared grid in `web/src/modules/reports/ResultGrid.tsx`. Keep token values in `web/src/index.css`. Maintain one theme across all modules.
- Compare desktop light mode to the original PNGs at roughly 1440px width, including the live strip, primary buttons, active navigation, a selected user row, and the permission editor. Check the font family, font weights, background, selected fill and focus ring with browser computed styles. Verify roles against this document when the raster varies by a few shades.
- Review every registered screen in both themes. Include about 375px mobile and 1440px desktop, representative loading and error states, keyboard focus, reporting shortcuts, overlay and table scrolling, and theme persistence after reload. Run `npm run typecheck` and `npm run build` in `NSRetailWeb/web`.
- When implementing this specification, update the root `AGENTS.md` NSRetail Web UI section to reference `NSRetailWeb/UI-STYLE-SPEC.md` and remove the older conflicting instruction for neutral-gray light surfaces. Keep its other application and database guidance. Future web screens use this specification and the shared components and tokens in both themes.
