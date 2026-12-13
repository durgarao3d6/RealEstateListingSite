# Logili MVP · From property search to a sales enquiry

**Delivered · Local demonstration with fictional data**
Audience — the property team, developers and reviewers. This is the first release scope. The [current PRD](../prd.md) and [architecture guide](backend-architecture.md) describe this release. See the [original brief](archive/original-prd.md) for the longer-term product.

## What must the demo prove?

A buyer browses two properties, spends time on one and requests a callback. Can a staff member see which home prompted the request, understand the buyer’s interest and record the next step? Can the same buyer decline tracking and still submit a request?

The demo succeeds when both journeys work on a fresh local installation and the records survive a restart. No paid service, AI inference, messaging account, cloud deployment or third-party API key is required. Local compute, internet access for setup and development tools may still have costs.

## The smallest useful release

| ID | Deliverable | What reviewers can observe |
| --- | --- | --- |
| [M1 · #1](https://github.com/durgarao3d6/RealEstateListingSite/issues/1) | Local SQL Server and setup | Two databases on one local instance, repeatable migrations, fictional listings, restart persistence |
| [M2 · #2](https://github.com/durgarao3d6/RealEstateListingSite/issues/2) | Catalogue API | Search, filter and open a published property through the real .NET API |
| [M3 · #5](https://github.com/durgarao3d6/RealEstateListingSite/issues/5) | Public website | Responsive Concept B home, results and listing detail pages with local illustrative assets |
| [M4 · #4](https://github.com/durgarao3d6/RealEstateListingSite/issues/4) | Consent and activity | Decline, accept or withdraw optional analytics. Record pages, meaningful interactions and estimated active time |
| [M5 · #6](https://github.com/durgarao3d6/RealEstateListingSite/issues/6) | Enquiry capture | Save an unverified request and the property of interest even if analytics is down |
| [M6 · #3](https://github.com/durgarao3d6/RealEstateListingSite/issues/3) | Staff access | One protected demo staff account and a private staff API |
| [M7 · #7](https://github.com/durgarao3d6/RealEstateListingSite/issues/7) | Staff dashboard | Anonymous sessions, enquiry inbox, permitted journey, interest reasons and follow-up status |
| [M8 · #8](https://github.com/durgarao3d6/RealEstateListingSite/issues/8) | Demo acceptance | Reproduce both paths, exercise failure cases and verify the build with a short runbook |

### Buyer experience

Start with at least 12 fictional homes for sale across Vijayawada and Rajahmundry, with two or more localities per city. Include two 3 BHK homes below ₹90 lakh in Vijayawada. Use the Logili courtyard mark, serif headings, lime-plaster background and restrained regional accents. Use local images with documented rights or original illustrations. Show price, area, BHK, location and property type. Include clear loading, empty and error states. No map or login is required.

### What we record

| Decision | Allowed result |
| --- | --- |
| No answer or decline | No optional visitor identifier, events or personal journey. Store only the preference where needed. Search and enquiry remain available. |
| Accept analytics | A random browser ID, session ID, timestamps, route name, listing ID, structured filters, views, active intervals and enquiry-form opens. Staff can inspect pseudonymous journeys. |
| Explicitly share this session with an enquiry | Attach only this opted-in session using a server-validated opaque reference. Do not expose other visits. If consent or the reference cannot be validated, save the enquiry alone. |
| Withdraw | Stop optional collection, invalidate the browser association, hide the linked timeline and derived signals, and prevent queued events from relinking. Keep the separately requested enquiry. |

Use a 30-minute inactivity timeout. A return visit in the same consenting browser can be labelled returning. That label never establishes identity. Count visible, recently active intervals, exclude idle or hidden time, avoid overlap and label the most recent observed activity accurately. Avoid raw URLs, typed text, contact details and fingerprinting in analytics.

### What counts as a lead in this release

A valid callback request creates one **unverified enquiry**. Collect a name, one phone number or email, the listing ID and permission to respond. Explain that the demo sends nothing. Offer session sharing separately, off by default. Show a receipt only after the Core database commits. A new intentional request creates a separate enquiry. Network retries reuse a request key and a protected, short-lived form scope independent of analytics. A conflicting payload must not overwrite the original.

Never infer ownership from a cookie or merge people on unverified details. Staff can move an enquiry from New to Reviewing to Closed and leave an internal note. All contact and follow-up actions are simulated.

### What the staff member sees

Show separate counts for tracked sessions and unverified enquiries. A single staff member can open a time-ordered session, see time per listing and review an enquiry. Refresh on demand. Never expose contact information on the public site or in anonymous session rows.

For a shared session, show a simple, explainable priority. **High** means the enquired property was opened at least twice or had at least 120 active seconds. **Standard** means a shared journey exists without either signal. **Unknown** means no usable journey. Show the reason. Never penalise a buyer for declining analytics. This is a demo rule, not a probability of conversion.

## How this fits the accepted architecture

Keep controller-based ASP.NET Core, the existing project boundaries, Next.js, React staff UI and SQL Server. Use LogiliCore for catalogue and enquiries and LogiliTracking for grants and events. Keep the tracking host away from Core. The staff host may read permitted analytics through a restricted internal tracking API. Do not add a direct tracking database reference to the marketplace. Keep enquiry commits independent of tracking availability.

For this local MVP only, this scope supersedes the verified-lead gate in the plan and ADR 005. Use an unverified enquiry record with no verified contact identity. Defer the challenge flow entirely, including fake OTP. Use a development-only, fail-closed staff login with a locally configured secret instead of requiring an Entra tenant. Keep authorization, request validation, bounded inputs, duplicate protection and withdrawal in scope. The demo login must be disabled outside local development. Never publish this build with real customer data.

## Later releases

- Verified identities, OTP, SMS, WhatsApp, email, real calls, notifications and paid CAPTCHA services.
- Entra staff SSO, multi-agent assignment, automated follow-ups, cross-session customer profiles and verified-contact deduplication.
- Rentals, plots, additional cities, listing administration, maps, comparisons, site-visit scheduling, saved searches and alerts.
- AI recommendations, paid assets, external analytics, advanced scoring, campaign attribution and downloadable reports.
- Production deployment, distributed caches or brokers, delivery workers, load certification and the full production privacy and security review.

Before any public pilot, revisit verification, authentication, retention and deletion, abuse controls, operational monitoring and the production ADRs. No capacity or legal compliance claim is made by passing this demo.

## Five-minute acceptance walkthrough

1. Open a fresh browser, accept analytics and search Vijayawada for 3 BHK homes below ₹90 lakh. View a property, open another and return to the first.
2. Hide the tab briefly. Confirm hidden time is excluded. Submit fictional contact details and opt in to sharing this session.
3. Sign in as staff. Confirm one unverified enquiry, correct property, ordered timeline, High priority with the repeat-view reason, and a saved follow-up note. Replay the same request and confirm there is still just one record.
4. In a fresh browser decline analytics, submit a different request and confirm it appears with Unknown interest and no journey. Repeat with tracking offline. Check that an unauthenticated staff request is denied.
5. Withdraw consent in the first browser. Verify the linked journey disappears and the enquiry remains. Restart services, confirm records persist and repeat the seed without duplicating listings.

## Delivery order

Start with M1. Build M2 then M3. M4 and M6 can start after M1. M5 needs M2–M4. Integrate M4–M6 in M7. Close M8 only with evidence for all eight items. Track implementation in the [GitHub MVP backlog](https://github.com/durgarao3d6/RealEstateListingSite/issues?q=is%3Aissue%20MVP%20in%3Atitle).
