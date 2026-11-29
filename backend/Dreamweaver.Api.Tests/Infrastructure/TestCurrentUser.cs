using Dreamweaver.Api.Common;
using Dreamweaver.Api.Data.Seed;
using Dreamweaver.Api.Features.Users;
using Microsoft.AspNetCore.Http;

namespace Dreamweaver.Api.Tests.Infrastructure;

public enum TestUser
{
    Guest,
    Mira,
    Tomas,
    Admin,
}

/// <summary>Picks the seeded user from a request header, so each test request can act as anyone.</summary>
public sealed class TestCurrentUser : ICurrentUser
{
    public const string Header = "X-Test-User";

    public TestCurrentUser(IHttpContextAccessor accessor)
    {
        var value = accessor.HttpContext?.Request.Headers[Header].ToString();
        var user = Enum.TryParse<TestUser>(value, ignoreCase: true, out var parsed) ? parsed : TestUser.Guest;

        (Id, Role) = user switch
        {
            TestUser.Mira => (SeedIds.Mira, UserRole.Member),
            TestUser.Tomas => (SeedIds.Tomas, UserRole.Member),
            TestUser.Admin => (SeedIds.Admin, UserRole.Admin),
            _ => ((Guid?)null, (UserRole?)null),
        };
    }

    public Guid? Id { get; }

    public UserRole? Role { get; }

    public bool IsAuthenticated => Id is not null;

    public bool IsAdmin => Role == UserRole.Admin;
}
