# BrDocs.OpenApi

OpenAPI schemas for the [BrDocs](https://github.com/hadagalberto/brdocs-dotnet) value objects in
ASP.NET Core's built-in OpenAPI generator (`Microsoft.AspNetCore.OpenApi`, .NET 10). Without it the
generator reflects over the structs and documents `Cpf`, `Cnpj`, ... as objects; with it every
value object (and its nullable counterpart) is the string the `BrDocs.Json` converters read and
write:

```json
{ "type": "string", "pattern": "^(\\d{3}\\.\\d{3}\\.\\d{3}-\\d{2}|\\d{11})$", "example": "529.982.247-25" }
```

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using BrDocs.OpenApi;

var builder = WebApplication.CreateBuilder();
builder.Services.AddOpenApi(options => options.AddBrDocsSchemas());
var app = builder.Build();
app.MapOpenApi(); // GET /openapi/v1.json
```

Covered types: `Cpf`, `Cnpj`, `Cep`, `Pis`, `TituloEleitor`, `Cnh`, `Renavam`, `Placa`,
`TelefoneBr`, `Boleto`, `Arrecadacao`, `ChaveAcesso` and `Cns`. Each pattern accepts the formatted
form (the example) and the digits-only form; it checks the shape only, the check digits are
validated by the BrDocs parsers. Register the `BrDocs.Json` converters as well so the documented
string is what the API actually reads and writes. Targets `net10.0` only.

Not covered: `InscricaoEstadual`, whose JSON converter writes an object with the UF
(`{"uf":"SP","numero":"110.042.490.114"}`), and `PixPayload` (a class, written as the BR Code
string), which keep the generator's default schema.

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
