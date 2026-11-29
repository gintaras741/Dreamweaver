using System.Security.Cryptography;
using System.Text;

namespace Dreamweaver.Api.Data.Seed;

/// <summary>
/// Fixed ids for seeded data, so the Bruno collection and the tests can refer to them.
/// The most important ones are written out; the rest are derived from a stable key.
/// </summary>
public static class SeedIds
{
    public static readonly Guid Admin = new("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid Mira = new("a0000000-0000-0000-0000-000000000002");
    public static readonly Guid Tomas = new("a0000000-0000-0000-0000-000000000003");

    public static readonly Guid Valderia = new("b0000000-0000-0000-0000-000000000001");
    public static readonly Guid DrownedArchive = new("b0000000-0000-0000-0000-000000000002");
    public static readonly Guid HollowStars = new("b0000000-0000-0000-0000-000000000003");
    public static readonly Guid Thornbury = new("b0000000-0000-0000-0000-000000000004");
    public static readonly Guid Saltglass = new("b0000000-0000-0000-0000-000000000005");

    public static readonly Guid JuozasII = new("c0000000-0000-0000-0000-000000000001");
    public static readonly Guid KingdomOfValderia = new("c0000000-0000-0000-0000-000000000002");
    public static readonly Guid BattleOfTheAshenFord = new("c0000000-0000-0000-0000-000000000003");
    public static readonly Guid StationMeridian = new("c0000000-0000-0000-0000-000000000004");

    /// <summary>A deterministic id for any other seeded row, e.g. For("valderia/kingsmere").</summary>
    public static Guid For(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("dreamweaver-seed:" + key));
        var bytes = hash.AsSpan(0, 16).ToArray();

        // Mark it as a version 8 (custom) RFC 9562 UUID.
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x80);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes);
    }
}
