namespace Voluntro.SharedKernel;

/// <summary>
/// Errors that belong to no module. <c>common</c> is the one code prefix that isn't a module key.
/// </summary>
public static class CommonErrors
{
    /// <summary>
    /// The aggregate changed since the client (or the handler) read it: its <see cref="AggregateRoot{TId}.Version"/>
    /// no longer matches. The client reloads and tries again.
    /// </summary>
    public static readonly Error ConcurrencyConflict = Error.Conflict("common.concurrency_conflict");

    /// <summary>
    /// The save would have broken a unique constraint: something with the same unique value was saved first. Handlers
    /// check first and return a code of their own, so this one shows up only when two requests race. The client
    /// reloads and sees what is there now.
    /// </summary>
    public static readonly Error AlreadyExists = Error.Conflict("common.already_exists");
}
