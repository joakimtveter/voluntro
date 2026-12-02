namespace Voluntro.Platform.Domain.Organizations;

/// <summary>
/// How to reach the Organization: an email address and a phone number, each optional. Never null on the Organization:
/// no contact details is <see cref="None"/>. The website is not a contact detail.
/// </summary>
public sealed record ContactDetails
{
    public ContactDetails(Email? email, Phone? phone)
    {
        Email = email;
        Phone = phone;
    }

    // For EF Core, which binds constructor parameters only to scalar properties; Email and Phone are complex types.
    private ContactDetails()
    {
    }

    public static ContactDetails None { get; } = new(null, null);

    public Email? Email { get; private init; }

    public Phone? Phone { get; private init; }
}
