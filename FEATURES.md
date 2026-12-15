# Servora — Product Feature Set

Servora is an open-source, configurable, multi-industry **service, repair and maintenance operations platform**. One deployment serves commercial repair shops, multi-branch groups and internal corporate maintenance divisions. Terminology, statuses, fields, checklists and billing rules adapt per workspace.

**Stack:** .NET 10 API (MediatR, EF Core 9, Hangfire, SignalR) · MySQL 8.0 · SvelteKit 2 / Svelte 5 / Tailwind CSS v4 · Docker Compose

**Audience:** (1) commercial service and repair operators, (2) holding companies, branches and internal maintenance divisions, (3) technicians, dispatchers and counter staff, (4) customers using public tracking.

---

## 1. Organization & Workspace Management
| Feature | Details |
|---|---|
| Organization hierarchy | Organizations contain workspaces (branches, subsidiaries, internal divisions). Users have one identity across all of them. |
| Workspace switcher | Switch workspaces from the sidebar. Each switch issues a new workspace-scoped session. |
| Authoritative isolation | The backend resolves the active workspace on every request and checks live membership. Frontend-supplied workspace IDs are never trusted. |
| Executive overview (`/app/organization`) | Rollup KPIs across all branches: open work orders, overdue SLAs, completed today, tracked assets, due preventive maintenance, collected revenue. |
| Setup wizard (`/app/onboarding`) | 4 steps: org/workspace profile, operating mode, blueprint (with live preview and editable terminology), optional demo data. Also used for each new workspace. |
| Workspace profile & locale | Per-workspace timezone, currency/country catalog, and `en` / `id` language. |

## 2. Operating Modes
- **Commercial:** external customers, quotes and approvals, tax and rounding, invoices, payments, unpaid-pickup override policy, receipts, public tracking.
- **Internal Maintenance:** departments, employees, cost centers, SLA due targets, zero-cost work orders with no cashier or payment blockers, optional internal cost tracking.
- **Hybrid:** external repair orders and internal work orders in one workspace.

## 3. Industry Blueprints, Custom Fields & Terminology
| Blueprint | Use case | Default mode |
|---|---|---|
| `it_computer` | Laptop and PC repair | Commercial |
| `mobile_phone` | Phone and tablet repair | Commercial |
| `automotive_vehicle` | Motorbike and car workshop | Commercial |
| `hvac_ac` | AC and HVAC field service | Commercial |
| `facility_internal` | Facility and internal equipment | Internal Maintenance |
| `custom` | Blank starter | Hybrid |

- Each blueprint provisions statuses, starter service templates, intake checklists and custom fields.
- **Bilingual terminology (`en` / `id`):** relabel Device, Vehicle, AC Unit, Equipment, Ticket, Repair Order and Work Order per workspace.
- **Dynamic custom fields** (`/app/settings/blueprints`): `Text`, `Number`, `Select`, `Boolean`, `Date`, `Multiline`. Scope them to Asset or Ticket. Toggle where each appears: intake form, detail view, printout, public tracking.
- **Intake inspection checklists:** Pass / Issue / N/A items per industry, stored on each ticket (screen/camera/liquid, walkaround, LOTO safety, and so on).

## 4. Service Tickets & Workflow
- Ticket/work-order intake with customer, asset(s), problem description and custom field values.
- **Kanban board** (`/app/kanban`) and list view, with configurable status transition rules.
- **Configurable statuses** (`/app/settings/service-statuses`).
- Quotes and approval requests. Customers can approve through the public portal.
- Work items, spare-part consumption, attachments and photo evidence.
- Full history timeline for every ticket.
- **Service templates** (`/app/settings/service-templates`): reusable job definitions with checklist items.
- **Print templates** (`/app/settings/print-templates`): customizable receipts and intake slips.
- Multi-asset tickets, so one visit can cover several units.

## 5. Field Service & Dispatch
- Service location modes: **InShop**, **OnSite**, **PickupDelivery**.
- Saved customer sites and branch addresses (`customer_locations`).
- Scheduled visit windows and technician dispatch (`/app/dispatch`).
- Scheduling service and service resources (technicians/vehicles) for conflict-aware dispatch.

## 6. Preventive Maintenance
- Recurring schedules (`/app/maintenance`) driven by **calendar intervals** (days, weeks, months), **usage meters** (km, runtime hours), or **both**.
- **Hangfire hourly job** scans due and upcoming schedules, sends notifications and activity-log entries, and can auto-create scheduled work orders with checklist items from linked templates.

## 7. Customers & Assets
- **Customers** (`/app/customers`): commercial customers, internal departments and employees, multiple locations per customer.
- **Customer assets/devices:** vehicles, phones, laptops, AC units and equipment, with serial/IMEI/plate/VIN/meter identifiers and custom fields.
- **Internal workshop/division assets** (`/app/assets`): equipment registry, custody log, categories, depreciation, CSV export.

## 8. Parts Inventory
- Inventory items, SKUs (next-SKU generator), stock movements and valuation (`/app/inventory`).
- Reservations against tickets, and consumption on completion.
- CSV bulk import (with downloadable template) and quick-inventory entry from finance.

## 9. Billing, Payments & Finance
- **Invoices and receipts** with configurable tax rates (`TaxRate`), rounding and manual total override.
- **Unpaid-pickup policy:** block release of unpaid jobs, with an admin override that records a reason.
- **Online payment gateways** (`/app/settings/payment-gateway`): **Stripe** and **Xendit** adapters, payment intents with an expiry job. Credentials are encrypted per workspace with AES-256-GCM.
- **Finance ledger** (`/app/finance`): financial transactions with line items, cost categories and financial pockets.
- **Month closure:** lock periods and export monthly reports.
- **Profit distribution:** calculator and service for splitting profit across pockets/parties.
- Finance settings (`/app/settings/finance`) and exports.

## 10. Staff, Attendance & Payroll
- **Attendance** (`/app/attendance`): staff check-in/out logs.
- **Payroll** (`/app/payroll`): full-time technicians and **freelance** profiles.
- **Compensation templates and catalog** (`/app/settings/compensation-catalog`): tiered wage calculator.
- **Bonuses:** bonus types, bonus task definitions, and per-worker bonus configs.
- Payroll adjustments, payouts and CSV export.

## 11. Public Tracking Portal
- Token-gated link per ticket (`/track/[token]`) showing live status, scheduled visit details, and selected public custom fields.
- Phone-verified photo evidence.
- **Self-service quote approval**, with optional **6-digit OTP** verification.

## 12. Notifications & Integrations
- **Channels** (`/app/settings/notifications`): SMTP email, WhatsApp (Meta Cloud, Fonnte, WAHA, custom HTTP), Telegram Bot API, and **HMAC-SHA256 signed outbound webhooks**.
- SSRF protection for webhooks, with an opt-in for private targets.
- **Editable notification templates** (`/app/settings/notification-templates`).
- **Real-time in-app alerts** over SignalR (`/hubs/notifications`).
- Account emails: forgot/reset password, staff invite, email verification, optional public registration.

## 13. Security, Roles & Access Control
- **JWT auth** with workspace-scoped sessions.
- **Additive workspace RBAC:** roles, permissions and role-permission mapping, enforced by an authorization handler on every request. Org-level Owner/Admin/Executive visibility.
- User and role management (`/app/settings/users-roles`).
- **2FA for staff login** (`/app/settings/security`): authenticator TOTP, email OTP and 8 recovery codes.
- Secrets encryption at rest for gateway and notification credentials.
- Configurable CORS origins.

## 14. Reporting & Audit
- **Reports** (`/app/reports`) with CSV export.
- **Activity log** (`/app/activity`): audit trail of user, system and scheduler actions.
- Global search (`⌘K` / `Ctrl+K`).

## 15. Platform & Operations
- **Deployment:** Docker Compose runs MySQL 8.0, the API and the SvelteKit web app. Migrations and seeding run automatically.
- **Seeding:** roles, permissions, initial admin, optional demo data and a second internal-maintenance workspace.
- **Hangfire** background jobs with MySQL storage and a dashboard (Development).
- **Swagger** API docs (Development) and a `/health` endpoint.
- **Testing:** unit tests (calculators, blueprints, PM scheduling) and Testcontainers-based integration tests.
- **UX:** responsive console, collapsible sidebar, warm neutral design system, full `en` / `id` i18n.

---

### Feature matrix by operating mode
| Capability | Commercial | Internal Maint. | Hybrid |
|---|:-:|:-:|:-:|
| External customers & quotes | ✔ | – | ✔ |
| Invoices, tax, payments | ✔ | – | ✔ |
| Departments, cost centers, SLA | – | ✔ | ✔ |
| Zero-cost internal work orders | – | ✔ | ✔ |
| Public tracking portal | ✔ | optional | ✔ |
| Preventive maintenance | ✔ | ✔ | ✔ |
| Inventory, payroll, attendance, reports | ✔ | ✔ | ✔ |

*Compiled from the README, PRODUCT.md and the backend feature modules. Some details, such as the exact set of payment gateways, come from the code structure and weren't verified in the running app.*
