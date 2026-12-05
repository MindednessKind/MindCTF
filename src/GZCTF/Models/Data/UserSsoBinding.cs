using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace GZCTF.Models.Data;

/// <summary>
/// Binds a platform user account to an external SSO identity provided by comMonitor.
/// </summary>
/// <remarks>
/// The identity is keyed by <see cref="SsoSubject"/>, the contestant ID issued by
/// comMonitor-Server, so a contestant keeps the same account across devices and
/// re-logins.
/// </remarks>
[Index(nameof(SsoSubject), IsUnique = true)]
[Index(nameof(UserId))]
public class UserSsoBinding
{
    [Key]
    [JsonIgnore]
    public int Id { get; set; }

    /// <summary>
    /// External identity subject: the comMonitor contestant ID.
    /// </summary>
    [Required]
    [MaxLength(Limits.MaxSsoSubjectLength)]
    public string SsoSubject { get; set; } = string.Empty;

    /// <summary>
    /// Identifier of the competition this binding belongs to, as issued by comMonitor.
    /// </summary>
    [MaxLength(Limits.MaxSsoSubjectLength)]
    public string? ContestId { get; set; }

    /// <summary>
    /// Device that completed the SSO login.
    /// </summary>
    [MaxLength(Limits.MaxSsoSubjectLength)]
    public string? DeviceId { get; set; }

    /// <summary>
    /// Display name reported by comMonitor at the last login.
    /// </summary>
    [MaxLength(Limits.MaxUserDataLength)]
    public string? DisplayName { get; set; }

    /// <summary>
    /// Seat number reported by comMonitor at the last login.
    /// </summary>
    [MaxLength(Limits.MaxUserDataLength)]
    public string? SeatNo { get; set; }

    /// <summary>
    /// Time of the first successful SSO login.
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Time of the most recent successful SSO login.
    /// </summary>
    public DateTimeOffset LastLoginAtUtc { get; set; } = DateTimeOffset.UtcNow;

    #region Db Relationship

    [JsonIgnore]
    public Guid UserId { get; set; }

    [JsonIgnore]
    public UserInfo? User { get; set; }

    #endregion Db Relationship
}

/// <summary>
/// One-time nonce issued when a platform entry link is opened, consumed by the
/// exchange callback to prevent replay and CSRF on the SSO landing page.
/// </summary>
[Index(nameof(Nonce), IsUnique = true)]
[Index(nameof(ExpiresAtUtc))]
public class SsoEntryTicket
{
    [Key]
    [JsonIgnore]
    public int Id { get; set; }

    /// <summary>
    /// Random nonce stored in the browser cookie and compared on callback.
    /// </summary>
    [Required]
    [MaxLength(64)]
    public string Nonce { get; set; } = string.Empty;

    /// <summary>
    /// comMonitor one-time platform code carried by the entry link.
    /// </summary>
    [Required]
    [MaxLength(Limits.MaxSsoSubjectLength)]
    public string PlatformCode { get; set; } = string.Empty;

    /// <summary>
    /// Device ID carried by the entry link.
    /// </summary>
    [Required]
    [MaxLength(Limits.MaxSsoSubjectLength)]
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// Client IP that opened the entry link.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "inet")]
    public System.Net.IPAddress CreatedFrom { get; set; } = System.Net.IPAddress.Any;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Set when the ticket has been used or invalidated.
    /// </summary>
    public DateTimeOffset? ConsumedAtUtc { get; set; }
}
