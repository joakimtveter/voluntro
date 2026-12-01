# Value objects are mapped as EF complex types in their aggregate's row

Value objects (C# records with no identity, such as an `Address` or `ContactInfo`) are mapped as EF Core complex types (`ComplexProperty`), stored as columns in the row of the entity that holds them. A value object that is optional is an optional complex type. A collection of simple values (enabled locales) is a primitive collection (`text[]`). A collection of value objects is a complex collection stored as JSON in that same row. Anything with an identity of its own is a child `Entity<>` instead, never a value object.

We chose this over owned types because owned types are entities in disguise. They have a hidden key, can live in a table of their own (`OwnsMany`), and are tracked separately from their owner. A change to an owned type in its own table writes only that table, so the root's `xmin` doesn't change and a concurrent edit goes undetected ([ADR-0011](0011-aggregate-version-is-postgres-xmin.md)). Complex types have no key and no table of their own. Any change to one writes the owner's row, so the root's `Version` covers it with no extra code. Complex types also compare by value, which matches records.

## Considered options

- **Owned types** (`OwnsOne`/`OwnsMany`): the older EF mechanism, with table splitting or a separate table. They need a key, have reference semantics, and outside the root's row they escape the version check.
- **Value converters to a single column** (for example an address as one JSON string): hides the structure from queries and from the migration, and needs a hand-written converter per type.

## Consequences

- A value object's properties become columns prefixed with the property name (`address_street`, `address_postal_code`), through `EFCore.NamingConventions`. A single-value value object (`OrganizationNumber`, `Email`) gets an explicit column name (`organization_number`), not EF's `organization_number_value`. It stays a complex type rather than a value converter: EF loads it without calling `Create`, and its value can be queried.
- An optional value object maps to nullable columns. Its invariants ("postal code and city together") live in the value object's factory, not in the database.
- Replacing a value object replaces all its columns. Value objects are immutable, so there is no partial update to track.
- Complex types can't be queried by identity or referenced from another table. Anything that needs either is an entity.
- The first module to use them is Platform (`Organization`), and its persistence tests pin the mapping.
