# BrDocs.Json

`System.Text.Json` converters for the [BrDocs](https://github.com/hadagalberto/brdocs-dotnet) value
objects (CPF, CNPJ, CEP, boletos, Pix payloads, ...). They write the formatted or the digits-only
form and read both; invalid input throws `JsonException`. They work with source-generated
`JsonSerializerContext`s through `[JsonConverter(typeof(...))]`.

```csharp
using System;
using System.Text.Json;
using BrDocs;
using BrDocs.Json;

JsonSerializerOptions options = new JsonSerializerOptions().AddBrDocsConverters();
string json = JsonSerializer.Serialize(Cpf.Parse("111.444.777-35"), options);
Console.WriteLine(json); // "111.444.777-35"
```

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
