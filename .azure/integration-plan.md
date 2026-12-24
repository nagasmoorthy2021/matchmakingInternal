# MatchMaking Integration Plan

- Backend: `services/matchmaking-api/`
- Backend run: `func start --csharp` in `services/matchmaking-api` or `dotnet run --project services/matchmaking-api/MatchMaking.Api.csproj`
- Backend port: 7071; health: `GET /api/health`
- Frontend: `services/matchmaking-app/`
- Frontend build: `npm --prefix services/matchmaking-app run build`
- Frontend web export: `npm --prefix services/matchmaking-app run web`

## API inventory
- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/auth/me`
- `GET /api/health`
- `GET /api/profiles`
- `GET /api/profiles/{id}`
- `POST /api/profiles`
- `PUT /api/profiles/{id}`
- `DELETE /api/profiles/{id}`
- `GET /api/admin/profiles`
- `PATCH /api/admin/profiles/{id}/review`
- `GET /api/openapi.json`

## Frontend API seam
- Stable interface: `services/matchmaking-app/src/api/types.ts`
- Live/mock swap point: `services/matchmaking-app/src/api/index.ts`
- Replace `mockClient` import with the live `ApiClient` implementation only in `index.ts`.
- Delete mock seam files: `src/api/mockClient.ts`, `src/api/previewState.ts`, `src/mocks/*`.
- Keep `src/api/types.ts` and all page/component imports of `api` unchanged.
- Wire auth cookies/bearer state to `/api/auth/register`, `/api/auth/login`, and `/api/auth/me`.

## Database and migrations
- Database: PostgreSQL
- Migration tool: EF Core migrations
- Migration directory: `services/matchmaking-api/Migrations`
- Connection settings: `ConnectionStrings:AppDb` / `ConnectionStrings__AppDb`
- Tables: `profiles`, `users`; document a `profile` to `profiles` mapping.
- Create migrations and runtime schema wiring in integration. **NO seed data is to be created.**

## Azure services
- PostgreSQL: Essential; EF/Npgsql provider, exact Development local setup, managed identity production endpoint.
- Blob Storage: Essential; Azurite in exact Development, managed identity in all other environments.
- Production storage endpoint: `AzureStorage:Endpoint`; never use keys or SAS in production.

## Auth
- JWT issuer/audience/signing settings: `Auth:Issuer`, `Auth:Audience`, `Auth:SigningKey`.
- Protect profile and admin routes; admin routes require `IsAdmin`.
- Registration, login, current-user, validation, and duplicate-account behavior are scaffolded.
- New accounts are not admins. A trusted operator must promote the designated admin account out-of-band after registration, for example: `UPDATE users SET "IsAdmin" = TRUE WHERE "Email" = lower('admin@example.com');`. Never expose admin promotion through public registration.

## Shared contracts
- Shared TypeScript types: `services/shared/src/types/index.ts`
- Shared schemas: `services/shared/src/schemas/validation.ts`
- OpenAPI: `services/matchmaking-api/openapi.json`

## Integration Results

- Status: Integrated
- EF Core migration: `20261202235601_InitialMatchMakingSchema`
- PostgreSQL migration applied at `127.0.0.1:55432`; migrated tables: `profiles`, `users`
- Schema validation: `profiles=0`, `users=0` after smoke-test cleanup; no seed or fixture data created
- Backend build: passed with 0 warnings and 0 errors
- Backend tests: 5 passed, 0 failed, including signed-token validation and rejection of unsigned/expired tokens
- Profile discovery: limited to approved profiles with `Visible` privacy settings
- Frontend build/export: Expo web export passed; mock and preview state usage removed
- Route registration: all 12 inventory functions registered
- Health: `GET /api/health` returned `200` and database/storage healthy
- Smoke: auth register/login/me, profile CRUD, admin list/review authorization, OpenAPI, and health passed; normal-user admin routes returned `403`
- End-to-end: frontend Expo web server and backend Functions host ran concurrently; frontend `http://127.0.0.1:8081/` and backend `http://127.0.0.1:7071/api/health` both returned `200`
