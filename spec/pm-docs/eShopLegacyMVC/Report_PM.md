
# eShopLegacyMVC — Product Manager Guide


> **service application** — status `ok`

The observed application is a legacy full-stack e-commerce catalog site built as an ASP.NET MVC 5 and Web API application on .NET Framework 4.7.2, with Entity Framework for persistence and Autofac for dependency injection. Its main runtime behavior centers on catalog item browsing and administration through MVC controllers, plus a small set of API-style endpoints for brand retrieval, a demo API response, and binary export of brand data. The core domain model consists of catalog items, brands, and types stored through a CatalogDBContext, with service-layer access abstracted behind ICatalogService and implemented either against the database or a mock in-memory source. MVC controllers orchestrate CRUD-style item flows, populate brand/type selections, and generate picture URIs, while a dedicated picture controller serves image bytes from a site folder based on catalog item data. Startup configuration in App_Start wires routes, bundles, filters, and Web API behavior, and an Autofac module assembles service, database, initializer, and ID-generation dependencies. The codebase also includes database initialization and seed-loading infrastructure that can populate catalog data from CSV/ZIP customization files or fallback preconfigured data, including extraction of item pictures. A small shared utilities assembly provides binary serialization helpers used by the web application's file-oriented API behavior, indicating some low-level transport or export support within the legacy system.

**Contents**

1. [Concept Index](#1-concept-index)
2. [Epic Overview](#2-epic-overview)
3. [Persona × Epic Matrix](#3-persona--epic-matrix)
4. [Epic Details & User Journeys](#4-epic-details--user-journeys)
5. [Traceability: Feature → Epic → Story](#5-traceability-feature--epic--story)

---

## 1. Concept Index


| # | Concept | Definition | Features | Epic |
|---|---------|-----------|----------|------|
| C1 | **Catalog Record** | A catalog record represents an individual item that can be managed through CRUD operations in the application. | EP-DELETE, EP-GET, EP-POST | E1 |
| C2 | **API Catalog Record Retrieval** | An API endpoint that enables the retrieval of catalog records programmatically. | EP-GET-api | E1 |
| C3 | **Catalog Record CRUD Operations** | CRUD operations allow users to create, read, update, and delete catalog records via various application endpoints. | EP-DELETE, EP-GET, EP-POST | E1 |



---

## 2. Epic Overview

Epics group features into cohesive business capability areas. Within each epic, features are ordered by **temporal phase** — when they fire in the lifecycle.

### Temporal Phases

| Phase | Icon | Description |
|-------|------|-------------|
| **Configure** | ⚙️ | System setup: metadata, templates, defaults, provisioning |
| **Create** | ✏️ | User initiates a new record: submit, generate, register |
| **Process** | 🔄 | Record is processed: execute, compute, transform, route |
| **Review** | 🔍 | Record is validated, searched, reviewed, inspected |
| **Close** | ✅ | Record is finalized: archive, export, aggregate, report |

### Epic Summary

| Epic | Name | Features | Temporal Span |
|------|------|----------|---------------|
| **E1** | Catalog Record Management | 4 | create → process → review → close |



---

## 3. Persona × Epic Matrix


Shows which personas interact with which epics.

| Persona | E1 |
|---------|:---:|
| **API Consumer** | 5 |



---

## 4. Epic Details & User Journeys

Each epic presents its capabilities organized by temporal phase, followed by scenario walkthroughs. Full feature-level traceability is in section 5.

### E1: Catalog Record Management

> Handling CRUD operations for catalog items, including API behavior for record retrieval and export.

#### Capabilities

**✏️ Create Phase**

- **Create and submit new catalog records** — Enables submission of new catalog records through API endpoints, allowing users to easily add new items to the catalog.
  - _Coverage:_ 1 feature (Submit a new catalog record, Receive confirmation of successful creation)


**🔍 Review Phase**

- **Review catalog records and API data** — Provides functionality to retrieve and review both catalog records and available API details, ensuring visibility into their content and structure.
  - _Coverage:_ 2 features (Retrieve catalog items, Review API details for catalog records)


**✅ Close Phase**

- **Delete catalog records** — Allows users to delete catalog records via API endpoints and confirm their successful removal, ensuring data management flexibility.
  - _Coverage:_ 1 feature (Delete a catalog record, Confirm deletion of the record)





#### Scenario Walkthrough

**✏️ Create Phase**

**Scenario: Submitting a new catalog item via API**

| Moment | What happens | User sees |
|--------|--------------|-----------|
| **User sends a submission request** | The API receives the request with the catalog record details. | The user receives a response indicating that the submission was received. |
| **System processes the record** | The API validates and saves the record to the catalog database. | The user receives a success notification, including the created record's details. |


_Coverage:_ Creation and submission of catalog records through the API


**Acceptance checks**

- [ ] API accepts valid requests and creates the catalog record in the database.
- [ ] API returns a success status and the created record details to the user.



**🔍 Review Phase**

**Scenario: Accessing and reviewing catalog records**

| Moment | What happens | User sees |
|--------|--------------|-----------|
| **User sends a retrieval request** | The API receives a request to fetch catalog record or endpoint details. | The user sees a response with the requested catalog data or API information. |
| **System validates and processes the request** | The API ensures the request is valid and retrieves data from the database. | The user receives comprehensive details matching their query. |


_Coverage:_ Reviewing catalog record and API details through available GET endpoints


**Acceptance checks**

- [ ] API allows successful retrieval of existing records or endpoints.
- [ ] Retrieved data includes expected details based on the user request.



**✅ Close Phase**

**Scenario: Removing a catalog record**

| Moment | What happens | User sees |
|--------|--------------|-----------|
| **User sends a deletion request** | The API receives the request to delete a specific catalog record. | The user sees a response acknowledging receipt of the request. |
| **System processes the deletion** | The API deletes the specified record from the catalog database. | The user receives a success response confirming the record was deleted. |


_Coverage:_ Deletion of catalog records through the API


**Acceptance checks**

- [ ] API successfully deletes the specified catalog record from the database.
- [ ] API provides a confirmation response to the user indicating the record was deleted.





---



## 5. Traceability: Feature → Epic → Story

| Feature | Name | Epic | Stories |
|---------|------|------|---------|
| EP-DELETE | DELETE / | E1 | 1 |
| EP-GET | GET / | E1 | 1 |
| EP-GET-api | GET /api | E1 | 1 |
| EP-POST | POST / | E1 | 2 |
| EP-POST | POST / | E1 | 2 |




### Summary Metrics

| Metric | Value |
|--------|-------|
| **Units** | 1 |
| **Epics** | 1 |
| **Features** | 5 |
| **Appendix story evidence** | 0 |

| **Source sections** | 1 |
| **Function refs** | 5 |


---

## Cross-unit graph

0 edge(s).

---

_Generated by SpecForge PM Docs. This document is **advisory** — a draft for a human PM to edit._
