using Voluntro.BuildingBlocks.Application;
using Voluntro.SharedKernel;

namespace Voluntro.Api.IntegrationTests.Sample;

/// <summary>
/// Creates a customer. Names are unique (an index on <c>customers.name</c>), and the handler deliberately doesn't check
/// first: the index alone catches a duplicate, as it would when two requests race past a real handler's check.
/// </summary>
public sealed record CreateSampleCustomer(string Name);

public sealed class CreateSampleCustomerValidator : IValidator<CreateSampleCustomer>
{
    /// <summary>The same limit as the <c>name</c> column.</summary>
    public const int NameMaxLength = 200;

    public IReadOnlyList<FieldError> Validate(CreateSampleCustomer instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        if (string.IsNullOrWhiteSpace(instance.Name))
        {
            return [new FieldError("name", FieldErrorCodes.Required)];
        }

        return instance.Name.Length > NameMaxLength ? [new FieldError("name", FieldErrorCodes.TooLong)] : [];
    }
}

public sealed class CreateSampleCustomerHandler(ISampleDbContext db) : ICommandHandler<CreateSampleCustomer, SampleCustomerId>
{
    public Task<Result<SampleCustomerId>> HandleAsync(CreateSampleCustomer command, CancellationToken cancellationToken)
    {
        var customer = SampleCustomer.Create(command.Name);
        db.Customers.Add(customer);

        return Task.FromResult<Result<SampleCustomerId>>(customer.Id);
    }
}
