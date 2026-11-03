# eShop Catalog Manager — Product Guide

> **Audience:** product managers, business analysts and stakeholders planning or accepting the modernization.
> **Status:** draft for PM review. It is derived from the SpecForge spec (`spec/spec.yaml`), the legacy source (`legacy/`) and the recorded behavior probes (`evidence/`). Every statement traces to a source in [§10](#10-traceability).

---

## 1. Product summary

**eShop Catalog Manager** ("Catalog manager (MVC)" in the browser title) is a back-office web application for maintaining an online store's product catalog. Staff can:

- browse the catalog page by page and view an item;
- add new items;
- change item details such as price, stock levels, brand and type;
- remove items.

Each item has a product picture that the app serves to the browser. A small API exposes brand data to other systems.

| | |
|---|---|
| **Kind of product** | Internal catalog administration tool. It is not a customer storefront: there is no basket, checkout or ordering. |
| **Legacy platform** | ASP.NET MVC 5 + Web API 2 on .NET Framework 4.7.2, Entity Framework 6, SQL Server |
| **Modernization target** | .NET 8 ASP.NET Core MVC, EF Core + SQLite |
| **Size** | ~30 source files · 4 business entities · 7 screens · 8 user capabilities |
| **Security** | No sign-in. Anyone who can reach the site can change the catalog (see [§8](#8-risks-gaps-and-open-questions)). |

---

## 2. Personas

| Persona | Who they are | What they need |
|---|---|---|
| **Catalog Manager** (primary) | Merchandising or back-office staff who own product data | Find items quickly, keep names, prices and stock thresholds correct, add and retire products |
| **Integration Consumer** (secondary) | Another system, such as a storefront or reporting job, calling the API | A stable list of brands in JSON, by ID, plus a bulk brand export |
| **Platform Operator** (supporting) | IT / DevOps staff who deploy and seed the app | Predictable start-up, a seeded catalog for demos and tests, product pictures in place |

---

## 3. Business entities (glossary)

| Term | Meaning | Key fields / values |
|---|---|---|
| **Catalog Item** | A product the store sells | Name, Description, Price, Picture name, Brand, Type, Stock, Restock, Max stock, On Reorder |
| **Brand** | Who makes the product | Seeded: Azure, .NET, Visual Studio, SQL Server, Other |
| **Type** | What kind of product it is | Seeded: Mug, T-Shirt, Sheet, USB Memory Stick |
| **Stock** | Units available | Whole number, 0 – 10 million |
| **Restock** | Stock level at which the item should be reordered | Whole number, 0 – 10 million |
| **Max stock** | Upper limit of stock to hold | Whole number, 0 – 10 million |
| **On Reorder** | Flag showing a reorder is in progress | Yes / No |
| **Picture** | Product image shown in the list and on item pages | File name; image served at `/items/{id}/pic` |

The app starts with **12 seeded items** across the 5 brands and 4 types. An optional setting loads a custom catalog from CSV/ZIP files instead.

---

## 4. Epics and capabilities

| Epic | Capability | Phase |
|---|---|---|
| **E1 — Browse the catalog** | C1 Page through the catalog list (10 items per page by default, with Previous / Next) | Review |
| | C2 View one item's details, then optionally go on to edit it | Review |
| | C3 Return to the catalog list from any screen (header link, Cancel, Back to List) | Review |
| **E2 — Maintain catalog items** | C4 Create a new item, then return to the list | Create |
| | C5 Edit an item and save it, or see the form again with errors | Process |
| | C6 Review a delete confirmation, then delete or cancel | Close |
| **E3 — Product imagery** | C7 Show each item's picture in the list and on the Details, Edit and Delete screens | Review |
| **E4 — Brand data for integrations** | C8 Read brands through the API (all, or one by ID), plus a bulk brand export | Review |

---

## 5. User journeys

### J1 · Find and inspect an item (Catalog Manager)
1. Open the app. The **Catalog** list shows the first page of items with picture, name, description, brand, type, price, stock, restock and max stock.
2. Use **Next** / **Previous** to page through the catalog.
3. Choose **Details** on a row. A read-only page shows the picture and all fields.
4. From Details, choose **Edit** (→ J3) or **Back to List**.

### J2 · Add a new product (Catalog Manager)
1. On the Catalog list, choose **Create New**.
2. Fill in name, description, price and stock values, and pick **Brand** and **Type** from drop-downs. There is no picture input: new items always get the placeholder picture `dummy.png`.
3. Choose **[ Create ]**.
   - Valid data: the item is saved, the user returns to the list and the new item appears there.
   - Invalid data: the form is shown again with the user's input and error messages.
4. **[ Cancel ]** abandons the new item.

### J3 · Change an item (Catalog Manager)
1. From the list or Details, choose **Edit**.
2. The form opens pre-filled. The picture name is read-only ("Not allowed for edition").
3. Choose **[ Save ]**. Valid changes are stored and the user returns to the list; invalid input shows the form again with errors.
4. **[ Cancel ]** discards changes.

### J4 · Remove an item (Catalog Manager)
1. From the list, choose **Delete**. A confirmation page shows the item's picture and key fields.
2. **[ Delete ]** removes the item and returns to the list; the item can no longer be opened.
3. **[ Cancel ]** keeps the item.

### J5 · Read brand data (Integration Consumer)
- `GET /api/brands` returns all brands as JSON.
- `GET /api/brands/{id}` returns one brand, or *not found* if the ID doesn't exist.
- `GET /api/files` returns a bulk brand export.
- `DELETE /api/brands/{id}` replies *OK* but **intentionally deletes nothing**. This demo behavior comes from the original app.

---

## 6. Business rules and acceptance criteria

### 6.1 Rules

| # | Rule | Message shown |
|---|---|---|
| BR-1 | **Name** is required | Standard "required" message |
| BR-2 | **Price** must be 0 – 1,000,000 with at most two decimals | "The field Price must be a positive number with maximum two decimals." |
| BR-3 | **Stock** must be 0 – 10,000,000 | "The field Stock must be between 0 and 10 million." |
| BR-4 | **Restock** must be 0 – 10,000,000 | "The field Restock must be between 0 and 10 million." |
| BR-5 | **Max stock** must be 0 – 10,000,000 | "The field Max stock must be between 0 and 10 million." |
| BR-6 | Create, Edit and Delete forms carry an anti-forgery token | — |
| BR-7 | New items always get the placeholder picture `dummy.png` | — |
| BR-8 | The picture name can't be changed on Edit | — |
| BR-9 | Brand delete through the API never deletes data | — |

### 6.2 Acceptance criteria (behavioral parity)

These 23 checks were run against the legacy app, which passed all of them. They are the acceptance bar for the modernized app.

| ID | Given / When | Then |
|---|---|---|
| AC-01 | Open the home page | The catalog list shows the seeded items |
| AC-02 | Request page 2 with 5 items per page | The second page of items is shown |
| AC-03 | Open Details for item 1 | Item 1 is shown with price 19.50 |
| AC-04 | Open Details for an unknown item | *Not found* (404) |
| AC-05 | Open Details with no item ID | *Bad request* (400) |
| AC-06 | Request the picture for item 1 | A PNG image is returned |
| AC-07 | `GET /api/brands` | 5 brands are returned as JSON |
| AC-08 | `GET /api/brands/2` | The ".NET" brand is returned |
| AC-09 | `GET /api/brands/999` | *Not found* (404) |
| AC-10 | `DELETE /api/brands/2` | *OK* (200) |
| AC-11 | Read brand 2 after the delete | Brand 2 still exists |
| AC-12 | `GET /api` | *Not found*: the leftover "Hello World" controller is **not** reachable |
| AC-13 | `GET /api/files` | The brand export payload is returned |
| AC-14 | Open Create | The form shows brand and type lists and an anti-forgery token |
| AC-15 | Submit Create with no name and a negative price | Rejected; the form is shown again |
| AC-16 | Submit a valid Create | Returns to the list |
| AC-17 | Look for the new item | It appears in the list |
| AC-18 | Open Edit for the new item | The edit form is shown |
| AC-19 | Save an edit | Returns to the list |
| AC-20 | Re-open the item | The edited price (45.67) is kept |
| AC-21 | Open Delete for the item | The confirmation is shown |
| AC-22 | Confirm the delete | Returns to the list |
| AC-23 | Open the deleted item | *Not found* (404) |

---

## 7. Screens

| Screen | Purpose | Actions |
|---|---|---|
| **Layout** (shell) | Header, page title area and footer on every page | Header link → catalog list |
| **Catalog** (list) | Paged grid of items with thumbnails | Create New · Previous / Next · Edit / Details / Delete on each row |
| **Details** | Read-only view of one item | Edit · Back to List |
| **Create** | New-item form with brand/type drop-downs | [ Create ] · [ Cancel ] |
| **Edit** | Change an item; picture name is read-only | [ Save ] · [ Cancel ] |
| **Delete** | Confirmation showing the picture and key fields | [ Delete ] · [ Cancel ] |
| **Error** | Generic "an error occurred" page | — |

---

## 8. Risks, gaps and open questions

### 8.1 Product decisions needed

| # | Topic | Today | Question for the PM |
|---|---|---|---|
| Q1 | **Access control** | No sign-in; anyone with the URL can edit or delete products | Should the modernized app require sign-in (e.g. Entra ID) with roles such as viewer and editor? |
| Q2 | **Brand "delete" API** | Returns OK but does nothing | Keep it for compatibility, remove it, or make it real? |
| Q3 | **Bulk brand export** (`/api/files`) | Uses an obsolete .NET binary format (`BinaryFormatter`) that is a known security risk | Who consumes it? Can it switch to JSON or CSV? |
| Q4 | **Stock thresholds** | Stored, but nothing acts on them (no reorder alerts) | Is automated reordering in scope? |
| Q5 | **Picture management** | Users can't set a picture: new items get `dummy.png` and the name is read-only on Edit; pictures are only changed by the operator's data load | Is picture upload needed? |
| Q6 | **Catalog data at go-live** | 12 demo items; optional CSV/ZIP customization | Must the real catalog be imported at go-live? |
| Q7 | **Audit** | No record of who changed what | Is an audit trail required? |

### 8.2 Status of the current modernization attempt

The SpecSuite-generated .NET 8 app builds cleanly and passes its own 11 unit tests. However, it meets only **7 of 17** comparable acceptance checks from §6.2, against 23 of 23 for the legacy app, so it **should not be accepted yet**.

| Defect | Acceptance checks affected | Fix |
|---|---|---|
| Seed data invented instead of the legacy catalog | AC-01, AC-03, AC-16, AC-17 | Seed the 12 legacy items, 5 brands and 4 types |
| Brand API served at `/webapi/...` instead of `/api/...` | AC-07 – AC-11, AC-13 | Restore the `/api/brands` and `/api/files` URLs |
| Leftover "Hello World" `/api` controller made reachable | AC-12 | Remove it, or leave it unrouted |
| Pages have no shared layout or styling | Usability (not probed) | Port the Layout and CSS |
| A debug route controller was shipped | Security hygiene | Remove it |

### 8.3 Spec coverage notes

- The spec captures all 83 functions, the screens and the 4 entities; 98% of entries are high-confidence.
- SpecForge's route extraction didn't pick up the app's MVC URL patterns. It lists 5 endpoints at `/` instead of the real `/Catalog/...`, `/api/brands/...` and `/items/{id}/pic` URLs. The URLs in this guide come from the legacy source and the probe, not from the spec's route table.
- The spec records 71 open gaps, mostly about which controller action each form posts to. This guide resolves those from the source.

---

## 9. Suggested backlog for the modernization

| Priority | Story | Acceptance |
|---|---|---|
| P0 | As a catalog manager, I see the same catalog after migration as today | AC-01 – AC-06 |
| P0 | As an integration consumer, my existing `/api/brands` calls keep working | AC-07 – AC-12 |
| P0 | As an integration consumer, the brand export keeps working (format per Q3) | AC-13 |
| P0 | As a catalog manager, I can create, edit and delete items with today's rules | AC-14 – AC-23, BR-1 – BR-8 |
| P1 | As a catalog manager, the app looks and navigates as it does today | Layout, list and pager screens in §7 |
| P1 | As the business, only authorized staff can change the catalog | Per the Q1 decision |
| P2 | Remove dead or demo endpoints (`/api` hello, fake brand delete) | Per the Q2 decision |
| P2 | Restock alerts, picture upload, audit trail | Per Q4, Q5, Q7 |

---

## 10. Traceability

| Section | Source |
|---|---|
| Entities, fields, validation rules | `legacy/src/eShopLegacyMVC/Models/CatalogItem.cs`; `spec/spec.yaml#/models` |
| Seed data | `legacy/src/eShopLegacyMVC/Models/Infrastructure/PreconfiguredData.cs` |
| Capabilities C1–C8 | `spec/spec.yaml#/journeys/behavior/capabilities` |
| Screens and button labels | `legacy/src/eShopLegacyMVC/Views/Catalog/*.cshtml`; `spec/spec.yaml#/components/pages` |
| Controller behavior | `spec/spec.yaml#/modules` (`controllers/catalogcontroller`, `controllers/piccontroller`, `webapi/brandscontroller`, `webapi/filescontroller`) |
| URLs | `App_Start/RouteConfig.cs`; the `PicController.cs` route attribute; `evidence/legacy/legacy-probe.json` |
| Acceptance criteria | `evidence/legacy/legacy-probe.json` (23/23); `evidence/modern/ci/modern-probe.json` (7/17) |
| Machine-generated PM draft | `spec/pm-docs/eShopLegacyMVC/Report_PM.md` (SpecForge `pm-docs`, gpt-4o) |
