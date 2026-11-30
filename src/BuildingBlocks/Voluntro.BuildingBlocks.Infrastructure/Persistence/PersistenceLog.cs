using Microsoft.Extensions.Logging;

namespace Voluntro.BuildingBlocks.Infrastructure.Persistence;

internal static partial class PersistenceLog
{
    /// <param name="rows">Entity type names and keys only: IDs, never personal data.</param>
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "A save of {Context} hit a concurrency conflict on {Rows}; answered common.concurrency_conflict. " +
            "An UPDATE or DELETE matched no row: someone else saved first, or the row never existed (a bug).")]
    public static partial void ConcurrencyConflict(ILogger logger, string context, string rows, Exception exception);

    /// <remarks>No exception and no values: Postgres' detail names the duplicate value, which may be personal data.</remarks>
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "A save of {Context} broke unique constraint {Constraint} on {Schema}.{Table}; answered " +
            "common.already_exists. Two requests raced past the handler's check, or the handler doesn't check first (a bug).")]
    public static partial void UniqueViolation(
        ILogger logger, string context, string? constraint, string? schema, string? table);
}
