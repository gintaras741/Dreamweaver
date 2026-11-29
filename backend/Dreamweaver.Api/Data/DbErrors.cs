using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Dreamweaver.Api.Data;

public static class DbErrors
{
    /// <summary>True when a save failed because of a unique index (PostgreSQL error 23505).</summary>
    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
