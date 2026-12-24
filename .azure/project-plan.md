# Project Plan

**Status**: Integrated
**Created**: 2026-11-30
**Mode**: NEW

---

## 1. Project Overview

**Goal**: Build MatchMaking as a privacy-conscious cross-platform app for discovering, creating, editing, and removing profiles. The project is designed so that every module is independently testable.

**App Type**: SPA + API

**API Login**: Yes

**Mode**: NEW

**Deployment Plan**: No deployment plan found

---

## 2. Backend - Azure Functions

| Component | Technology |
|-----------|-----------|
| **Language** | C# |
| **Runtime** | .NET |
| **Framework** | Azure Functions |
| **Package Manager** | dotnet (NuGet) |
| **Test Runner** | xUnit |
| **Mocking Library** | **NSubstitute** |
| **Test Command** | dotnet test |
| **Orchestration** | docker-compose |

The API uses isolated-process Azure Functions on .NET. It provides profile operations and a moderation queue with approve, reject, and blacklist decisions. Only approved profiles with suitable visibility are returned by discovery; rejected and blacklisted profiles are never listed.

---

## 3. Frontend — Web App

| Component | Technology |
|-----------|-----------|
| **Language** | TypeScript |
| **Framework** | React Native with Expo (web, iOS, and Android) |
| **Package Manager** | npm |
| **Test Runner** | jest |
| **Mocking Library** | jest.mock |
| **Test Command** | npm test |

---

## 4. Services Required

| Azure Service | Role in App | Environment Variable | Default Value (Local) | Classification |
|---------------|------------|---------------------|----------------------|----------------|
| PostgreSQL | Stores profiles, ownership relationships, profile attributes, moderation status, and review decisions | ConnectionStrings:AppDb | postgresql://localhost:5432/matchmaking | Essential |
| Blob Storage | Required Azure Functions storage account and future media storage | ConnectionStrings:Storage | UseDevelopmentStorage=true | Essential |

---

## 5. Prerequisites

### Run

| Tool | Service(s) | Installed | Version |
|------|------------|-----------|---------|
| Node.js | frontend | ✅ | v22.14.0 |
| npm | frontend | ✅ | 10.9.2 |
| .NET SDK | api | ✅ | 9.0.310 |
| Azure Functions Core Tools | api | ✅ | 4.0.7030 |

### Debug

| Tool | Service(s) | Installed | Version |
|------|------------|-----------|---------|
| Docker | api, PostgreSQL emulator, Azurite storage emulator | ✅ | Docker 27.4.0 |
| Docker Compose | api, PostgreSQL emulator, Azurite storage emulator | ✅ | v2.31.0-desktop.2 |
| Chrome or Edge | frontend | ❓ | Browser availability could not be confirmed |
| ms-azuretools.vscode-azurefunctions | api | ✅ | 1.23.0 |

---

## 6. Design System & UI

**Component Library**: Fluent UI v9

**Style Direction**: Warm and trustworthy matching experience with clear profile hierarchy, soft surfaces, restrained coral accents, and accessible list and form patterns.

**Typography**: Segoe UI Variable

### Color Palette

| Token | Hex | Usage |
|-------|-----|-------|
| `primary` | `#B43C54` | Primary profile actions, active navigation, and sign-in controls |
| `accent`  | `#6D5BD0` | Compatibility highlights and secondary selection accents |
| `surface` | `#F7F4F1` | App canvas and quiet surrounding backgrounds |
| `text`    | `#29262B` | Profile names, labels, and primary body text |
| `muted`   | `#716A70` | Captions, locations, and secondary profile metadata |
| `border`  | `#DED7D2` | Dividers, input borders, cards, and selected filters |

### Pages

| Page | Route | Purpose | Layout |
|------|-------|---------|--------|
| Profiles | `/` | Browse and filter approved, visible profile records | `header, nav, main, grid, actions` |
| Add Profile | `/profiles/new` | Create a profile that enters review before discovery | `header, nav, main, form, actions` |
| Admin Review | `/admin/review` | Review pending profiles and approve, reject, or blacklist them | `header, nav, main, list, actions` |
| Sign In | `/sign-in` | Sign in and return to the profile experience | `header, main, form, actions` |

### Sample Content

Profiles — Profile:
| Name | Location | Interests | Visibility | Review |
|------|----------|-----------|------------|--------|
| Maya Chen | Seattle, WA | Urban gardens, ceramics, jazz | Visible | Approved |
| Liam Walker | Portland, OR | Cycling, indie films, cooking | Visible | Approved |
| Sofia Alvarez | Austin, TX | Trail hiking, photography, books | Visible | Approved |
| Noah Williams | Denver, CO | Climbing, coffee, live music | Visible | Pending |

Add Profile — name: Noah Williams · location: Denver, CO · interests: Climbing, coffee, live music · visibility: Visible · review: Pending after submission

Admin Review — Profile:
| Name | Location | Interests | Submitted |
|------|----------|-----------|-----------|
| Noah Williams | Denver, CO | Climbing, coffee, live music | Today |
| Aisha Patel | Minneapolis, MN | Pottery, biking, local food | Today |
| Jordan Kim | San Diego, CA | Surfing, design, documentaries | Yesterday |

Admin Review — actions: Approve · Reject · Blacklist

Sign In — destination: Profiles

---

## 7. Project Structure

```
MatchMaking/
├── .azure/
│   └── project-plan.md
├── services/
│   ├── matchmaking-api/
│   │   ├── host.json
│   │   ├── local.settings.json
│   │   ├── MatchMaking.Api.csproj
│   │   ├── src/
│   │   │   ├── Functions/
│   │   │   ├── Services/
│   │   │   ├── Models/
│   │   │   └── Validation/
│   │   └── tests/
│   ├── matchmaking-app/
│   │   ├── app/
│   │   ├── src/
│   │   │   ├── api/
│   │   │   ├── components/
│   │   │   ├── screens/
│   │   │   ├── auth/
│   │   │   └── moderation/
│   │   ├── app.json
│   │   └── package.json
│   └── shared/
│       └── src/
│           ├── types/
│           └── schemas/
├── docker-compose.yml
├── package.json
└── .env.example
```

---

## 8. Route Definitions

| # | Method | Path | Description | Request Body | Response Body | Status Codes |
|---|--------|------|-------------|-------------|--------------|-------------|
| 1 | GET | `/api/health` | Health check | — | `{ status, services }` | 200, 503 |
| 2 | GET | `/api/profiles` | List only approved profiles allowed by visibility settings, with optional server-side filters | — | `{ items, total }` | 200, 401, 503 |
| 3 | GET | `/api/profiles/{id}` | Read an approved profile allowed by visibility settings | — | `{ profile }` | 200, 401, 403, 404, 503 |
| 4 | POST | `/api/profiles` | Create a profile; new profiles enter pending review and are not discoverable | `{ name, location, interests, visibility }` | `{ profile, reviewStatus }` | 201, 422, 401, 503 |
| 5 | PUT | `/api/profiles/{id}` | Update a profile | `{ name, location, interests, visibility }` | `{ profile, reviewStatus }` | 200, 422, 401, 403, 404, 503 |
| 6 | DELETE | `/api/profiles/{id}` | Remove a profile | — | — | 204, 401, 403, 404, 503 |
| 7 | GET | `/api/admin/profiles` | List profiles awaiting moderation; supports `reviewStatus=pending` filter | — | `{ items, total }` | 200, 401, 403, 503 |
| 8 | PATCH | `/api/admin/profiles/{id}/review` | Approve, reject, or blacklist a profile; only approved profiles with visible privacy settings are eligible for discovery | `{ decision: "approve" \| "reject" \| "blacklist" }` | `{ profile, reviewStatus }` | 200, 400, 401, 403, 404, 409, 422, 503 |

---

## 9. Next Steps

1. Run **azure-project-scaffold** to execute this plan
2. Run **azure-project-integrate** to wire the frontend to live data, smoke-test the backend, and create the migrations
3. Run **azure-debug-plan** → **azure-debug-generate** for Docker emulators and VS Code debugging
4. Run the **azure-deploy** agent when ready; it uses **azure-app-onboard** for architecture, cost estimation, IaC generation, provisioning, and health verification
