using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Users;
using Microsoft.Extensions.Options;

namespace Dreamweaver.Api.Features.Auth;

public sealed class DevelopmentUserOptions
{
    public const string Section = "DevelopmentUser";

    /// <summary>Which seeded account every request runs as: Mira, Tomas, Admin or Guest.</summary>
    public string As { get; set; } = "Mira";
}

/// <summary>
/// TEMPORARY (until JWT auth is added): every request acts as one seeded user, picked in
/// config with DevelopmentUser__As. This keeps the ownership rules real from day one.
/// </summary>
public sealed class DevelopmentCurrentUser : ICurrentUser
{
    public DevelopmentCurrentUser(IOptions<DevelopmentUserOptions> options)
    {
        (Id, Role) = options.Value.As.ToUpperInvariant() switch
        {
            "MIRA" => (SeedIds.Mira, UserRole.Member),
            "TOMAS" => (SeedIds.Tomas, UserRole.Member),
            "ADMIN" => (SeedIds.Admin, UserRole.Admin),
            "GUEST" => ((Guid?)null, (UserRole?)null),
            var other => throw new InvalidOperationException($"Unknown DevelopmentUser:As value '{other}'. Use Mira, Tomas, Admin or Guest."),
        };
    }

    public Guid? Id { get; }

    public UserRole? Role { get; }

    public bool IsAuthenticated => Id is not null;

    public bool IsAdmin => Role == UserRole.Admin;
}
