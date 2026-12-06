# BrDocs.FluentValidation

[FluentValidation](https://fluentvalidation.net) rule extensions for Brazilian documents, backed by
the [BrDocs](https://github.com/hadagalberto/brdocs-dotnet) value objects.

```csharp
using System;
using BrDocs.FluentValidation;
using FluentValidation;

var customer = new Customer("111.444.777-35", "12.ABC.345/01DE-35", "(11) 91234-5678");
Console.WriteLine(new CustomerValidator().Validate(customer).IsValid); // True

public sealed record Customer(string? Cpf, string? Cnpj, string? Phone);

public sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(x => x.Cpf).MustBeCpf();
        RuleFor(x => x.Cnpj).MustBeCnpj(allowAlphanumeric: true);
        RuleFor(x => x.Phone).MustBeTelefoneBr(mobileOnly: true);
    }
}
```

Rules: `MustBeCpf`, `MustBeCnpj`, `MustBeCpfOrCnpj`, `MustBeCep`, `MustBePis`, `MustBeTituloEleitor`,
`MustBeCnh`, `MustBeRenavam`, `MustBePlaca`, `MustBeTelefoneBr`, `MustBePixKey`,
`MustBeLinhaDigitavel`, `MustBeChaveAcesso`, `MustBeCns` and `MustBeInscricaoEstadual`.

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
