# Logili product requirements · Local MVP

**Release status** — Implemented for local demonstrations with fictional data. [Tested revision](https://github.com/durgarao3d6/RealEstateListingSite/commit/f6272cc27b4a2475d670294e7b4b4072d9431cd9) · [Acceptance results](https://github.com/durgarao3d6/RealEstateListingSite/actions/runs/49125660642) · [Run the demo](docs/local-demo.md)

This document defines the first release. The [original stakeholder PRD](docs/archive/original-prd.md) is preserved in full for future planning. Its verified-lead requirement, automation and multi-agent workflows do not apply to this MVP.

## Product outcome

A buyer can compare homes and request a callback. A staff member can see which property prompted the request and, when the buyer chooses to share it, how they explored that property. A buyer who declines analytics gets the same enquiry form.

Success means the staff member can identify the requested home, understand the available evidence and record a next step. The demonstration ends at a saved internal note. No message or call is sent.

## Users and terms

- **Buyer** — browses without an account. A returning browser may be shared by several people.
- **Operator** — one locally configured staff account. The operator can review pseudonymous sessions and unverified enquiries.
- **Session** — a group of permitted events separated from the next session by 30 minutes of inactivity.
- **Enquiry** — one intentional request with permission to respond. The contact is self-reported. No OTP, contact verification or automatic identity merge occurs.
- **Interest** — a rule applied to the shared session for the requested property. It does not establish identity, permission or probability of purchase.

## Release requirements and evidence

Each linked issue contains the original acceptance checklist. The [scope and walkthrough](docs/mvp-scope.md) describe the order of the demonstration.

| ID | User-visible requirement | Acceptance evidence |
| --- | --- | --- |
| [M1 · #1](https://github.com/durgarao3d6/RealEstateListingSite/issues/1) | Start locally with 12 published fictional homes across Vijayawada and Rajahmundry. Repeating setup preserves inventory and notes. | [Database checks](database/check.sql) and [restart rehearsal](scripts/acceptance.sh) |
| [M2 · #2](https://github.com/durgarao3d6/RealEstateListingSite/issues/2) | Filter by city, locality, type, BHK and maximum whole rupees, inclusive. Never display draft listings. | [Catalogue checks](scripts/test-catalog.py) |
| [M3 · #5](https://github.com/durgarao3d6/RealEstateListingSite/issues/5) | On phone and desktop, compare price, size, location and type. Return from detail with filters intact. Label illustrative media. | [Browser walkthrough](scripts/demo.py) |
| [M4 · #4](https://github.com/durgarao3d6/RealEstateListingSite/issues/4) | Optional analytics records ordered activity and estimated active time. Declining leaves browsing usable. Withdrawal hides linked activity on refresh. | [Tracking checks](scripts/test-tracking.py) and browser walkthrough |
| [M5 · #6](https://github.com/durgarao3d6/RealEstateListingSite/issues/6) | Record a request once on retry. Accept it when tracking is unavailable. Keep separate intentional requests distinct. | [Enquiry checks](scripts/test-enquiry.py) |
| [M6 · #3](https://github.com/durgarao3d6/RealEstateListingSite/issues/3) | Deny staff data without sign-in. End access on logout or after 30 minutes. Disable demo sign-in outside Development. | [Access tests](backend/tests/Logili.IntegrationTests/AccessTests.cs) and [expiry tests](backend/tests/Logili.IntegrationTests/StaffExpiryTests.cs) |
| [M7 · #7](https://github.com/durgarao3d6/RealEstateListingSite/issues/7) | Show the property, contact, permission, interest reason and optional timeline. Save a note and select New, Reviewing or Closed. | [Priority tests](backend/tests/Logili.UnitTests/InterestTests.cs) and browser walkthrough |
| [M8 · #8](https://github.com/durgarao3d6/RealEstateListingSite/issues/8) | Rehearse both journeys on SQL Server and retain a note after restart. | [Acceptance script](scripts/acceptance.sh) |

## Buyer choices

| Choice | Staff can see |
| --- | --- |
| No decision or decline | No optional activity from that visit. A separately submitted enquiry still shows the requested property and contact. |
| Accept analytics | Pseudonymous activity including structured filters, pages, form opens and estimated active seconds. No automatic association with an enquiry. |
| Share this session on the form | Only the referenced session can appear on that enquiry. Sharing is optional and unchecked initially. |
| Withdraw analytics | After successful server withdrawal and refresh, the journey and its interest reasons disappear. The separate enquiry and note remain. |

Require a name, one phone number or email, and permission to respond. Show an unverified receipt after a successful save. If withdrawal fails offline, stop collection locally and offer a retry. Do not describe withdrawal as physical deletion. Grant access lasts up to 30 days. No automated purge or formal deletion-request workflow is implemented.

## How to interpret the dashboard

| Priority | Evidence from the requested home in the shared session |
| --- | --- |
| High | At least two views **or** at least 120 recorded active seconds |
| Standard | A usable shared journey with neither signal |
| Unknown | No usable journey, including decline, withdrawal or an analytics outage |

For example, opening Krishna Terraces twice and sharing that session yields High. The same request without sharing yields Unknown. Viewing a different home twice does not raise this request’s priority.

The inbox count represents requests, including repeat customers. The session count covers up to 100 recent consenting sessions. A timeline shows at most its first 500 events. Active time is approximate. The counts cannot establish unique buyers or an overall visitor-to-lead conversion rate.

## Deferred scope and release gate

- **After the local MVP** — OTP, verified contact deduplication, account profiles, staff SSO and role-specific access, assignment, appointments, alerts, WhatsApp, SMS, email and automation.
- **Further product work** — listing administration, rentals, plots, more regions, maps, saved searches, attribution, exports, AI and advanced scoring.
- **Before real customer use** — approve retention and deletion, verify consent handling and staff access, test abuse controls, restore and load behaviour, and review the deployment. No public-launch, legal-compliance or million-user capacity claim is made.

Engineering references include the [running architecture](docs/backend-architecture.md), [MVP decision](docs/decisions/008-local-mvp.md) and [production design](docs/production-design.md).
