# Voluntro — Architecture Overview

**Status:** agreed architecture (overview 2026-11-06, core platform grilled 2026-11-06, module system & API conventions grilled 2026-11-12, module persistence grilled 2026-11-13, command pipeline grilled 2026-11-13, domain events & outbox grilled 2026-11-17, Platform module grilled 2026-11-30, Organization grilled 2026-12-01, Organization updates grilled 2026-12-02).
Each module and milestone gets its own planning session; decisions are recorded here,
in [ADRs](../adr/) and in the [glossary](../../GLOSSARY.md).

## Context

Voluntro is a CRM-like app for churches and other volunteer-based organizations,
primarily for the Norwegian market (nb + en UI, Ukrainian later). The developer is
building it to sharpen architecture and development skills, so the design favours
explicit, compiler-enforced boundaries (Clean Architecture + DDD, modular monolith)
over shortcuts, and minimal third-party dependencies (free/OSS only).

## Key decisions

| Topic | Decision | ADR |
|---|---|---|
| Hosting | Self-hosted, one Organization per Installation, no TenantId. Future SaaS = database-per-tenant | [0002](../adr/0002-single-organization-installations.md) |
| Architecture | Modular monolith; 4 projects per module (Domain / Application / Infrastructure / Contracts) | [0001](../adr/0001-modular-monolith-four-projects-per-module.md) |
| Data access | EF Core directly, no repositories; one schema (named after the module key) + DbContext per module | [0010](../adr/0010-ef-core-directly-no-repositories.md) |
| Concurrency | Optimistic, on Postgres `xmin`, exposed as `Version` on `AggregateRoot` | [0011](../adr/0011-aggregate-version-is-postgres-xmin.md) |
| Value objects | EF complex types in their aggregate's row, never owned types | [0015](../adr/0015-value-objects-are-ef-complex-types.md) |
| Failures | `Result`/`Error` with stable error codes; exceptions only for bugs | [0003](../adr/0003-result-type-for-expected-failures.md) |
| Use cases | Handlers injected directly + hand-written decorators; no mediator | [0004](../adr/0004-handlers-injected-directly-no-mediator.md) |
| Command pipeline | Validation → Transaction → handler, built by a per-module registrar; one `SaveChanges` per command; EF retry on | [0012](../adr/0012-command-pipeline-one-save-per-command.md) |
| Domain events | Dispatched by the unit of work before the one save; handlers stay inside their module | [0013](../adr/0013-domain-events-dispatched-by-the-unit-of-work.md) |
| Integration | Outbox/inbox per module, at-least-once, plus query interfaces in Contracts; failure state per message, one API instance | [0005](../adr/0005-outbox-and-inbox-at-least-once-delivery.md), [0014](../adr/0014-outbox-delivery-per-message-single-instance.md) |
| Auth transport | ES256 JWT (10 min, in memory) + rotating refresh cookie with grace window | [0006](../adr/0006-jwt-access-tokens-with-rotating-refresh-cookie.md) |
| Authorization | Global permissions in Roles, resolved per request; resource rules in owning module | [0007](../adr/0007-global-permissions-resolved-per-request.md) |
| Identity | ASP.NET Core Identity as a generic subdomain (user type in Infrastructure) | [0008](../adr/0008-aspnet-core-identity-as-generic-subdomain.md) |
| Identity emails | Sent via integration events consumed by Communication | [0009](../adr/0009-identity-emails-sent-via-integration-events.md) |
| Who signs in | Everyone (staff, volunteers, members, parents). User ≠ Person | — |
| Module toggling | Runtime, by an Administrator; optional modules start disabled | — |
| Platform | .NET 11 (STS), C# 15, EF Core 11 + Npgsql, PostgreSQL, controllers, System.Text.Json, xUnit v3 | — |
| Dev orchestration | .NET Aspire (dev only); self-host via Docker + compose | — |
| Frontend | TanStack Start/Router/Query/Table/Form, Zod, shadcn on Base UI, Paraglide, oxlint + oxfmt | — |

## System context

```
 Browser ──► Caddy ──┬─ /      ► web  (TanStack Start: SSR public routes, client-only authed routes)
                     └─ /api/* ► api  (Voluntro.Api, modular monolith) ──► PostgreSQL (schema per module)
                                         │                              └► /data volume (keys, files)
                                         └──► Providers: Email (SMTP) / SMS / Payment
 Dev: Aspire starts Postgres, MigrationService, Api, web (Vite proxies /api), Mailpit.
```

Same origin keeps the refresh cookie first-party; CORS is never configured.
Caddy terminates TLS (HTTPS redirects, HSTS); the API serves plain HTTP behind it and has no `UseHttpsRedirection`.

## Repository layout

```
voluntro/
├─ Voluntro.slnx  global.json (SDK 11.0.x)  .editorconfig
├─ dotnet-tools.json         local tools: dotnet-ef 11.0.x (`dotnet tool restore`)
├─ Directory.Build.props     nullable, implicit usings, TreatWarningsAsErrors, AnalysisLevel=latest-recommended
├─ Directory.Packages.props  central package management
├─ GLOSSARY.md   docs/adr/   docs/architecture/
├─ src/
│  ├─ Host/
│  │  ├─ Voluntro.AppHost/          Aspire
│  │  ├─ Voluntro.ServiceDefaults/  OpenTelemetry, health checks (/health/live, /health/ready), resilience
│  │  ├─ Voluntro.Composition/      ModuleList.All: the one list of modules both hosts register
│  │  ├─ Voluntro.MigrationService/ applies every module's migrations, then exits
│  │  └─ Voluntro.Api/              composition root: builder.AddModules(ModuleList.All)
│  ├─ BuildingBlocks/
│  │  ├─ Voluntro.SharedKernel/                   IEntityId<TSelf>, Entity<TId>, AggregateRoot<TId>, IHasDomainEvents, IDomainEvent, Result/Result<T>, Error/ErrorType
│  │  ├─ Voluntro.BuildingBlocks.Contracts/       PageRequest, PagedList<T>, IIntegrationEvent; later Permission (depends on SharedKernel only)
│  │  ├─ Voluntro.BuildingBlocks.Application/     ICommandHandler/IQueryHandler, IDomainEventHandler, IIntegrationEventHandler, IValidator<T>, decorators, IUnitOfWork, IOutbox, ICurrentUser, IModuleActivation, IFileStorage
│  │  └─ Voluntro.BuildingBlocks.Infrastructure/  IModule + AddModule, handler registrar, ModuleUnitOfWork (domain event dispatch), SystemCurrentUser, module gate, ApiController + CreatedResponse, ProblemDetails, ModuleDbContext base + EF conventions, AddModuleDbContext + MigrateModulesAsync, design-time factory base, outbox/inbox tables + integration event consumers (inbox) + OutboxProcessor + OutboxProcessingService and cleanup job (AddOutboxProcessing), audit interceptor, local file storage
│  ├─ Modules/<Module>/Voluntro.<Module>.{Domain,Application,Infrastructure,Contracts}/   (+ <Module>.http)
│  └─ Providers/Voluntro.Providers.Email.Smtp/  (later: Sms.<Vendor>, Payments.<Vendor>, BreachedPasswords.Hibp)
├─ tests/
│  ├─ Voluntro.Testing/                          shared harness: VoluntroApiFactory, DatabaseTests + Postgres collection fixture, ProblemDetails helpers
│  ├─ Voluntro.AppHost.Tests/                    Aspire.Hosting.Testing smoke test (needs Docker)
│  ├─ Voluntro.ArchitectureTests/                hand-written reflection tests (see Architecture tests below)
│  ├─ Voluntro.Api.IntegrationTests/             WebApplicationFactory harness + test-only sample module (module system, errors, conventions)
│  ├─ Voluntro.Api.IntegrationTests.SampleContracts/  the sample module's Contracts (its integration event)
│  ├─ Voluntro.Api.IntegrationTests.Inbound/     second test-only module, consumes the sample module's events (one module per assembly)
│  ├─ BuildingBlocks/Voluntro.SharedKernel.Tests/ unit tests for the primitives (plain xUnit Assert)
│  ├─ BuildingBlocks/Voluntro.BuildingBlocks.Infrastructure.Tests/ convention tests on small contexts of their own (kept out of the project `dotnet ef` runs against; no database)
│  └─ Modules/<Module>/ *.Domain.Tests, *.Application.Tests, *.IntegrationTests
├─ web/                                          TanStack Start app
└─ deploy/   Dockerfiles (api, web, migrations), docker-compose.yml, Caddyfile
```

## Module anatomy & dependency rules

```
            Contracts  ◄──────────── (other modules may reference ONLY this)
               ▲    │
               │   SharedKernel, BB.Contracts
               │
 Domain ◄── Application ◄── Infrastructure ◄── Voluntro.Api / MigrationService
   │            │                 │
 SharedKernel  BB.Application    BB.Infrastructure, EF Core, ASP.NET Core
```

- **Domain**: aggregates, value objects (C# records), domain events, invariants. References SharedKernel only; no packages.
- **Application**: command/query handlers and validators. Uses the module's DbContext through a narrow interface (e.g. `IMembershipDbContext`). May reference other modules' Contracts. Never references BuildingBlocks.Infrastructure.
- **Infrastructure**: DbContext, EF configurations, migrations, controllers, Contracts implementations, event consumers, `IModule`. Persistence lives in `Persistence/` (context, design-time factory), `Persistence/Configurations/` and `Persistence/Migrations/`.
- **Contracts**: integration events, public query interfaces + DTOs, permission constants. No logic. References SharedKernel and BuildingBlocks.Contracts only; no packages, and **no other module's Contracts** (Contracts are leaves, so cross-module DTOs use `Guid`, not another module's ID types).
- **BuildingBlocks** never reference a module. BuildingBlocks.Contracts and BuildingBlocks.Application never reference BuildingBlocks.Infrastructure.
- In the diagram above and the tables below, **BB** is short for **BuildingBlocks** (`BB.Contracts` = `Voluntro.BuildingBlocks.Contracts`).
- Architecture tests enforce the rules that project references can't.

### Architecture tests

Allowed Voluntro references for module X (Y = any other module; ✅ allowed, ❌ forbidden):

| From ↓ / To → | SharedKernel | BB.Contracts | BB.Application | BB.Infrastructure | X.Domain | X.Application | X.Infrastructure | X.Contracts | Y.Contracts | Y.(other) |
|---|---|---|---|---|---|---|---|---|---|---|
| X.Domain | ✅ | ❌ | ❌ | ❌ | — | ❌ | ❌ | ❌ | ❌ | ❌ |
| X.Contracts | ✅ | ✅ | ❌ | ❌ | ❌ | ❌ | ❌ | — | ❌ | ❌ |
| X.Application | ✅ | ✅ | ✅ | ❌ | ✅ | — | ❌ | ✅ | ✅ | ❌ |
| X.Infrastructure | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | — | ✅ | ✅ | ❌ |

- **Mechanism**: the assembly references recorded in each DLL's metadata (ADR-0001), read from the file without loading it. The compiler only records references whose types are used, so the rules govern *used* dependencies; an unused `ProjectReference` passes.
- **Known blind spot**: a dependency that is only a compile-time constant leaves no reference. `const` values and `nameof(...)` are inlined by the compiler, so an assembly that uses nothing from another assembly except e.g. a permission constant (`const string` in a module's Contracts) passes every rule. As soon as it also uses a type, method or `static readonly` field from that assembly, the reference is recorded and the rules apply. Accepted for now; closing it would need source-level analysis (a Roslyn analyzer) instead of metadata.
- **Discovery**: the test project globs `ProjectReference`s to `src/BuildingBlocks/**` and `src/Modules/**` and scans the `Voluntro.*` assemblies listed in its own `deps.json`. A module is guarded as soon as it exists, before it is wired into the Api. The output folder itself is not scanned, so a DLL left behind by a renamed or deleted project (or another branch) is ignored.
- **Naming**: a module assembly is exactly `Voluntro.{Module}.{Domain|Application|Infrastructure|Contracts}` with a single-segment PascalCase module name; `SharedKernel`, `BuildingBlocks`, `Providers` and the Host names (`Api`, `AppHost`, `ServiceDefaults`, `MigrationService`, `Composition`) are reserved and never a module name. `Voluntro.{Host}` classifies as a Host assembly, which no layering rule judges. Any other scanned `Voluntro.*` assembly fails the build as unclassified.
- **Module list**: the test project also references `Voluntro.Composition`, and fails when an `IModule` declared in a module's Infrastructure assembly is missing from `ModuleList.All` (matched by assembly and type name). The rule is a pure function tested on made-up declarations; test-only modules live outside `src/Modules` and aren't judged.
- **Packages**: SharedKernel, BuildingBlocks.Contracts, Domain and Contracts may reference only the .NET shared framework (BuildingBlocks.Contracts included because every module's Contracts depends on it). Exceptions (e.g. NodaTime) get an explicit allow-list when the first one arrives. Application and Infrastructure are unrestricted.
- **Structure**: loading (assembly → referenced names) is separate from pure classification and rule functions. The rules are unit-tested on made-up reference graphs, so every rule is proven to fire even before any module exists. One `[Fact]` per rule against the real graph, failing with all `"A → B"` violations; a sanity test fails if any project on disk under `src/BuildingBlocks` or `src/Modules` is missing from the scan.
- **Out of scope for now**: Host projects (may reference anything) and Providers (rule added with the first provider).
- **Integration event names** (see Events) are the one rule that loads assemblies instead of reading metadata: an event's name is a static property's value and a module's key an instance property's, which metadata can't give. The rule is a pure function tested on made-up declarations, like the layering rules; the loader is tested on events declared in the test project.

## SharedKernel & application conventions

- **SharedKernel** is one flat namespace (`Voluntro.SharedKernel`) with no package references (enforced by an architecture test).
- **IDs**: `readonly record struct PersonId(Guid Value) : IEntityId<PersonId>`. `IEntityId<TSelf>` declares `Guid Value`, `static abstract New()` (→ `Guid.CreateVersion7()`) and `static abstract From(Guid)`, so generic code (EF converters, tests) can create and rehydrate IDs without reflection. Each ID overrides `ToString()` to return the bare Guid (clean structured logs). `From` is total: `From(Guid.Empty)` is legal, so a bogus route ID becomes a normal NotFound. One EF convention registers converters for all `IEntityId<>` types. v7 is ordered only across milliseconds; test ordering via `Guid.CreateVersion7(DateTimeOffset)`.
- **Entities**: abstract class `Entity<TId> where TId : struct, IEntityId<TId>`, `Id { get; private init; }`. Equal when same runtime type and same `Id` (`IEquatable`, `==`/`!=`, hash of type + Id), so different entity types sharing an ID type never compare equal. `protected Entity(TId id)` throws on an empty ID; a parameterless `protected Entity()` exists for EF materialization. No EF lazy-loading proxies (they break the runtime-type check). Value objects are records; no base class.
- **Aggregates & domain events**: `AggregateRoot<TId> : Entity<TId>, IHasDomainEvents`, with `protected Raise(IDomainEvent)`. The non-generic `IHasDomainEvents` (read-only `DomainEvents`, `ClearDomainEvents()`) lets the EF interceptor collect events without knowing `TId`. `IDomainEvent` is a pure marker; events are records with no timestamp/ID (those belong on integration events and outbox rows).
- **Failures**: `sealed record Error(Code, Type, Detail?)`, value equality. `Code` is validated in the constructor against `^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$` (throws on mismatch); that the first segment is the owning module's key is checked by an architecture test. One static factory per type (`Error.NotFound(code, detail?)`, …). `ErrorType` ∈ Failure (= 0, so an accidental default is a 500, not a 400), Validation, NotFound, Conflict, Forbidden, Unauthorized, with explicit values → HTTP status. Modules declare error catalogs next to the aggregate in Domain: `public static class PersonErrors { public static readonly Error NotFound = Error.NotFound("membership.person.not_found"); }`. `Detail` is English text for developers; it is returned as the ProblemDetails `detail` and appears in logs, so it **never contains personal data** (IDs only). Field-level validation errors: `Error` is unsealed for exactly one subtype, `sealed record ValidationError(IEnumerable<FieldError> errors) : Error` (SharedKernel, code `ValidationError.ErrorCode` = `common.validation_failed`, never empty, `Equals` compares the list's contents). Other errors that belong to no module live in `CommonErrors` (SharedKernel): `common.concurrency_conflict`, `common.already_exists`. `common` is the one prefix the error-code architecture test will allow that isn't a module key. `common.unexpected` stays a ProblemDetails-only code in BB.Infrastructure.
- **Results**: `Result` holds `Error?` with `[MemberNotNullWhen(true, nameof(Error))] IsFailure`; `Result<T> : Result where T : notnull` (a missing thing is a NotFound error, not a successful null). Private constructors; factories on the non-generic `Result` (`Success()`, `Failure(error)`, `Success<T>(value)`, `Failure<T>(error)`), because CA1000 forbids statics on generic types. Implicit conversions `T → Result<T>`, `Error → Result<T>`, `Error → Result`, so handlers `return person;` / `return PersonErrors.NotFound;`. Reading `Value` from a failure throws `InvalidOperationException` (a bug); `Failure(null)` throws `ArgumentNullException`. The inheritance lets decorators constrain `where TResponse : Result`.
- **Handlers**: `IQueryHandler<TQuery, TResponse>` with `Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken ct)`; no `IQuery<T>` marker. `ICommandHandler<TCommand, TResponse>` has the same shape, and `ICommandHandler<TCommand>` returns `Task<Result>` (updates, which can't return the new `version`). Command handlers never save. Each module registers its handlers explicitly in `IModule.Register`, no assembly scanning: queries as plain scoped services (`services.AddScoped<IQueryHandler<GetPerson, PersonDto>, GetPersonHandler>()`), commands, domain event handlers and integration event handlers through the module's handler registrar ([ADR-0012](../adr/0012-command-pipeline-one-save-per-command.md), [ADR-0013](../adr/0013-domain-events-dispatched-by-the-unit-of-work.md)):

  ```csharp
  services.AddHandlers<MembershipDbContext>()
      .AddValidated<CreatePerson, PersonId, CreatePersonHandler, CreatePersonValidator>()
      .Add<ArchivePerson, ArchivePersonHandler>()                        // no validator: no validation decorator
      .AddDomainEventHandler<PersonArchived, EndGuardianshipsHandler>()
      .AddIntegrationEventHandler<UserRegistered, LinkPersonHandler>();
  ```

  `AddValidated` is a name of its own because `Add<TCommand, THandler, TValidator>` would clash with `Add<TCommand, TResponse, THandler>`. The handler and validator classes are registered only as keyed services under a key the registrar keeps private, so nothing can inject a handler without its decorators, while the container still checks their constructors (`ValidateOnBuild`, in Development) and disposes them with the scope. A second registration for the same command throws, and so does `Add` (no validator) for a command with a non-nullable reference property or a `Version` (see Validation). The registrar records its registrations, and `AddModule` throws when the container holds an `ICommandHandler<…>`, `IDomainEventHandler<…>` or `IIntegrationEventHandler<…>` that didn't come from it (`services.AddScoped<ICommandHandler<…>, …>()`): a command handler would answer success and save nothing, and an event handler would never be called.

- **Command pipeline**: the registrar wraps every command handler as **Validation → Transaction → handler**, so no handler can be registered without its decorators or in another order. A test in BB.Infrastructure.Tests proves the order by recording calls with fakes: `[validate, handle, save]` for valid input, `[validate]` for invalid input, `[validate, handle, discard]` for a failing handler. Each decorator exists for both handler forms.
- **Analyzers**: CA1716 (identifiers matching VB keywords, e.g. `Error`, `New`) is disabled in `.editorconfig`; Voluntro is C#-only.
- **Validation**: domain invariants in value objects/factories (`Email.Create` → `Result<Email>`); request shape in hand-written validators run by `ValidationDecorator`.
  - `IValidator<in T> { IReadOnlyList<FieldError> Validate(T instance); }`: synchronous and never touches the database. A rule like "email already taken" belongs to the handler or domain and returns a Conflict.
  - Zero or one validator per command, passed explicitly to the registrar.
  - `FieldError(Field, Code)` (SharedKernel): `Field` is the camelCase JSON path the client sent (`customerName`, `lines[0].quantity`), or `$` for the body as a whole; `Code` is one snake_case word from `FieldErrorCodes` (`required`, `too_long`, `out_of_range`, `invalid_format`, and `invalid_value` from model binding), with no arguments (the frontend's Zod schema knows the limits). Arguments are added if a message ever needs a number the client can't know.
  - MVC's implicit `[Required]` on non-nullable reference types is off (`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`), so a missing property reaches the validator as null and is reported as `required`. Validators check non-nullable strings for null. Because nothing else would, the registrar's `Add` refuses a command with a non-nullable reference property; it needs `AddValidated`. Query parameters that may be left out are declared nullable (`string? Search`).
  - Update validators add `errors.RequireVersion(instance.Version)` (BB.Application): a missing `version` binds as 0, which `xmin` never is, so it is a 400 `version: [required]`, not a 409. The registrar's `Add` therefore also refuses a command with a `uint Version` property; whether the validator calls `RequireVersion` is not checked.
  - A non-empty list becomes a `ValidationError`; the handler never runs.
  - **Whitespace** in free-text fields, in every module: a whitespace-only value counts as missing (`required` if the field is required, `null` if optional), the domain trims what it stores, and length limits apply after trimming.
- **Transactions**: `TransactionDecorator` saves through `IUnitOfWork { Task<Result> SaveChangesAsync(ct); void DiscardChanges(); }`, implemented by `ModuleUnitOfWork<TContext>` (BB.Infrastructure) over the module's context ([ADR-0012](../adr/0012-command-pipeline-one-save-per-command.md), [ADR-0013](../adr/0013-domain-events-dispatched-by-the-unit-of-work.md)). It dispatches domain events (see Events), then makes one `SaveChangesAsync` with no explicit transaction; the audit interceptor runs inside that save, and also stamps new outbox rows' `occurred_at`.
  - Success → save. Failed result → `DiscardChanges` (`ChangeTracker.Clear()`), so nothing later in the scope can save half-changed entities. Exception → propagates.
  - A concurrency clash during the save → discard and return `CommonErrors.ConcurrencyConflict`. BB.Application has no EF reference, so `ModuleUnitOfWork.SaveChangesAsync` turns `DbUpdateConcurrencyException` into that failed `Result`. It logs the clash at Information with the rows it hit (type and ID only): a bug that updates a missing row fails the same way as a real conflict.
  - A unique-constraint violation during the save → discard and return `CommonErrors.AlreadyExists` (409 `common.already_exists`, issue #18). The constraint's name is logged; its values are not (they may be personal data) and nothing about it goes in `detail`. Handlers still check first and return their own code (`platform.organization.already_exists`), so the generic 409 only shows up when two requests race.
- **Concurrency**: `AggregateRoot<TId>` has `uint Version { get; private set; }`, mapped by convention as the row version on Postgres `xmin` ([ADR-0011](../adr/0011-aggregate-version-is-postgres-xmin.md)). Only the database assigns it, and it is compared for equality only (it wraps around). `version` in DTOs and update requests; clash → 409 `common.concurrency_conflict`.
  - An update handler loads the aggregate and checks the request's version with a one-line helper (`order.EnsureVersion(command.Version)` → `Result`, an extension in BB.Application whose error carries a `Detail` naming both versions). The `xmin` check at save time catches an edit between that load and the commit; the transaction decorator turns it into the same 409. Application never sets `OriginalValue` or touches `Entry()`.
  - A change that writes only child entities still writes the root: see Auditing.
- **Auditing**: `AggregateRoot<TId>` has `CreatedAt`, `CreatedBy`, `ModifiedAt`, `ModifiedBy` (`private set`, assigned only by the audit interceptor, like `Version`). Child entities carry none; the root's stamp covers the aggregate.
  - `By` is a `Guid` (SharedKernel can't know Identity's `UserId`); System is `SystemUser.Id` (BB.Application, `…0001`), neither `Guid.Empty` nor null. Background work acts as System.
  - All four are non-nullable; on insert `Modified*` equals `Created*`. No convention is needed: Npgsql maps `DateTimeOffset` to `timestamptz` and `Guid` to `uuid`, required because they are value types (the model tests pin it).
  - `ICurrentUser { Guid UserId { get; } }` lives in BB.Application. `AddModuleDbContext` registers `SystemCurrentUser` (BB.Infrastructure) and `TimeProvider.System` with `TryAdd`; Identity replaces the user. The interceptor is created per context from the scope the context lives in, so it gets that request's user. A scope with no request (an outbox consumer, a background job) must resolve to System: Identity's implementation falls back to `SystemUser.Id` there rather than throwing. `OutboxDeliveryTests` checks it for consumers under the Api's own registration.
  - The interceptor (`AuditInterceptor`) is added to every module context by `AddModuleDbContext`, and reads the tracked entries through `ChangeTracker.Entries()`, which detects changes first (a line added through a private list is only Added after that; `SavingChanges` runs before EF's own detection). For each added, modified or deleted `Entity<>` that isn't an aggregate root, it follows the foreign key whose principal has a navigation to it (`HasMany(order => order.Lines)`; recursively, for grandchildren) up to the root, finds that root's tracked entry by key (in an index built once per foreign key and save, not a scan per child) and stamps `ModifiedAt/By`. A reference by ID to another aggregate has no such navigation and is never followed. The root is marked modified even when the stamp's values are unchanged (same user, a stopped clock in a test), so its row is always written with its `xmin` check and concurrent edits of children are detected. These are bugs, and fail the save with `InvalidOperationException`: an entity with no owning navigation or more than one (a self-referencing `Replies` collection), a child moved to another aggregate (its owning foreign key changed: remove it and add a new one instead), and a root that isn't tracked (a child changed without loading its aggregate).
  - Only `Entity<>` children stamp the root: owned types in a table of their own and many-to-many join rows don't ([ADR-0011](../adr/0011-aggregate-version-is-postgres-xmin.md)).
  - Full change log later, for sensitive modules only.
- **Time**: `TimeProvider`; `timestamptz` (UTC); Organization's time zone applied at the edges.
- **Background jobs**: hand-written `BackgroundService` + `PeriodicTimer` (outbox, token cleanup, retention).
- **Files**: `IFileStorage`, local disk under `/data/files` first; S3-compatible later.
- **Ops**: options `ValidateOnStart`; no personal data in logs (IDs only); `traceId` on every response. EF's `EnableSensitiveDataLogging` is never on in a host, Development included: it logs SQL parameter values, which Aspire ships to the dashboard. Only the test harness may turn it on (its data is made up). `EnableDetailedErrors` logs no data and is fine in Development.

## API conventions

- Routes `/api/{module}/{resource}`; ID segments use the `{id:guid}` constraint, so a malformed ID is a 404 like any unknown one. Actions bind `Guid` and convert with `PersonId.From(id)`.
- JSON camelCase, enums as camelCase strings in both directions (integer enum values are rejected on input), nulls omitted. `JsonConventions.Apply` holds the rules; `AddApiJsonConventions()` applies them to both MVC's `JsonOptions` and the HTTP `JsonOptions` (used by ProblemDetails outside MVC and by the OpenAPI generator). A string in a JSON request body containing U+0000, which Postgres can't store in `text` or `jsonb`, is a binding error (`invalid_value`), not a 500 from the save. Only JSON bodies are checked: a route, query or form value, which doesn't go through the JSON converters, still reaches the database with its U+0000, so the first endpoint that binds a free-text string from one (a list's `search`) needs a model-binding check for it. The converter that rejects it, dictionary keys included, is in MVC's options only: in the HTTP ones the OpenAPI generator, which can't describe a custom converter, would document every string as any value (`{}`). In a route or query value an enum binds from its name in any casing, never from the integer behind it (`AddApiParameterConventions()`); MVC's own binder would accept `3` for a defined value.
- Lists: `?page=1&pageSize=25&sort=lastName:asc&search=…` → `{ items, page, pageSize, totalCount }`. `PageRequest` / `PagedList<T>` live in BuildingBlocks.Contracts so module Contracts can use them. Defaults page 1, pageSize 25; `PageRequest` clamps page to 1–21 474 836 (`int.MaxValue / 100`, so the offset `(page - 1) * pageSize` can't overflow an `int`) and pageSize to 1–100. `AddApiParameterConventions()` documents query parameters in camelCase in the OpenAPI document; MVC would otherwise list the C# names (`Page`, `PageSize`), which bind only because query binding ignores case. `sort` and `search` are raw strings until the first real list endpoint designs the sort grammar, the per-endpoint allow-list and the EF paging extension.
- Controllers derive from an abstract `ApiController : ControllerBase` (`[ApiController]`), return `ActionResult<TDto>` and branch explicitly: `result.IsFailure ? Problem(result.Error) : Ok(result.Value)`. `[ProducesResponseType<ProblemDetails>(…, "application/problem+json")]` only where an action can return it, always together with `[ProducesResponseType(StatusCodes.Status200OK)]`: declaring any response replaces the 200 MVC infers from the return type, so without it the success response vanishes from the OpenAPI document.
- Creates answer `201 Created` with a `Location` header and the body `{ id }`: `CreatedResponse(Guid Id)` in BB.Infrastructure, returned through an `ApiController` helper over `CreatedAtAction`, so the shape can't drift between modules. Create actions declare `[ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]` instead of the 200. Not the full resource: the `TransactionDecorator` saves after the handler returns, so the handler can't know the new `version`, and returning the resource would take a second read. A child resource without a GET of its own (an order line) answers 201 with `Location` pointing at its aggregate and the child's ID in `{ id }`, through the overload `CreatedAt(actionName, routeValues, id)`.
- Updates answer `204 No Content`.
- Errors: RFC 9457 ProblemDetails with `code`, `traceId`, and `errors: { field: [codes] }` for validation (`ApiController.Problem` writes a `ValidationError`'s field errors there).
  - `ErrorType` → status in one `switch`: Validation 400, NotFound 404, Conflict 409, Forbidden 403, Unauthorized 401, Failure 500 (a unit test covers every enum value). `detail` = `Error.Detail`.
  - `code` is present when there is one: on responses built from an `Error`, and `common.unexpected` on the 500. Framework-produced responses (unknown route, disabled module, automatic 400) carry none; the frontend falls back to the status.
  - `traceId` is the bare 32-hex W3C trace ID, the same value as the `X-Trace-Id` response header.
  - Unhandled exceptions → `UseExceptionHandler` → 500 with no exception message or stack trace in any environment; logged once.
  - `UseStatusCodePages` gives every bodyless 4xx/5xx a ProblemDetails body.
  - Errors are not content-negotiated: the body is `application/problem+json` whatever the `Accept` header. The framework's default writer refuses a request that doesn't accept JSON (status-code pages then answer `text/plain`); `AnyAcceptProblemDetailsWriter`, registered last by `AddApiProblemDetails()`, writes it instead.
  - `[ApiController]`'s automatic 400 (binding failures, e.g. `?page=abc` or an unreadable body) is kept, but its `InvalidModelStateResponseFactory` is replaced so it answers in the same shape: `code` `common.validation_failed`, each ModelState key as a camelCase path with the code `invalid_value`, an unreadable or empty body under the field `$`. No English messages. A name set explicitly on a parameter or on a property of its type (`[FromQuery(Name = "ID")]`, `[FromHeader(Name = "X-Request-Id")]`) is kept as declared, like in the OpenAPI document. A JSON path key loses its root `$`: `$.lines[0].quantity` → `lines[0].quantity`, `$[1].quantity` (an array body) → `[1].quantity`, `$['my key']` → `['my key']`; one with nothing left (`$.`, an empty dictionary key) becomes `$`. Only `$`, `$.…` and `$[…` are JSON paths: a query parameter named `$top` keeps its `$`.
- No versioning until needed.
- Built-in `Microsoft.AspNetCore.OpenApi` document at `/openapi/v1.json` and Swagger UI (Swashbuckle `SwaggerUI`) at `/swagger`, both in Development only; `.http` files per module are the versioned way to exercise endpoints.

## Module system

```csharp
public interface IModule
{
    string Key { get; }                    // "checkin"
    bool IsCore { get; }
    IReadOnlyList<string> DependsOn { get; }
    void Register(IServiceCollection services, IConfiguration config);
    // IEnumerable<Permission> Permissions { get; }   added with Identity, when permissions are first catalogued
}
```

- `IModule` lives in BuildingBlocks.Infrastructure. Modules are listed once, in `ModuleList.All` (`Voluntro.Composition`, a Host project), and both the Api and the MigrationService call `builder.AddModules(ModuleList.All)`. A test fails when a `Voluntro.*.Infrastructure` project under `src/Modules` declares an `IModule` that isn't in the list, so a module can't miss its tables. `AddModules` calls `services.AddModule(module, config)` for each. `AddModule` calls `Register`, adds the module as an `IModule` singleton and adds the module's assembly (`module.GetType().Assembly`) as an MVC application part. The integration-test harness registers test-only modules through the same `AddModule`.
- `AddModule` throws at startup on a duplicate `Key`, a second module claiming the same assembly, or a command, domain event or integration event handler registered without the handler registrar (checked after each module's `Register`).
- `AddModules` also validates the module graph once all modules are added (`ModuleGraph.Validate`, over every registered `IModule`), and throws on a `DependsOn` naming an unknown key, a core module depending on an optional one, or a cycle, listing every problem with the modules involved in one exception. Modules a test adds later with `AddModule` alone aren't checked.
- A controller belongs to the module whose assembly contains it; there is no `[Module]` attribute, so a controller can't be left ungated or carry a mistyped key. Controllers in Host projects belong to no module and are never gated.
- `IModuleActivation { bool IsEnabled(string moduleKey); }` lives in BB.Application, so any module's Application layer can ask (Identity hides disabled modules' permissions). It is synchronous and the single authority: Platform's implementation reads an in-memory cache and returns `true` for core modules. `AddModules` registers `AllModulesEnabled` (BB.Infrastructure) with `TryAdd` before the modules' `Register` runs, so Platform registers its implementation with `Replace`; a `TryAdd` there would silently lose.
- The cache (`ModuleActivationCache`, a Platform singleton) is loaded by an explicit startup step the Api calls before `app.Run()`, not by a hosted service. The gate treats an unloaded cache as a bug and throws, never as "everything disabled". After a successful enable or disable the Platform controller reloads it from the database (a tiny table); the save has committed by then, so no post-commit hook is needed. One API instance is assumed, so there is no cross-instance invalidation ([ADR-0014](../adr/0014-outbox-delivery-per-message-single-instance.md)).
- The **module gate** is middleware (`app.UseModuleGate()`) after routing and **before authentication and authorization**, so a disabled module answers 404 before any 401/403 could reveal it exists. It reads the endpoint's `ControllerActionDescriptor`, maps the controller's assembly to its module, and sets a bodyless 404; `UseStatusCodePages` makes that response identical to an unknown route's. A matched endpoint that is not a controller action is gated by path instead: `/api/{key}` belongs to module `{key}`. This covers the endpoints routing itself answers with (405 with an `Allow` header for a wrong method, 415 for a wrong content type), which would otherwise reveal a disabled module's routes.
- Disabled modules keep their data, keep consuming integration events, and their permissions are hidden (not removed) in the role editor.
- Enabling and disabling are described under Platform module below.
- `GET /api/platform/modules` → `[{ key, enabled, isCore, dependsOn }]` drives frontend navigation and route guards. A caller without `platform.modules.manage` sees only the enabled modules, so the list can't reveal a disabled one; Administrators see all of them. (The filter arrives with Identity in M1.3; until then the full list is returned.)

## Module map

| Module | Kind | Owns | Depends on (via Contracts) |
|---|---|---|---|
| **Platform** | core | `Organization` (profile + localization), `ModuleActivation`, Setup | — |
| **Identity** | core | Users, Sign-in methods, 2FA, Sessions, Roles, Invitations | Platform |
| **Membership** | core | People, households, guardian/child relationships, membership status, consents | Identity |
| **Communication** | core | Email sending (SMS later), templates per locale, delivery log (later) | — |
| **Payments** | optional | Payment intents, provider callbacks, refunds | — |
| Children's check-in | optional | Check-in sessions, check-ins, labels/pickup codes | Membership, Calendar |
| Small groups | optional | Groups, leaders, members, meetings | Membership |
| Calendar | optional | Events, recurrence | — |
| Tickets | optional | Ticket types, orders, tickets | Calendar, Payments, Membership |
| Room booking | optional | Rooms, resources, bookings | Calendar |
| Newsletter | optional | Lists, subscriptions, campaigns | Communication, Membership |

## Data & integration

- One PostgreSQL database; one schema + DbContext + migrations history per module; no cross-schema FKs. The schema is the module's key (`sample`, `platform`), and each schema holds its own `__EFMigrationsHistory` (EF's default table name; `EFCore.NamingConventions` makes its columns `migration_id` and `product_version`).
- Migrations applied by `Voluntro.MigrationService` only (Aspire `WaitForCompletion`; compose init step). The API never migrates and doesn't check for pending migrations (revisit at M1.7).
- Per-module `outbox`/`inbox` tables and a generic `OutboxProcessor<TContext>`; see Events.
- **Microservice path**: outbox → broker, query interfaces → HTTP/gRPC, schema → own database. Contracts don't change.

### Events

**Domain events** stay inside a module ([ADR-0013](../adr/0013-domain-events-dispatched-by-the-unit-of-work.md)).

- `ModuleUnitOfWork<TContext>` dispatches them before the one save. It collects the events from every tracked aggregate, clears them, and runs their handlers, repeating while handlers raise new events, up to 10 rounds (an 11th round throws `InvalidOperationException`). Then it saves. A direct `SaveChangesAsync` dispatches nothing.
- `IDomainEventHandler<in TEvent> where TEvent : IDomainEvent` (BB.Application): `Task<Result> HandleAsync(TEvent domainEvent, CancellationToken ct)`. A handler changes its own module's tracked entities through the narrow context, may query, may publish integration events, and never saves. The first failed `Result` stops the round, and the command fails with it and persists nothing.
- Several handlers for one event run in registration order. Handlers must not depend on the order of *different* events: across aggregates it follows the change tracker.
- Handlers are matched on the raised event's exact type, so `AddDomainEventHandler` throws for an event type that isn't sealed (a handler for an interface or a base record would never run).

**Integration events** cross modules through the outbox and inbox ([ADR-0005](../adr/0005-outbox-and-inbox-at-least-once-delivery.md), [ADR-0014](../adr/0014-outbox-delivery-per-message-single-instance.md)).

- **Events**: records in the publisher's Contracts implementing `IIntegrationEvent` (BB.Contracts), which declares `static abstract string EventType { get; }`, e.g. `"identity.user_registered.v1"`. An architecture test checks that events are declared only in a module's Contracts, follow the format `{moduleKey}.{snake_case}.v{N}` with the key the module's own `IModule.Key` returns (read from its Infrastructure assembly, not derived from its name), and that names are unique. A payload change means a new version. Events carry no ID or timestamp; those are on the outbox row. Because of the static abstract member, `IIntegrationEvent` can't be a type argument (CS8920), so APIs are generic (`Add<TEvent>`).
- **Publishing**: `IOutbox { void Add<TEvent>(TEvent integrationEvent) where TEvent : IIntegrationEvent; }` (BB.Application), implemented by `ModuleDbContext` and inherited by the module's narrow interface. Command handlers and domain event handlers may both publish. `Add` creates the row in the change tracker (ID v7, type, payload, `trace_parent` from `Activity.Current`); the audit interceptor stamps `occurred_at` (and `next_attempt_at`, equal to it) from `TimeProvider` in the save that adds it, so even a direct save never writes a row without a time. The row commits with the command or is discarded with it.
- **Outbox row** (`outbox`): `id` (UUIDv7, also the message ID), `type`, `payload` (jsonb), `occurred_at`, `trace_parent`, `attempts`, `next_attempt_at`, `processed_at`, `failed_at`. No error text (it may contain personal data; the log has it). Partial index on `next_attempt_at` over rows neither processed nor failed. Payloads use the outbox's own fixed `JsonSerializerOptions` (camelCase, enums as strings), deliberately not `JsonConventions`, so stored payloads don't change format with the API.
- **Inbox row** (`inbox`): key `(message_id, consumer)` plus `processed_at`. The consumer's name is the handler's full type name.
- `outbox` and `inbox` are internal BB.Infrastructure types mapped by `ModuleDbContext.OnModelCreating` in every module's schema, whether the module uses them or not. They aren't `Entity<>` types, so the audit interceptor ignores them.
- **Consuming**: `IIntegrationEventHandler<in TEvent>` (BB.Application): `Task<Result> HandleAsync(TEvent integrationEvent, CancellationToken ct)`, in the consumer's Application, registered through the consumer module's registrar (`AddIntegrationEventHandler<TEvent, THandler>()`) and run as **Inbox → Transaction → handler** in the consumer's context by an internal `IntegrationEventConsumer` (BB.Infrastructure, because the inbox is an EF table). It skips a message already recorded for that consumer, and records it in the same save as the handler's changes, through the consumer module's unit of work; a failed result discards both. The inbox's primary key is a second guard: a concurrent redelivery fails to insert its record and is retried, then skipped. The consumer's domain events are dispatched by that save. A module may consume its own integration events; within a module a domain event is the normal choice. Every consumer must be idempotent (at-least-once).
- **Registry**: each consumer registration adds an internal descriptor (event type name, consumer name, `TEvent`, how to resolve its pipeline). The descriptors are the type-name registry; only consumed types are ever deserialized.
- **Processor**: `OutboxProcessor<TContext>`, one per module context, polling every ~1 s with `PeriodicTimer`. It takes up to 20 due rows (`next_attempt_at` reached; it starts equal to `occurred_at`, so it is never null) in `occurred_at` order, and keeps taking batches while they come back full. "Due" means due when the call started: a failed message is due again a backoff after its attempt, so a slow batch can't bring it back within the same call, and the call ends even while new messages keep arriving. For each message, it finds the descriptors for `type`; a message nobody consumes is marked processed. For each consumer it creates a new DI scope (`ICurrentUser` is System), deserializes the payload and runs the pipeline. Every consumer is tried even when an earlier one failed. When all consumers succeed, the row is processed. The row is saved after each message (directly on the context: there are no domain events or audit columns on it), so delivered messages stay recorded if a later one stops the batch. Delivery order isn't guaranteed. Disabled modules still consume.
- **Failures**: a failed `Result` (including `common.concurrency_conflict`) and an exception both count as a failed attempt. `next_attempt_at = now + min(2^attempts s, 5 min)`; after `MaxAttempts` (10) the row is failed. Each failed attempt is logged as a Warning (message ID, type, consumer, attempt, exception) and giving up as an Error. An `OperationCanceledException` caused by the host shutting down doesn't count. Failure state is per message: one failing consumer fails the whole message, while the others skip it on redelivery through their inbox.
- **No claiming**: one API instance per database is assumed, so rows aren't locked or leased. The inbox keeps consumers safe if that is ever wrong; leases (`FOR UPDATE SKIP LOCKED`) come with a second instance.
- **Tracing**: the processor starts an `Activity` per (message, consumer) from `ActivitySource("Voluntro.Outbox")` (registered in ServiceDefaults), with the stored `trace_parent` as its parent, so a consumer shows up inside the originating request's trace.
- **Cleanup**: `OutboxCleanup.CleanUpAsync`, run by `OutboxCleanupService` when the API starts and then hourly, over every module context (the processors' context types), deletes outbox rows processed or failed more than `RetentionPeriod` (7 days) ago, and inbox rows older than that whose message is no longer pending in any module's outbox, with `ExecuteDeleteAsync`. A pending message is never deleted, however old, and neither are its inbox rows: after an outage longer than the retention period (or with a high `MaxAttempts`), a consumer that already handled a still-pending message would otherwise get it again. The pending IDs are read from every outbox before anything is deleted. What consumers did stays: only the outbox's bookkeeping goes.
- **Hosting**: modules never register hosted services. `AddModuleDbContext` registers each context's `OutboxProcessor<TContext>` as a plain singleton (also as `IOutboxProcessor`), which nothing runs on its own. The Api calls `AddOutboxProcessing()` once, after its modules: it adds `OutboxProcessingService` (one hosted service that runs every processor in a loop of its own, so a slow consumer in one module doesn't hold up another's outbox; a failing loop is logged and tried again on the next tick), `OutboxCleanup` with its hourly `OutboxCleanupService`, and `OutboxOptions` (section `Outbox`: `MaxAttempts`, `RetentionPeriod`, `PollingInterval`, `BatchSize`; `ValidateOnStart`). The MigrationService doesn't call it, so it registers processors but never runs them.
- **Testability**: the work and the loops are separate classes. Each loop calls a public method, `OutboxProcessor<TContext>.ProcessPendingAsync(ct)` (process due batches until none are left) or `OutboxCleanup.CleanUpAsync(ct)`, which tests call directly. Time comes from `TimeProvider`.

### Module DbContexts

- `ModuleDbContext` (BB.Infrastructure) holds everything that shapes the model, in sealed overrides, so runtime and `dotnet ef` build the same model and a module's context can't forget to call `base`:
  - `OnConfiguring`: snake_case names (`EFCore.NamingConventions`) and the history table in the module's schema.
  - `ConfigureConventions`: the conventions below.
  - `OnModelCreating`: `HasDefaultSchema(Schema)`, then a hook where the module applies its `IEntityTypeConfiguration`s.
- `protected abstract string Schema` returns the same `const` the module's `IModule.Key` returns (`public const string ModuleKey = "sample"`). The schema is fixed per context type, which matches EF caching one model per type and needs no DI at design time.
- `services.AddModuleDbContext<T>()`, called from `IModule.Register`, only supplies the connection: plain `AddDbContext` (scoped, no pooling) on the `NpgsqlDataSource` the host registers with `AddNpgsqlDataSource("voluntro")`. It also records the context type for `MigrateModulesAsync`. Not Aspire's `AddNpgsqlDbContext`: it needs `IHostApplicationBuilder` (`Register` gets `IServiceCollection`) and turns on retry-on-failure.
- Retry-on-failure is on: `AddModuleDbContext` calls Npgsql's `EnableRetryOnFailure()` with its defaults. Each command is a single `SaveChangesAsync` with no explicit transaction, so the strategy retries a query or a save by itself and never re-runs a handler ([ADR-0012](../adr/0012-command-pipeline-one-save-per-command.md)). An explicit transaction would have to be wrapped in `CreateExecutionStrategy().ExecuteAsync`. A lost acknowledgement on a save with no insert comes back as a 409 although the change was saved; accepted in ADR-0012.
- `AddModuleDbContext` also adds the audit interceptor. The handler registrar registers a `ModuleUnitOfWork<TContext>` (internal) over the module's context as its `IUnitOfWork`, scoped and keyed by the context type, so several modules' units of work can share a request scope. Tests resolve it with `GetRequiredKeyedService<IUnitOfWork>(typeof(TContext))`, or register their own under that key before `AddHandlers`, for command handlers only. The registrar records its unit of work, and `AddDomainEventHandler` and `AddIntegrationEventHandler` throw when another one holds the key: it would never dispatch a domain event or save a consumer's inbox record.
- `ModuleDbContext` implements `IOutbox` explicitly, and maps the `outbox` and `inbox` tables in every module's schema (see Events).
- Application handlers use the context through the module's narrow interface (`ISampleDbContext : IOutbox`: its `DbSet`s and `Add` for integration events; saving belongs to the `TransactionDecorator`).

**Conventions** are EF convention classes, so explicit configuration still wins in the rare case a module needs it.

- **IDs**: a generic `EntityIdConverter<TId> : ValueConverter<TId, Guid>` is registered for every `IEntityId<>` type in the assemblies of the context's `DbSet<>` entity types, i.e. the module's Domain. Cross-module references are `Guid`s, so a context never needs another module's ID types. An expression tree can't call a static abstract member (CS8927), so the converter reaches `TId.From` through a plain static helper method.
- **Keys**: primary keys of an `IEntityId` type, on aggregates and child entities alike, are `ValueGeneratedNever`. Otherwise a new child added to a loaded aggregate is taken for an existing row and saved as an `UPDATE`, which fails with a concurrency exception. EF Core 10 already leaves keys with a value converter ungenerated, so the convention guards against that default changing; the persistence tests cover the behaviour.
- **Aggregates**: on every entity type deriving from `AggregateRoot<>` (checked through its base types), `Version` is the row version on `xmin`, `DomainEvents` is ignored, and the four audit properties are required columns (`created_at`, `created_by`, `modified_at`, `modified_by`). The `Version` mapping is all or nothing: a module that configures `Version` itself owns the whole mapping, and the convention adds nothing to it.
- **Enums**: stored as text, using the C# member names (`Published`). The database isn't the API, so no camelCase converter.
- Child entities with their own identity are ordinary entity types (`HasMany` over a private field exposed as `IReadOnlyList`, cascade delete), not owned types. Value objects are complex types in their owner's row; a collection of simple values is a primitive collection (`text[]`) ([ADR-0015](../adr/0015-value-objects-are-ef-complex-types.md)).

**Migrations**

- Each module has a one-line `IDesignTimeDbContextFactory<T>` deriving from a generic base in BB.Infrastructure, so `dotnet ef` never starts a host. The project needs `Microsoft.EntityFrameworkCore.Design` (`PrivateAssets="all"`); with the factory, the project can be its own startup project, for a class library and for the test project alike.

  ```
  dotnet tool restore
  dotnet ef migrations add <Name> --project src/Modules/<Module>/Voluntro.<Module>.Infrastructure --output-dir Persistence/Migrations
  dotnet ef migrations add <Name> --project tests/Voluntro.Api.IntegrationTests --output-dir Sample/Persistence/Migrations   # test-only sample module
  ```

- Read every generated migration: the module's schema, snake_case names, and `Version` listed as `xmin` (`type: "xid", rowVersion: true`), never as `version`. Npgsql's SQL generator skips system columns, so no `xmin` column is created (`dotnet ef migrations script` shows the SQL).
- EF's `Migrate` throws when the model has changes no migration covers (`PendingModelChangesWarning`). The warning is never suppressed, so the test harness doubles as a "forgot a migration" check.
- `MigrateModulesAsync(IServiceProvider)` (BB.Infrastructure) migrates the recorded contexts in registration order (the order of `AddModules`), one module at a time, with no transaction across modules and no reordering by `DependsOn`. With no cross-schema FKs the order doesn't matter; after a partial failure the next run carries on.
- `Voluntro.MigrationService` is a plain host program, not a `BackgroundService`: build, `StartAsync` (so telemetry and logs reach the dashboard), `MigrateModulesAsync`, `StopAsync`. On failure it logs and returns exit code 1, and `WaitForCompletion` keeps the API from starting. It registers the same `ModuleList.All` as the Api.

## Platform module

Built in M1.2 without Setup, which needs Users and therefore Identity; Setup is planned with Identity in M1.3.

**Organization**

- One aggregate with an ordinary `OrganizationId`. A second row is impossible: a shadow `int` column `singleton` (the domain doesn't see it) with `HasDefaultValue(1)`, a unique index and a check constraint `singleton = 1`, so a raw insert with another value fails too. Not a `bool` defaulting to `true`: EF can't tell an unset `false` from a real one. There is no row until Setup creates it, and `GET /api/platform/organization` answers 404 `platform.organization.not_found` until then, which the frontend reads as "not set up".
- **Organization profile**: flat properties on the aggregate (no profile value object: its fields have no rule spanning them). All but the name are optional.
  - `Name` (required, ≤ 200) and `ShortName?` (≤ 50).
  - `OrganizationNumber?`: spaces removed (nothing else), then 9 digits, the first 8 or 9 (as every number Brønnøysundregistrene gives out; the check digit alone would accept `000000000`), the last the mod-11 check digit; stored as the 9 digits, formatted by the frontend.
  - `ContactDetails`: never null (`ContactDetails.None`), holding `Email?` (one `@`, no whitespace, control character or invisible format character, ≤ 254, the longest address SMTP delivers to; the shape Identity reuses) and `Phone?` (as entered: digits, spaces, `+`, `-`, `()`, ≤ 30; no normalization). The website is not a contact detail.
  - `Website?`: an absolute `http`/`https` URI, ≤ 2000, stored as entered (a `System.Uri` would normalize it). Since it is stored as entered, it must already be in the form a browser reads as absolute: written out as `scheme://` (`Uri.TryCreate` also accepts `http:example.no`, which a browser reads as relative), and with no user info (in `https://kirke.no@example.com` the host is `example.com`), backslash (which `Uri` turns into `/`), whitespace, control character or invisible format character (Unicode `Cf`: a zero-width space or a right-to-left override would hide where a displayed URL leads). Email and Website check these by code point: some `Cf` characters (the tag characters) lie outside the BMP, where a `char` sees only a surrogate.
  - `Address?`: `CareOf?` (≤ 100), `Street?` (≤ 200), `PostalCode` (4 digits) and `City` (≤ 100). No address is `null`; an Address always has postal code and city, so a street alone is invalid. The c/o line usually names a person: no part of an Address appears in a `Detail` or a log.
- **Localization**: a `Localization` value object (`DefaultLocale`, `EnabledLocales`, `TimeZone`), so its rules have one home in `Localization.Create`.
  - The supported locales are `enum Locale { Nb = 1, En = 2 }` in Platform.Domain (`Uk` later). Starting at 1 keeps `default(Locale)` from being a locale; undefined values are rejected. `locale.ToCode()` (a switch with no default branch) is the one place that gives the string form (`"nb"`); a test pins it to the API's JSON. Commands take `Locale?`, so a missing value is `required`, not a silent `Nb`.
  - Enabled locales (`text[]`) are non-empty, contain the default and have no duplicates (rejected, not removed). They are stored in enum order, and `Localization` compares them by content (record equality would compare the list by reference).
  - The time zone is a string, an exact, case-sensitive IANA ID: Windows IDs and other casings are rejected, not normalized. The check is `TryConvertIanaIdToWindowsId(id, out _) && TryFindSystemTimeZoneById(id, out var tz) && tz.HasIanaId`. The Windows ID is unused: the first call asks ICU whether the IANA ID exists in exactly that casing, which also rejects names that are only files in the zoneinfo directory (`posixrules`, `Factory`, `posix/…`). Not `tz.Id == id`, nor a set built from `GetSystemTimeZones()` (found in the review of #39): TimeZoneInfo caches zones by ID ignoring case, and on macOS, whose file system ignores case, a first lookup of `europe/oslo` caches the zone under that spelling, so every later `Europe/Oslo` gets it back from either API. ICU doesn't use that cache, and checking it first keeps wrong casings out of it. The lookup then confirms that the host's tzdata can load the zone, which the edges need. IANA's backward-compatible links (`Europe/Kiev`) pass; browsers' `Intl` lists may still offer them. `Antarctica/Troll` has no Windows mapping, so it is rejected. With invariant globalization every ID is rejected: the Docker image needs tzdata and ICU (M1.7).
- **Norway only for now**: `Country` `"NO"` (ISO 3166-1 alpha-2) and `Currency` `"NOK"` (ISO 4217) are plain strings, set by `Organization.Create` and changed by nothing (changing currency once Payments exists would corrupt amounts). The validation rules above are Norwegian. Other countries are a later decision.
- **Mapping**: value objects are complex types ([ADR-0015](../adr/0015-value-objects-are-ef-complex-types.md)). Single-value ones get explicit column names (`organization_number`, `contact_email`, `contact_phone`, `website`) instead of EF's `…_value`. What the EF 11 spike (2026-12-01) showed:
  - A nullable property (`Address?`) is an optional complex type with no configuration; with at least one required part it loads back as `null`, and setting it to `null` clears its columns.
  - A complex type holding complex types (`ContactDetails`) needs a private parameterless constructor: EF binds constructor parameters only to scalar properties.
  - A value object's properties are `{ get; private init; }`, not get-only. EF doesn't map a get-only property by convention, so it can't bind the private constructor that bypasses `Create` (found while building the domain in #27). `private init` still keeps `with` from changing them outside the type.
  - The enum-as-text convention doesn't reach a primitive collection's elements: without `PrimitiveCollection(l => l.EnabledLocales).ElementType(e => e.HasConversion<string>())` the column is `integer[]`.
  - Replacing a value object with an equal one (a new list with the same locales) is not a change; a different one writes the row and changes `Version`.
  - The singleton holds: a second row through EF fails with `23505` on `ix_organization_singleton`, a raw `singleton = 2` with `23514` on `ck_organization_singleton`.
- **Rules**: the domain guards everything it stores. `Organization.Create` and the value objects' `Create` return a failed `Result` with module codes, and the limits are public constants in Domain (`Organization.NameMaxLength`). Validators use the same constants for `required` and `too_long` and call the value objects' factories, mapping any failure to `invalid_format` on that field, so a valid request never fails in the domain.
- **Layout**: one file per use case (command, validator, handler), in a folder per aggregate (`Organizations/CreateOrganization.cs`); `IPlatformDbContext` at the Application root. Handlers and validators are `public sealed`, because `PlatformModule` registers them.
- **Commands**: `CreateOrganization(Name, ShortName?, Locale? DefaultLocale)` → `OrganizationId` has no endpoint of its own: Setup calls it. `Organization.Create` sets the time zone `Europe/Oslo`, enables every supported locale (so the default is always among them) and `NO`/`NOK`. A host that can't load `Europe/Oslo` lacks tzdata or ICU, so `Create` throws rather than returning `time_zone_invalid`: a deployment fault, not the client's. The handler checks first and returns 409 `platform.organization.already_exists`; two creates racing get `common.already_exists` from the index.
- **Updates** (planned 2026-12-02, #28): two on the same aggregate, each with `version`: `PUT /api/platform/organization/profile` and `PUT /api/platform/organization/localization` (204), one per settings page, so saving one can't overwrite the other. Both share the aggregate's one `version`, so saving both pages from the same read gives the second a 409.
  - **Commands are the request bodies** (no ID in the route): `UpdateOrganizationProfile(string Name, string? ShortName, string? OrganizationNumber, ContactDetailsDto? ContactDetails, string? Website, AddressDto? Address, uint Version)` and `UpdateOrganizationLocalization(Locale? DefaultLocale, IReadOnlyList<Locale> EnabledLocales, string TimeZone, uint Version)`. They reuse the GET's nested DTOs, so the bodies are the GET's `profile` and `localization` objects plus `version` by construction; non-nullable members are checked for null, as in `CreateOrganization`.
  - **Full replacement**: a missing or `null` optional field clears it; a missing `contactDetails` is `ContactDetails.None`, like `{}`. Sending the GET's object back changes nothing.
  - **Domain**: `ChangeProfile(string name, string? shortName, OrganizationNumber?, ContactDetails, Website?, Address?)` → `Result` takes built value objects and checks the name and short name through a helper it shares with `Create`; `ChangeLocalization(Localization)` replaces the whole value object. Handlers load the row (404 `platform.organization.not_found` without one), `EnsureVersion`, build the value objects (a small Application helper turns blank into `null` before a factory, which throws on `null`) and call the aggregate.
  - **Field codes**: `required` and `too_long` from the Domain constants, then the factory, any failure `invalid_format`, under the JSON path (`contactDetails.email`, `address.postalCode`). For Localization: no enabled locales → `enabledLocales: [required]`; duplicates → `enabledLocales: [invalid_format]`; a default that isn't enabled → `defaultLocale: [invalid_format]`; a time zone that isn't an exact IANA ID → `timeZone: [invalid_format]`. No new codes: the frontend's schema catches these first. `Localization.Create` stops at its first failure, so a body breaking two of these rules reports one; the `required` checks still run for every field.
  - **Address**: an `address` object counts as an address, so one with every part blank answers `address.postalCode: [required]` and `address.city: [required]`. The frontend sends `null` for no address.
  - **No change is no write**: a PUT with the stored values (after trimming and removing spaces from the Organization number) answers 204 and leaves `version`, `ModifiedAt` and `ModifiedBy` as they were, because an equal value object isn't a change to EF.
  - **Order**: validation runs before the handler, so before Setup an invalid body answers 400 and only a valid one 404.
  - The OpenAPI document is pinned for both: the localization body's `defaultLocale` and `enabledLocales` items reference the `Locale` schema, and each PUT documents 204, 400, 404 and 409.
- **`GET /api/platform/organization`**: an `AsNoTracking` projection into `OrganizationDto`, which uses the `Locale` enum so the OpenAPI document lists its values:

  ```json
  { "id": "…",
    "profile": { "name": "…", "shortName": "…", "organizationNumber": "…",
                 "contactDetails": { "email": "…", "phone": "…" }, "website": "…",
                 "address": { "careOf": "…", "street": "…", "postalCode": "0150", "city": "Oslo" } },
    "localization": { "defaultLocale": "nb", "enabledLocales": ["nb", "en"], "timeZone": "Europe/Oslo" },
    "country": "NO", "currency": "NOK", "version": 123 }
  ```
- **Logo**: deferred to M1.5, together with `IFileStorage` (PNG, JPEG or WebP only, never SVG; ≤ 1 MB; served anonymously).
- **Contracts**: `IOrganizationSettings.GetAsync(ct)` → `OrganizationSettingsDto(Name, ShortName?, DefaultLocale, EnabledLocales, TimeZone)`, or NotFound before Setup. Used by Communication (sender name, default locale) and Identity (locale fallback). A plain read with no cache: its own projection in Infrastructure, not shared with the GET (one is a promise to other modules, the other belongs to the frontend). Locales are strings from `ToCode()`. Contact details, address, country and currency are added when a consumer needs them.
- No domain or integration events in M1.2; each is added with its first consumer.

**ModuleActivation**

- One small aggregate per optional module: `ModuleActivationId`, `ModuleKey` (unique) and `Enabled`; the audit fields record who changed it and when. A row is created the first time a module is enabled; no row means disabled, so optional modules start disabled. Core modules never get a row.
- The rules need every module's `IsCore` and `DependsOn`, which live on `IModule` in BB.Infrastructure. Platform.Application declares `IModuleCatalog` (key, isCore, dependsOn per module), implemented in Platform.Infrastructure over the registered `IEnumerable<IModule>`. The rules span several rows, so they live in the handlers, not in one aggregate.
- `POST /api/platform/modules/{key}/enable` and `/disable`: idempotent, no `version` (they set a state, so the last write wins), 204.
  - Unknown key → 404 `platform.module.not_found`; a core module → 409 `platform.module.is_core`.
  - Enabling with a disabled dependency → 409 `platform.module.dependency_disabled`, with the missing keys in `detail`. Dependencies are never enabled automatically.
  - Disabling a module an *enabled* module depends on → 409 `platform.module.required_by`.
  - Two first enables racing on the same key hit the unique index → 409 `common.already_exists` (#18).

**Authorization**: M1.2's endpoints are open; nothing is deployed before M1.7. Identity (M1.3) adds `platform.organization.update` and `platform.modules.manage` to them, and the filtering of `GET /api/platform/modules`.

**Setup** (M1.3): while no Users exist, `/api/platform/setup` is open, guarded by a setup token printed to the log at startup. One command creates the Organization, the first Administrator (email treated as confirmed) and enables chosen modules, then signs in. The endpoint closes permanently. Setup stays in Platform and calls Identity through Identity's Contracts (a "has any Users" query and a "create first Administrator" command).

## Identity & authentication

- ASP.NET Core Identity (EF stores, `identity` schema); user type in Infrastructure. A User holds Email (= username, unique, case-insensitive), `DisplayName`, `PreferredLocale`. All other personal data belongs to the Person in Membership.
- **A preferred locale that isn't enabled** (decided 2026-12-02, #28): an Administrator may disable a locale that Users prefer. Their `PreferredLocale` stays stored, and locale resolution treats it as absent while it isn't an Enabled locale, so it applies again if the locale is re-enabled. Platform raises no event and asks Identity nothing.
- **Accounts**: Invitations by staff; Self-registration configurable, **off by default**. Self-registered Users must confirm their email before signing in. `UserRegistered` carries sign-up names for Membership.
- **Roles**: built-in Administrator (all permissions, immutable, ≥1 active) and **Basic**, the built-in default Role every new User receives (self-service permissions only); custom Roles; union of permissions.
- **Permissions**: `{module}.{resource}.{action}`, constants in each module's Contracts, exposed via `IModule.Permissions` (added to `IModule` with Identity), catalogued by Identity at startup; `[HasPermission(...)]` via a dynamic policy provider; resolved per request through cached `IPermissionProvider` keyed by user + `perm_version`.
- **Passwords**: NIST 800-63B — 12–128 chars, no composition rules; lockout 5 attempts / 15 min; built-in rate limiter on login, refresh, setup; optional pluggable breached-password check (off by default).
- **Tokens**: ES256 JWT, 10 min, `kid` + JWKS (current + previous key); refresh 14 days sliding, 90-day absolute cap per family, rotation with reuse detection and 10 s grace window; refresh cookie scoped to `/api/identity/refresh`.
- **Keys**: JWT signing keys and Data Protection key ring generated on first start in `/data/keys` (or supplied via config).
- **Flows**: password → (if 2FA) `{ requiresTwoFactor, challengeToken }` (5 min) → TOTP or recovery code → tokens. Passkey → tokens (counts as MFA). Passkey-only accounts allowed; a User never removes their last Sign-in method.
- **2FA**: optional TOTP with 10 single-use recovery codes; org setting (off by default) to require 2FA for Administrators; `identity.users.reset_mfa` lets an admin reset another User's 2FA and passkeys (audited, User notified).
- **Token lifetimes**: email confirmation & invitation 7 days, password reset 1 hour. Reset always returns 202.
- **Sessions**: Users list and revoke Sessions; password change/reset and MFA reset revoke all.
- **User ↔ Person**: Membership consumes `UserRegistered` to link or create a Person. Users created before Membership exists are backfilled when Membership is built.

## Communication (core sending)

- `IEmailSender` with SMTP provider (MailKit); Mailpit in dev. Sender address from provider config, sender name = Organization name.
- Identity publishes `UserInvited`, `EmailConfirmationRequested`, `PasswordResetRequested`, `TwoFactorReset`; Communication consumes, renders, sends.
- Templates: Fluid (Liquid), embedded per locale (`identity.password_reset.nb.liquid`); DB overrides editable by admins later.
- Recipient locale: User's `PreferredLocale` (while enabled) → Organization default.

## Internationalization

- UI `nb` (default) + `en`; `uk` later as another message file.
- API returns codes, never translated text; frontend translates (errors, permissions, enums).
- Locale resolution: signed-in User's `PreferredLocale` (while enabled) → locale cookie → `Accept-Language` → Organization default. No locale prefix in URLs (may be added for public SEO pages later).

## Pluggable providers

- Abstractions in the owning module's Application layer (`IEmailSender`, `ISmsSender`, `IPaymentProvider`, `IBreachedPasswordChecker`).
- One project per vendor under `src/Providers/`, selected by config (`Providers:Email:Type = "Smtp"`); secrets from env/user-secrets.
- Sends go through the outbox, so provider outages only delay messages.

## Frontend architecture

```
web/src/
├─ routes/            thin file-based routes; _public (SSR) and _authed (ssr: false) layouts
├─ modules/<module>/  api hooks, Zod form schemas, query-key factories, components
├─ shared/            ui (shadcn/Base UI), api core, auth, i18n (Paraglide), theme
```

- **API**: `openapi-typescript` (dev dependency) generates types from the OpenAPI document; `openapi-fetch` typed client; Zod only for forms and other untrusted input.
- **Auth**: access token in memory; on boot the authed layout calls `/api/identity/refresh`; refresh serialized across tabs with Web Locks, new token shared via BroadcastChannel; single-flight refresh on 401.
- **Passkeys**: native WebAuthn JSON APIs (`parseCreationOptionsFromJSON`, `parseRequestOptionsFromJSON`, `toJSON()`), no library.
- **Forms**: TanStack Form + Zod + shadcn `Field` components; server validation codes mapped to fields.
- **Theme & a11y**: light/dark/system; target WCAG 2.1 AA.
- **Tooling**: pnpm; oxlint (TanStack Query plugin via `jsPlugins`, alpha; Router plugin if it loads) + oxfmt; Vitest + Testing Library; Playwright E2E with virtual WebAuthn authenticator.
- **Dev**: Vite proxies `/api` to the Aspire-started API (same origin as production).

## Cross-cutting concerns

- **GDPR** (children's data, Datatilsynet): consent records, audit log, data export, deletion/anonymization, retention — designed into Membership and Check-in.
- **Observability**: `ILogger` + OpenTelemetry via ServiceDefaults; Aspire dashboard in dev; `traceId` in ProblemDetails.
- **Testing**: the harness (`VoluntroApiFactory`, `DatabaseTests`, the Postgres collection fixture, ProblemDetails helpers) lives in `tests/Voluntro.Testing`, shared by `Voluntro.Api.IntegrationTests` (sample/inbound modules, BuildingBlocks behaviour) and each module's `*.IntegrationTests`. Each integration-test project has its own container and collection. `VoluntroApiFactory` replaces `IModuleActivation` with an all-enabled fake by default; tests disable modules with `DisabledModules(...)`, and Platform's integration tests keep Platform's real implementation to prove enable → gate → 404 end to end. Domain unit tests; handler tests; integration tests via `WebApplicationFactory` + Testcontainers.PostgreSql (real Postgres per collection, reset between tests, never the EF in-memory provider); one Aspire.Hosting.Testing smoke test; hand-written architecture tests; Playwright for auth flows.
  - A test project plugs in with a few lines of its own: a `VoluntroApiFactory` subclass when it adds test-only modules (`AddModules`) or keeps the real activation (`UseRealModuleActivation`); a `PostgresDatabase<TApi>` subclass; a `DatabaseCollection` over it; and an abstract `DatabaseTests` deriving from `DatabaseTests<TApi>` with the collection attribute. xUnit finds collection definitions only in the test assembly, so these can't live in `Voluntro.Testing`. `ProblemDetailsResponses` has `ReadJsonAsync`, `ReadProblemAsync(status)` (asserts status, `application/problem+json` and the `status` member) and `Code()`; `LogCapture` records log entries, optionally for one category prefix.
  - Database tests derive from an abstract `DatabaseTests`. It carries `[Collection<DatabaseCollection>]` (xUnit v3 inherits it from a base class) and resets in `IAsyncLifetime.InitializeAsync`, so a database test can't run outside the collection or skip the reset. xUnit runs collections in parallel, so the database tests share one and run one at a time.
  - The collection fixture starts `postgres:18.6` (the image Aspire 17.0.0 runs; keep them in step), creates the database and migrates through `MigrateModulesAsync(factory.Services)`, the MigrationService's code path. The container moves to an assembly fixture once a project has a second database collection.
  - Reset **before** each test, so a failed test's rows stay for inspection: one hand-written `TRUNCATE … RESTART IDENTITY CASCADE` over every table in the module schemas except `__EFMigrationsHistory`. No Respawn.
  - `VoluntroApiFactory` takes an optional connection string. Tests that don't touch the database keep a dummy one (Npgsql connects only when a query runs) and need no Docker.
  - The test-only sample module keeps its in-memory items for the HTTP-convention tests, and adds a persisted `SampleOrder` aggregate with `SampleOrderLine` children that exercises every persistence convention. Its commands exercise every pipeline path: create (with a validator), `PUT /orders/{id}` with `version` (204), `POST /orders/{id}/lines` with `version` (a child-only change; 201 pointing at the order), and `POST /orders/{id}/place` (204), which changes the order and then fails on purpose when it has no lines (`sample.order.empty`) to prove a failure persists nothing. `SampleOrderDto` stays without lines or audit fields; tests read those from a fresh `SampleDbContext`.
  - Events are proven with two test-only modules. **A** is `sample`: a successful `PlaceSampleOrder` raises `SampleOrderPlaced`, whose domain event handler changes a second aggregate (`SampleCustomer`) and publishes `sample.order_placed.v1`; a failing handler proves the order and the outbox row roll back together. **B** is `inbound`, in a project of its own (`Voluntro.Api.IntegrationTests.Inbound`, because `AddModule` allows one module per assembly) with its own schema, context and migration; A's integration event lives in `Voluntro.Api.IntegrationTests.SampleContracts`, which B references as a real module would reference another's Contracts. B consumes `sample.order_placed.v1` with two handlers: one records a `ReceivedOrder`, the other fails on demand (a flagged customer name returns an error or throws), so a message can succeed for one consumer and fail for the other. `VoluntroApiFactory` removes `OutboxProcessingService` and `OutboxCleanupService`, so nothing is delivered or deleted behind a test's back; tests resolve `OutboxProcessor<SampleDbContext>` and `OutboxCleanup` and call `ProcessPendingAsync` and `CleanUpAsync`, and step a `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) through backoff and retention. `OutboxHostingTests` check that `Program.cs` adds both hosted services, and that registering modules (all the MigrationService does) adds none.
  - The smoke test runs Postgres without the AppHost's data volume (it passes `--Voluntro:UseDataVolume=false`, and the AppHost then skips `WithDataVolume()`), so a test run on a feature branch never migrates the dev database. `DataVolumeTests` check both settings on the application model, without Docker.
  - The smoke test asserts that the `migrations` resource exited with 0 and that api's `StartTimeStamp` is not before migrations' `StopTimeStamp`.
- **Deployment (self-host)**: Dockerfiles for `api`, `web`, `migrations`; `docker-compose.yml` with Postgres, `/data` volume, Caddy.

## Roadmap

**Milestone 1 — Core platform** (in order):
1. Solution skeleton, Aspire AppHost/ServiceDefaults, MigrationService, BuildingBlocks (SharedKernel, decorators, outbox/inbox, interceptors), architecture tests, integration-test harness
2. Platform module: Organization, ModuleActivation (shared module list, module-graph validation and shared test harness first)
3. Identity: password sign-in, JWT + refresh rotation, Sessions, Roles & Permissions, Invitations, Self-registration; Setup; authorization on Platform's endpoints
4. Communication core: SMTP/MailKit, Fluid templates, consumers for Identity events
5. Frontend shell: i18n, auth client, `IFileStorage` and the Organization logo, Setup wizard, sign-in, invitation/reset pages, org settings & modules admin, own security page
6. Identity: TOTP 2FA + recovery codes, then passkeys (with Playwright tests)
7. Docker images, compose, Caddy

**Afterwards** (one planning session each): Membership (incl. User backfill) → Small groups → Calendar → Room booking → Check-in → Payments + Tickets → Newsletter.

## Open questions

- Where `Locale` lives once Identity (`PreferredLocale`) and Communication (templates per locale) need it: neither can reference Platform.Domain, and Platform.Domain can't reference its own Contracts, so most likely SharedKernel (M1.3)
- NodaTime for Calendar recurrence
- Which SMS and payment vendors to support first
- Scope of the full change log for sensitive modules (Membership, Check-in)
- What the MigrationService registers from a module. Today `AddModules` runs each module's full `Register` and the host is started, although migrating needs only the DbContexts. No longer forced by the outbox: modules don't register hosted services, and the processors and their options come from the Api's `AddOutboxProcessing()` only. Revisit if a module's `Register` ever needs configuration the migrator doesn't have
- Least-privilege database users: the migrator owns the schemas, the API only reads and writes rows (M1.7)
- A pending-migrations check in the API, at startup or as a readiness check (M1.7)
- A command timeout for migrations. `MigrateAsync` runs with Npgsql's default 30 seconds, so a long index build or backfill would fail on every start (M1.7, or the first migration on a table with real data)
- The `Location` header of a 201 behind Caddy. `CreatedAtAction` builds an absolute URL from the request's scheme and host, and the API sees plain HTTP, so it would answer `Location: http://…`. Forwarded headers, or a relative `Location` (M1.7)
