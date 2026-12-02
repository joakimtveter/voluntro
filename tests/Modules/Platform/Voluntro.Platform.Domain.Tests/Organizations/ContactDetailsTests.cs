using Voluntro.Platform.Domain.Organizations;

namespace Voluntro.Platform.Domain.Tests.Organizations;

public sealed class ContactDetailsTests
{
    [Fact]
    public void None_has_neither_email_nor_phone()
    {
        Assert.Null(ContactDetails.None.Email);
        Assert.Null(ContactDetails.None.Phone);
    }

    [Fact]
    public void Contact_details_compare_by_value()
    {
        var first = new ContactDetails(Email.Create("post@example.no").Value, Phone.Create("22000000").Value);
        var second = new ContactDetails(Email.Create("post@example.no").Value, Phone.Create("22000000").Value);

        Assert.Equal(first, second);
        Assert.Equal(ContactDetails.None, new ContactDetails(null, null));
    }
}
