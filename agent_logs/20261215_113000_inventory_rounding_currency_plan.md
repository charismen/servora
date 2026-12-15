# Plan: Inventory sale price rounds to 0 for non-IDR currencies

## Problem
Inventory item modal (workspace currency SGD) with purchase 5, margin 50%, tax 10% shows
breakdown HPP 5.00 / Margin 2.50 / Tax 0.75 but **Sale = 0.00** (expected ~8.25).

## Root cause
- `ShopProfileSettings.cs:93` defaults `Inventory.RoundingIncrement` to `"1000"` (IDR-tuned) regardless of workspace currency.
- Sale price = `round(priceAfterTax / increment) * increment`
  - frontend `InventoryItemModal.svelte:155` (also `stepRounding` falls back to 1000 at :74 and forces `>= 1`)
  - backend `InventoryPricingCalculator.cs:72` (default param `1000m`, used by create/update/import).
- 8.25 / 1000 rounds to 0 -> sale 0. Backend does the same, so the saved price is also wrong, not just the preview.
- Increment cannot be fractional anywhere: settings input `min=1 step=1`, validator `InclusiveBetween(1, 1000000)`, modal `Math.max(1, ...)`.
- `CurrencyCountryCatalog` / `currency.ts` already know per-currency `DefaultRoundingIncrement` and `DecimalPlaces` (SGD = 1, 2 dp) but inventory ignores them.

## Proposed approach (needs decision, see questions)
1. Default the increment from the workspace currency when the setting was never customised (backend `GetShopProfileSettings` / Inventory pricing settings lookup; frontend modal fallback uses `getDefaultRoundingIncrement(currencyCode)` instead of 1000).
2. Allow fractional increments (e.g. 0.05, 0.01): relax `Math.max(1, ...)`, settings input `min`/`step`, validator lower bound to > 0.
3. Round the result to the currency's decimal places so the displayed and stored value agree.
4. Unit tests in `InventoryPricingCalculatorTests` for SGD (2 dp) and IDR (0 dp); existing IDR test must still pass.

## Open questions
- Q1: Existing workspaces already holding `1000` on a non-IDR currency: auto-correct via a data migration, or only change defaults for new/unset values (user fixes in Settings)?
- Q2: For 2-decimal currencies, should the default increment be 0.01 (exact price, 8.25) or 1 (whole dollar, 8)? Catalog currently says 1.

## files_to_change
- backend/src/Servora.Api/Features/Inventory/InventoryPricingCalculator.cs
- backend/src/Servora.Api/Features/Inventory/InventoryEndpoints.cs (settings lookup ~1064)
- backend/src/Servora.Api/Features/Inventory/InventoryImport.cs (~300)
- backend/src/Servora.Api/Features/Settings/UpdateShopProfileSettings.cs (validator)
- backend/src/Servora.Api/Features/Settings/GetShopProfileSettings.cs
- frontend/src/lib/components/InventoryItemModal.svelte
- frontend/src/routes/app/settings/+page.svelte (input min/step)
- backend/tests/Servora.Api.UnitTests/Features/Inventory/InventoryPricingCalculatorTests.cs
## new_files
- (none expected; a migration only if Q1 = auto-correct)

## Acceptance
- SGD example above shows Sale ~= S$8.25 (or 8 with whole-dollar increment) in preview AND after save.
- IDR behaviour unchanged. `dotnet test` unit tests, `npm run check`, `npm run build` pass.

## Noticed, not in scope (future work)
- Modal header shows "On hand: 10 10 / Reserved: 0 10 / Available: 10 10" (doubled values) in the screenshot.

## Decision (user)
Defaults follow the currency chosen at setup and seed the whole ecosystem. Q1/Q2 resolved as: derive from `CurrencyCountryCatalog` at setup (SGD -> increment 1, GST 9%); no data migration.

## Implemented
- `CurrencyCountryCatalog.GetSetupSettingDefaults(country, currency)`: rounding increment + default tax % (country default tax preset).
- `BlueprintProvisioningService.EnsureWorkspaceSettingsAsync`: uses it when seeding missing settings.
- Setup wizard (`CompleteSetupWizardAsync`): re-derives them when currency/country changed from the seeded workspace.
- Fractional increments allowed: validator `0.01..1,000,000`; settings input `min=0.01 step=any`; modal no longer forces `>=1` / falls back to 1000 (uses currency default); float-noise trimmed.
- Tests: SGD fractional-increment theory, `GetSetupSettingDefaults` theory. Unit tests 191 pass; `npm run check` 0 errors.
- Local data: workspace 1 (SGD) settings corrected to rounding 1 / tax 9 (stale IDR defaults from initial seed).

## Future work (not implemented)
- Changing currency later in Settings does not re-derive defaults (form values are explicit).
- Backend missing-row fallbacks (`GetPricingSettingsAsync`, import settings) still use static IDR `ShopProfileSettingKeys.Defaults`.
- `InventoryPricingCalculator` record default `RoundingIncrement = 1000m`.
- Doubled stock numbers in Edit Item header ("On hand: 10 10").
- `npm run build` not run.
