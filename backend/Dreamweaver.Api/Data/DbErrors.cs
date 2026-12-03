using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Dreamweaver.Api.Data;

public static class DbErrors
{
    /// <summary>True when a save failed because of a unique index (PostgreSQL error 23505).</summary>
    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    /// <summary>
    /// True when a save referenced a row that no longer exists (PostgreSQL error 23503), e.g. a deleted user
    /// whose access token hasn't expired yet creates a world.
    /// </summary>
    public static bool IsForeignKeyViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };
}
