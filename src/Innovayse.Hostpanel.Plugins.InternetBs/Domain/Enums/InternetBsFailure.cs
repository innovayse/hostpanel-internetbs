namespace Innovayse.Hostpanel.Plugins.InternetBs.Domain.Enums;

/// <summary>
/// Why Internet.bs refused a call, read from the numeric error code of its answer and nothing else, so the text of the
/// answer, which echoes the values that were sent, is never needed.
/// </summary>
internal enum InternetBsFailure
{
    /// <summary>The API key and password were refused, or the connection is not usable (code 107002).</summary>
    AccessDenied = 1,

    /// <summary>The account does not hold the domain the call names (code 100005, "permission denied").</summary>
    NotHeld = 2,

    /// <summary>The domain cannot be registered (code 100017).</summary>
    DomainUnavailable = 3,

    /// <summary>A parameter was rejected or missing, and none of them is a contact field (codes 100002,
    /// 100003).</summary>
    InvalidRequest = 4,

    /// <summary>A contact field was rejected or missing (codes 100002, 100003 naming a contact field).</summary>
    ContactInvalid = 5,

    /// <summary>The domain is not open for a transfer (code 106003).</summary>
    TransferNotAllowed = 6,

    /// <summary>The DNS record or the forwarding rule exists already (code 100022).</summary>
    AlreadyExists = 7,

    /// <summary>The DNS record or the forwarding rule does not exist (codes 104002, 100023).</summary>
    Missing = 8,

    /// <summary>A DNS record and a forwarding rule of the same name exclude each other (code 104003).</summary>
    Conflict = 9,
}
