---
applyTo: "**"
---

# Data Layer Rules — EF Core

<!-- Shared baseline, owned by the build.vs repository (https://github.com/GriffinPlus/build.vs). -->
<!-- Consumer repos receive a copy on every build — never edit the copy, change build.vs instead. -->

> [!NOTE]
> **Applies only to repositories that use EF Core.** If the repo instructions state that the repository does not use
> EF Core, ignore this file entirely.
>
> This file extends the storage-independent rules in [data.instructions.md](data.instructions.md) with the EF Core
> mechanisms (`DbContext` configuration, migrations, change tracking, includes, compiled queries). The repo
> instructions name the `DbContext` (`<Product>DbContext` below); placeholders are explained in
> [base.instructions.md](base.instructions.md). The repo instructions win where they contradict this file.

## Entity Documentation

- The repository's `<Product>DbContext` is the single source of truth for constraints and indexes; the entity XMLDoc
  mirrors it.
- Usage hints in the entity XMLDoc name the EF Core shape, e.g. which `Include(...)` a navigation needs.

## DbContext Configuration

The `<Product>DbContext` follows two distinct ordering conventions — **alphabetical** for the top-level
`Configure*()` calls in `OnModelCreating`, and the **Entity Layout order** (see
[data.instructions.md](data.instructions.md#entity-layout)) for property/relationship calls *inside* each
`Configure*()` method.

### `Configure*()` Method Calls in `OnModelCreating` — Alphabetical

Keep the call list alphabetical and matching the physical method ordering in the file:

- No domain-grouping debates — entities are independent, so any grouping would be arbitrary.
- New entities slot in trivially.
- A single `Configure*()` method is easy to locate by name.

### Inside Each `Configure*()` — Mirror the Entity Layout

The calls inside a `Configure*()` method use the **same sections as the entity class**, with the same numbers and
markers. Within the sections (standard entities; join entities analogously):

| Section | Configuration calls |
|---|---|
| 1 | `ToTable(...)`, `HasKey(...)`, then `Property(Id).ValueGeneratedOnAdd()` (`ValueGeneratedNever()` for singletons) |
| 2 | `Property(PublicId)` |
| 3 | Per FK, in entity order: `Property(FK)`, then its `HasOne(...)`, then its `HasIndex(...)` |
| 4 | Timestamps, in entity order |
| 5 | Scalar fields, in entity order |
| 6 | `HasMany(...)` only for collections whose relationship is not configured on the dependent side |

- **Relationships are configured on the dependent side** — the entity that holds the FK column — in Section 3.
  Section 6 therefore stays `(none)` in most `Configure*()` methods.
- **Every `HasIndex(...)` goes directly after the `Property(...)` call of its first column.** This also applies to
  composite and unique indexes; there is no separate index block.
- **Never sort alphabetically inside `Configure*()`** — unlike the method list above, the calls mirror the entity
  so both can be read side by side.

### Section Markers in `Configure*()`

Every `Configure*()` method carries the same section markers as its entity class (see
[Section Markers](data.instructions.md#section-markers)):

- The marker goes directly above the section's first `Property(...)` / `HasOne(...)` / `HasIndex(...)` call.
- **Section 1 is marked too** — its marker goes at the very top of the lambda body, above `ToTable(...)`. `ToTable` /
  `HasKey` / `Property(Id)` all belong to Section 1 because the table mapping is part of *how the primary key is
  persisted* (table + key form one storage-identity unit). To make this explicit in the marker text, Section 1 is
  titled **`Table mapping & primary key`** for entities with an `Id`, and **`Table mapping & composite key`** for
  entities with a composite key (standard or join). It is never `(none)` in `Configure*()`, because `ToTable(...)`
  always lives there. All other sections use the same titles as the entity class.

## Migrations

Migration discipline is **phased** and tied to the MVP cut-over. The repo instructions state which phase the
repository is currently in; if they don't, assume **Post-MVP** (the safe default).

| Phase | Rule |
|---|---|
| **Pre-MVP** | Create a **new migration** for each schema change using `dotnet ef migrations add <Name>`. **Folding** schema changes into existing migrations (editing the migration `.cs`, its `.Designer.cs`, and the model snapshot in place) is **allowed** because the DB is not yet distributed. |
| **MVP cut-over** | Before the first deploy: delete **all** files in the data project's `Migrations/` folder (migrations, designers, and `<Product>DbContextModelSnapshot.cs`), then run `dotnet ef migrations add InitialCreate` to produce a single consolidated baseline that matches the current model exactly. Delete local dev/test `.db` files so they regenerate cleanly. |
| **Post-MVP** | **Folding is forbidden.** Every schema change must be a **new** migration. Existing migrations and designer files are append-only history — editing them in place would desynchronize deployed databases from the migration ledger. |

> [!IMPORTANT]
> The Pre-MVP folding allowance is a deliberate, time-limited exception — not a long-term pattern. A repository in
> the Pre-MVP phase must carry a `TODO(MVP): Consolidate migrations` note in its repo instructions and switch to
> Post-MVP after the cut-over.

## Service API Mechanisms

The observable contract of data services (method categories, detached results, predictable includes, mutation rules)
is defined in [data.instructions.md](data.instructions.md#service-api-conventions). EF Core implementations fulfill it
as follows:

- **Read and Projection APIs** use `AsNoTracking()` — always, without a tracking flag.
- **Includes** are expressed with `Include(...)` / `ThenInclude(...)`; the two-level depth limit means at most one
  `ThenInclude(...)` per chain. Do not include the reverse direction of an already included navigation — EF Core
  would fix it up, but it adds nothing and confuses the contract.
- **Existence Checks** use no `Include(...)` and should compile to `SELECT EXISTS(...)` or equivalent (`AnyAsync()`).
- **Mutation APIs** load the entity with tracking inside the service, mutate it, call `SaveChangesAsync()`, and return
  a `bool` or a freshly loaded detached entity. Tracked entities never leave the service.

### Compiled Queries

These rules apply only if the repository uses EF Core compiled queries.

- Each compiled query must be wired to at least one service-API method. Unused compiled queries are dead code — either
  wire them up or delete them.
- The compiled query's `Include(…)` shape must match the service method's documented contract exactly so it can serve as
  a drop-in hot-path replacement. This applies to Read APIs and Projection APIs alike.
- If the compiled hot-path is switchable (the repo instructions name the toggle), both branches must yield identical
  results — verify with `[Theory] [InlineData(false)] [InlineData(true)]` toggle tests.
- Compiled queries cannot accept a `CancellationToken`. Document on the hot-path branch that cancellation is best-effort
  only.
