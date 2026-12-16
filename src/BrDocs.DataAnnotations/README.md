# BrDocs.DataAnnotations

`System.ComponentModel.DataAnnotations` attributes for Brazilian documents, backed by the
[BrDocs](https://github.com/hadagalberto/brdocs-dotnet) value objects. Messages are pt-BR and can be
overridden through `ValidationMessages`.

```csharp
using System;
using System.ComponentModel.DataAnnotations;
using BrDocs.DataAnnotations;

var customer = new Customer { Cpf = "111.444.777-35", Cnpj = "12.ABC.345/01DE-35", Phone = "(11) 91234-5678" };
Console.WriteLine(Validator.TryValidateObject(customer, new ValidationContext(customer), null, true)); // True

public sealed class Customer
{
    [Cpf] public string? Cpf { get; set; }
    [Cnpj(AllowAlphanumeric = true)] public string? Cnpj { get; set; }
    [TelefoneBr(MobileOnly = true)] public string? Phone { get; set; }
}
```

Attributes: `[Cpf]`, `[Cnpj]`, `[CpfOrCnpj]`, `[Cep]`, `[Pis]`, `[TituloEleitor]`, `[Cnh]`,
`[Renavam]`, `[Placa]`, `[TelefoneBr]`, `[PixKey]`, `[LinhaDigitavel]`, `[ChaveAcesso]`, `[Cns]` and
`[InscricaoEstadual]`. `null` is valid (combine with `[Required]`); empty text is invalid.

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
