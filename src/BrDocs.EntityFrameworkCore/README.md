# BrDocs.EntityFrameworkCore

Entity Framework Core value converters for the [BrDocs](https://github.com/hadagalberto/brdocs-dotnet)
value objects. One call in `ConfigureConventions` maps every `Cpf`, `Cnpj`, `Cep`, `Pis`,
`TituloEleitor`, `Cnh`, `Renavam`, `Placa`, `TelefoneBr`, `Boleto`, `Arrecadacao`, `ChaveAcesso` and
`Cns` property (and its nullable counterpart) to a non-Unicode text column that holds the
digits-only form (`ToString("N")`; boletos and arrecadação codes store the 44-digit código de
barras). Each type gets a matching maximum length (11 for CPF, 14 for CNPJ, 44 for boletos, ...).

```csharp
using System;
using BrDocs;
using BrDocs.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

Console.WriteLine(new CpfValueConverter().ConvertToProvider(Cpf.Parse("529.982.247-25"))); // 52998224725

public sealed class Customer
{
    public int Id { get; set; }
    public Cpf Cpf { get; set; }          // column: "52998224725"
    public TelefoneBr? Phone { get; set; } // NULL or "11912345678"
}

public sealed class ShopContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.AddBrDocsConventions();
}
```

The converters (`CpfValueConverter`, `CnpjValueConverter`, ...) are public, so a single property can
also be mapped with `HasConversion<CpfValueConverter>()`. Reading text that is not a valid document
throws `FormatException`; map optional documents as nullable (`Cpf?`), because the `default` value
of most structs is not a valid document.

`InscricaoEstadual` is not converted: an IE is only meaningful together with its UF, which one text
column cannot hold. Store the UF and `ToString("N")` in two columns and rebuild the value with
`InscricaoEstadual.Parse(digits, uf)`.

Targets EF Core 8 on `net8.0` and EF Core 10 on `net10.0`. Unlike the other BrDocs packages, this
one is not marked trimming/Native AOT compatible, because EF Core itself is not.

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
