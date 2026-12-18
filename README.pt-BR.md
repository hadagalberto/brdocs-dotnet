# BrDocs

[![CI](https://github.com/hadagalberto/brdocs-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/hadagalberto/brdocs-dotnet/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/BrDocs.svg)](https://www.nuget.org/packages/BrDocs)
[![Licença: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%2010.0-5127D8.svg)](https://dotnet.microsoft.com/)

Biblioteca .NET para documentos brasileiros e códigos de pagamento. Os objetos de valor oferecem
`IsValid`, `TryParse`, `Parse`, `ToString()` formatado, `ToString("N")` sem formatação e suporte a
`ISpanFormattable`/`ISpanParsable<T>`. A validação é
baseada em `Span`, não aloca, é invariante de cultura, compatível com AOT e trimming, e o pacote
principal não tem dependências em runtime.

English: [README.md](README.md).

## Instalação

Os pacotes estão no NuGet ([`BrDocs`](https://www.nuget.org/packages/BrDocs)):

```bash
dotnet add package BrDocs
```

Adicione da mesma forma os pacotes satélites que usar (por exemplo `dotnet add package BrDocs.Json`):

| Pacote | Conteúdo |
|---|---|
| `BrDocs` | núcleo: documentos, boletos, Pix |
| `BrDocs.DataAnnotations` | `[Cpf]`, `[Cnpj]`, `[Cep]`, ... |
| `BrDocs.FluentValidation` | `MustBeCpf()`, `MustBeCnpj()`, ... |
| `BrDocs.Json` | conversores System.Text.Json |
| `BrDocs.QrCode` | QR Code ISO/IEC 18004 + SVG do Pix |
| `BrDocs.EntityFrameworkCore` | value converters do EF Core + `AddBrDocsConventions()` |
| `BrDocs.OpenApi` | schemas OpenAPI como string (`AddBrDocsSchemas()`, só `net10.0`) |

Alvos: `net8.0` e `net10.0` (`BrDocs.OpenApi`: só `net10.0`).

### Compilar a partir do código-fonte

Para testar mudanças ainda não publicadas, gere os pacotes a partir do código-fonte e consuma-os de
um feed local:

```shell
git clone https://github.com/hadagalberto/brdocs-dotnet.git
cd brdocs-dotnet
dotnet pack src/BrDocs/BrDocs.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.DataAnnotations/BrDocs.DataAnnotations.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.FluentValidation/BrDocs.FluentValidation.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.Json/BrDocs.Json.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.QrCode/BrDocs.QrCode.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.EntityFrameworkCore/BrDocs.EntityFrameworkCore.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.OpenApi/BrDocs.OpenApi.csproj -c Release -o ./artifacts
```

Depois, adicione `./artifacts` como fonte de pacotes só para o seu projeto. Rode isto na pasta do
seu projeto: `dotnet new nugetconfig` cria ali um `nuget.config` (só com o nuget.org), e
`--configfile nuget.config` adiciona o feed local a esse arquivo, sem alterar a configuração do
NuGet do seu usuário:

```shell
dotnet new nugetconfig
dotnet nuget add source /caminho/para/brdocs-dotnet/artifacts --name brdocs-local --configfile nuget.config
dotnet add package BrDocs --version 0.1.0
```

Referencie da mesma forma os outros pacotes, ou referencie os projetos `src/*` diretamente com
`<ProjectReference>`.

## Documentos suportados

| Documento | Tipo | Formato | Dígitos verificadores | `Generate()` |
|---|---|---|---|---|
| CPF | `Cpf` | `529.982.247-25` | mod 11 × 2 | `Generate()` |
| CNPJ numérico | `Cnpj` | `11.222.333/0001-81` | mod 11 × 2 | `Generate()` |
| CNPJ alfanumérico | `Cnpj` | `12.ABC.345/01DE-35` | mod 11 × 2 | `GenerateAlphanumeric()` |
| CEP | `Cep` | `01310-100` | nenhum (estrutural) | `Generate()` |
| PIS/PASEP/NIT | `Pis` | `120.70458.82-4` | mod 11 | `Generate()` |
| Título de Eleitor | `TituloEleitor` | `1234 5678 20 97` | mod 11 × 2 | `Generate()` |
| CNH | `Cnh` | `026503064-61` | mod 11 × 2 [^cnh] | `Generate()` |
| RENAVAM | `Renavam` | `00639884962` | mod 11 | `Generate()` |
| Placa | `Placa` | `ABC-1234` / `ABC1D23` | nenhum (estrutural) | `Generate()`, `GenerateLegacy()` |
| Telefone BR | `TelefoneBr` | `(11) 91234-5678` / `+5511912345678` | nenhum (lista ANATEL) | `Generate()`, `GenerateFixed()` |
| Boleto (FEBRABAN) | `Boleto` | barras 44 dígitos / linha digitável 47 | mod 10 × 3 + mod 11 | `Generate()` |
| Arrecadação / convênio | `Arrecadacao` | barras de 44 dígitos / linha 48 | mod 10 ou 11 (escolhido pelo 3º dígito) para o DV geral e os 4 DVs de campo | `Generate()` |
| Inscrição Estadual | `InscricaoEstadual` | por UF, ex.: `110.042.490.114` (SP) | 27 regras das SEFAZ | — |
| Pix BR Code | `PixPayload` | TLV EMV® QRCPS-MPM | CRC16/CCITT-FALSE | builder |
| Chave de acesso de DF-e (NF-e, NFC-e, CT-e, CT-e OS, MDF-e) | `ChaveAcesso` | `5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615` | mod 11 (ASCII − 48 para CNPJ alfanumérico) | `Generate()` |
| CNS (Cartão Nacional de Saúde) | `Cns` | `898 7654 3210 9870` | definitivo: reconstruído a partir da base; provisório: Σ × 15..1 mod 11 | `Generate()`, `GenerateProvisional()` |

Os parsers de documentos ignoram `.`, `-`, `/` e espaços (além de parênteses e `+` inicial em telefones e da
normalização de caixa em letras). Qualquer outro caractere é rejeitado. Os valores `default`
zerados de `Cep` e `Placa` são estruturalmente válidos. Os demais valores padrão são inválidos.

[^cnh]: A regra dos dígitos verificadores da CNH **não foi verificada contra documentos emitidos**:
    não há publicação da SENATRAN/Detran com os pesos nem base pública de números de CNH. Os
    validadores divergem só quando o primeiro resto é 10 (cerca de 9% dos números); o BrDocs mantém
    por padrão a regra usual do "decremento" e oferece `CnhCheckDigitRule.NoDecrement` (ex.:
    `Cnh.IsValid(valor, CnhCheckDigitRule.NoDecrement)`). Já a regra do Título de Eleitor foi
    confirmada em 493.181 títulos dos dados abertos do TSE — veja [docs/verification.md](docs/verification.md).

## Início rápido: documentos

```csharp
using BrDocs;

bool ok = Cpf.IsValid("529.982.247-25");          // true
bool bad = Cpf.IsValid("111.111.111-11");         // false (sequência reservada)
Cpf cpf = Cpf.Parse("52998224725");
Console.WriteLine(cpf);                           // 529.982.247-25
Console.WriteLine(cpf.ToString("N"));             // 52998224725
Console.WriteLine(cpf.FiscalRegion);              // EsRj
Console.WriteLine(cpf.FiscalRegion.Ufs());        // ES, RJ
Console.WriteLine(Cpf.IsValid(Cpf.Generate().ToString())); // True (Generate cria um CPF válido)
```

`IsValid(ReadOnlySpan<char>)`, `TryParse(ReadOnlySpan<char>, out T)` e `TryFormat(...)` não alocam:
normalizam em buffers `stackalloc`. `Parse` lança `FormatException` com mensagem que mostra o valor
inválido; para identificadores pessoais (CPF, CNH, Título, PIS, RENAVAM, CNS e telefones) o meio do
valor é mascarado (`'529.***.***-26' is not a valid CPF.`), para que logs não coletem dados pessoais
(LGPD). Os diagnósticos do Pix BR Code informam o motivo e a posição. Use
`BrDocsOptions.IncludeValuesInExceptions = true` (ou o switch de AppContext
`BrDocs.IncludeValuesInExceptions`) para remover a máscara e incluir uma prévia curta do BR Code
ao depurar. Todo objeto de valor tem
também um `TypeConverter`, então o binding de `IConfiguration` e property grids aceitam as formas
textuais.

### CNPJ, inclusive o formato alfanumérico

Desde a IN RFB nº 2.229/2024 (emitidos a partir de julho de 2026), a base do CNPJ pode conter letras
A–Z maiúsculas. A base tem 8 caracteres de raiz + 4 de filial; os DVs usam o código de cada caractere
menos 48 (`'A'` → 17), com pesos `5,4,3,2,9,8,7,6,5,4,3,2` e
`6,5,4,3,2,9,8,7,6,5,4,3,2`. Entrada minúscula é normalizada e a pontuação é ignorada.

```csharp
using BrDocs;

bool numeric = Cnpj.IsValid("11.222.333/0001-81");     // true
Cnpj alpha = Cnpj.Parse("12.ABC.345/01DE-35");          // vetor oficial da RFB
Console.WriteLine(alpha.IsAlphanumeric);                // True
Console.WriteLine(alpha.Root);                          // 12ABC345
Console.WriteLine(alpha.Branch);                        // 01DE
Console.WriteLine(alpha.IsHeadOffice);                  // False
Console.WriteLine(Cnpj.IsValid("12abc34501de35"));     // True (minúsculas aceitas)
Console.WriteLine(Cnpj.GenerateAlphanumeric().IsAlphanumeric); // True
```

### CEP, PIS, Título de Eleitor, CNH e RENAVAM

```csharp
using BrDocs;

Console.WriteLine(Cep.Parse("01310-100").Uf);                     // SP
Console.WriteLine(Pis.Parse("120.70458.82-4"));                   // 120.70458.82-4
TituloEleitor titulo = TituloEleitor.Parse("1234 5678 20 97");
Console.WriteLine(titulo.Uf);                                     // DF (código de UF 20)
Console.WriteLine(titulo.UfCode);                                 // 20
Console.WriteLine(Cnh.Parse("026503064-61"));                     // 026503064-61
Console.WriteLine(Renavam.Parse("639884962"));                    // 00639884962 (legado com zeros)
```

### Placas e telefones

```csharp
using BrDocs;

Placa legacy = Placa.Parse("ABC-1234");
Placa mercosul = legacy.ToMercosul();
Console.WriteLine(mercosul);                           // ABC1C34
Console.WriteLine(mercosul.IsMercosul);                // True

TelefoneBr phone = TelefoneBr.Parse("(11) 91234-5678");
Console.WriteLine(phone.Ddd);                          // 11
Console.WriteLine(phone.IsMobile);                     // True
Console.WriteLine(phone.ToE164());                     // +5511912345678

TelefoneBr sac = TelefoneBr.Parse("0800 123 4567");     // números não geográficos também
Console.WriteLine(sac.Kind);                           // NonGeographic
Console.WriteLine(sac.ToE164());                       // +558001234567
Console.WriteLine(TelefoneBr.Parse("0 21 11 91234-5678")); // (11) 91234-5678 (prefixo 0 + operadora removidos)
Console.WriteLine(TelefoneBr.IsValid("11712345678"));  // False (prefixo inválido)
```

### Chave de acesso de DF-e e CNS

`ChaveAcesso` lê a chave de 44 caracteres de NF-e (55), NFC-e (65), CT-e (57), CT-e OS (67) e
MDF-e (58): `cUF AAMM CNPJ/CPF mod serie nNF tpEmis cNF cDV`. O DV é módulo 11 com pesos 2–9 da
direita para a esquerda (MOC 7.00, item 2.2.6.2); conforme a NT Conjunta 2025.001, o CNPJ do
emitente pode ser alfanumérico e cada caractere vale seu código ASCII menos 48. As posições do
emitente também podem conter um CPF precedido de `000`; `TryGetCnpj`/`TryGetCpf` distinguem os
casos. `Cns` valida o Cartão Nacional de Saúde: números definitivos começam com 1 ou 2, e os
provisórios com 7, 8 ou 9.

```csharp
using BrDocs;

ChaveAcesso chave = ChaveAcesso.Parse("52060433009911002506550120000007800267301615"); // exemplo do MOC 7.00
Console.WriteLine(chave);                      // 5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615
Console.WriteLine(chave.Uf);                   // GO
Console.WriteLine(chave.Emissao.Year);         // 2006
Console.WriteLine(chave.Emissao.Month);        // 4
Console.WriteLine(chave.Modelo);               // Nfe
Console.WriteLine(chave.Serie);                // 12
Console.WriteLine(chave.Numero);               // 780
Console.WriteLine(chave.CheckDigit);           // 5

ChaveAcesso mdfe = ChaveAcesso.Parse("3126 0812 ABC3 4501 DE35 5800 2000 0048 2117 3019 2840");
Console.WriteLine(mdfe.Modelo);                // Mdfe
Console.WriteLine(mdfe.IsAlphanumeric);        // True
Console.WriteLine(mdfe.TryGetCnpj(out Cnpj emitente)); // True
Console.WriteLine(emitente);                   // 12.ABC.345/01DE-35

Cns cns = Cns.Parse("898765432109870");
Console.WriteLine(cns);                        // 898 7654 3210 9870
Console.WriteLine(cns.IsProvisional);          // True
Console.WriteLine(Cns.Parse("100 0000 0006 0018").IsDefinitive); // True
Console.WriteLine(Cns.IsValid("898765432109871")); // False
```

### Inscrição Estadual

Uma IE só faz sentido junto com a UF que a emitiu, por isso toda a API recebe um `Uf`. Cada uma das
27 UFs usa seu próprio algoritmo da SEFAZ e a máscara de apresentação do SINTEGRA; `"N"` formata só
os dígitos (mantendo o `P` do produtor rural de São Paulo). O literal `ISENTO` (sem diferenciar
maiúsculas) é aceito por `Parse`/`TryParse` e exposto em `IsIsento`, mas `IsValid` o rejeita, a menos
que se passe `allowIsento: true`.

```csharp
using BrDocs;

Console.WriteLine(InscricaoEstadual.IsValid("110.042.490.114", Uf.SP));  // True
Console.WriteLine(InscricaoEstadual.IsValid("110.042.490.114", Uf.MG));  // False

InscricaoEstadual ie = InscricaoEstadual.Parse("0623079040081", Uf.MG);
Console.WriteLine(ie);                                 // 062.307.904/0081
Console.WriteLine(ie.ToString("N"));                   // 0623079040081
Console.WriteLine(ie.Uf);                              // MG

InscricaoEstadual rural = InscricaoEstadual.Parse("P011004243002", Uf.SP);
Console.WriteLine(rural);                              // P-01100424.3/002

Console.WriteLine(InscricaoEstadual.IsValid("ISENTO", Uf.SP));                     // False
Console.WriteLine(InscricaoEstadual.IsValid("ISENTO", Uf.SP, allowIsento: true));  // True
InscricaoEstadual isento = InscricaoEstadual.Parse("ISENTO", Uf.SP);
Console.WriteLine(isento.IsIsento);                    // True
Console.WriteLine(isento);                             // ISENTO
```

As regras, suas fontes e os limites conhecidos de cada UF estão na documentação XML de
`InscricaoEstadual`. Integrações: `[InscricaoEstadual(UfProperty = nameof(Uf))]` (ou
`[InscricaoEstadual(Uf.SP)]`), `MustBeInscricaoEstadual(x => x.Uf)` (ou `MustBeInscricaoEstadual(Uf.SP)`)
e `InscricaoEstadualJsonConverter`, que grava um objeto com a UF:
`{"uf":"SP","numero":"110.042.490.114"}`.

## Boleto (FEBRABAN)

Analisa um código de barras de 44 dígitos ou uma linha digitável de 47 e converte entre ambos.
Os DVs de campo usam módulo 10; o DV geral usa módulo 11 com `0`, `10` e `11` mapeados para `1`.
Arrecadação/convênio tem sempre código de barras de 44 dígitos (a linha digitável tem 48 e começa
com `8`). O DV geral e os quatro DVs de campo usam módulo 10 quando o terceiro dígito é `6` ou `7`,
e módulo 11 quando é `8` ou `9`; o valor efetivo é exposto quando esse dígito é `6` ou `8`.

```csharp
using BrDocs;

Boleto boleto = Boleto.Parse("10492.00650 61000.100042 00997.263900 9 89810000021403");
Console.WriteLine(boleto.BankCode);        // 104 (Caixa Econômica Federal)
Console.WriteLine(boleto.CurrencyCode);    // 9 (real)
Console.WriteLine(boleto.Amount);          // 214.03
Console.WriteLine(boleto.Barcode);         // 10499898100000214032006561000100040099726390
Console.WriteLine(Boleto.Parse(boleto.Barcode) == boleto); // True

Boleto created = Boleto.Create(104, 9, new DateOnly(2026, 6, 15), 123.45m, new string('1', 25));
Console.WriteLine(Boleto.IsValid(created.LinhaDigitavel)); // True

Arrecadacao conta = Arrecadacao.Parse("83860000005-0 09600019000-9 00080178230-9 00034306271-2");
Console.WriteLine(conta.Segment);          // 3
Console.WriteLine(conta.Value);            // 509.6
Console.WriteLine(conta.IsEffectiveValue); // True

// Validação sem exceção que diz qual campo da linha foi digitado errado.
BoletoError typo = Boleto.Validate("10492.00650 61000.100043 00997.263900 9 89810000021403");
Console.WriteLine(typo.Code);              // FieldCheckDigit
Console.WriteLine(typo.Field);             // 2
```

### A reinicialização do fator de vencimento

O boleto codifica o vencimento em um fator de 4 dígitos contado a partir de 1997-10-07. O fator
`9999` é **2025-02-21**; no dia seguinte o ciclo reinicia em `1000` (**2025-02-22**), portanto um
fator sozinho é ambíguo. `Boleto.Encode(DateOnly)` escreve o fator e
`Boleto.Decode(factor, reference)` escolhe o ciclo mais próximo da data de referência dentro da
janela `[-3000, +5500]` dias. `0000` significa "sem vencimento". `Boleto.DueDate` usa hoje como
referência; `GetDueDate(reference)` resolve contra uma data explícita e
`Generate(seed, reference)`/`Generate(rng, reference)` tornam o vencimento gerado determinístico.

```csharp
using BrDocs;

Console.WriteLine(Boleto.Decode(9999, new DateOnly(2025, 2, 21)).ToString("O")); // 2025-02-21
Console.WriteLine(Boleto.Decode(1000, new DateOnly(2025, 2, 22)).ToString("O")); // 2025-02-22
Console.WriteLine(Boleto.Decode(1001, new DateOnly(2025, 2, 23)).ToString("O")); // 2025-02-23
Console.WriteLine(Boleto.Encode(new DateOnly(2025, 2, 21)));       // 9999
Console.WriteLine(Boleto.Encode(new DateOnly(2025, 2, 22)));       // 1000
```

## Pix BR Code

Pix estático leva a chave do recebedor. Pix dinâmico leva um nome DNS qualificado e o caminho da
cobrança. O valor e o txid vêm da resposta da URL. Caso um BR Code dinâmico contenha esses campos,
o parser preserva o texto original e disponibiliza os valores brutos em `Fields`. A propriedade
`Amount` retorna `null` e `Txid` retorna `***`. O campo 26 contém um template aninhado da conta
do recebedor, o 62 contém dados adicionais e o 63
é o CRC-16/CCITT-FALSE calculado sobre todo o payload, incluindo `6304`. Nome e cidade do
recebedor aceitam ASCII imprimível (formato EMV "ans"), e os templates 50–99 dentro do campo 62
(como o bloco de versão `br.gov.bcb.brcode` que alguns apps de banco adicionam) são lidos como
templates aninhados; `WithAdditionalDataTemplate` os gera.

```csharp
using BrDocs;

PixPayload payload = PixPayload
    .CreateStatic("123e4567-e12b-12d1-a456-426655440000", "Fulano de Tal", "BRASILIA")
    .WithAmount(100.50m)
    .WithTxid("PEDIDO123")
    .Build();

string brCode = payload.ToString();
Console.WriteLine(PixPayload.IsValid(brCode));            // True
PixPayload parsed = PixPayload.Parse(brCode);
Console.WriteLine(parsed.Key);                            // 123e4567-e12b-12d1-a456-426655440000
Console.WriteLine(parsed.Amount);                         // 100.50
Console.WriteLine(parsed.Crc);                            // 1A72
Console.WriteLine(parsed.IsStatic);                       // True

// O exemplo oficial do BCB também analisa e valida.
PixPayload official = PixPayload.Parse(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D");
Console.WriteLine(official.Crc);                          // 1D3D

// TryParse/Validate dizem por que um payload é inválido (código, posição, mensagem).
PixParseError pixError = PixPayload.Validate(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3E");
Console.WriteLine(pixError.Code);                         // CrcMismatch
```

```csharp
using BrDocs;

PixPayload dynamic = PixPayload
    .CreateDynamic("pix.example.com/8b3da2f39a4140d1a91abd93113bd441", "Fulano de Tal", "BRASILIA")
    .SingleUse()
    .Build();
Console.WriteLine(dynamic.IsDynamic);   // True
Console.WriteLine(dynamic.IsSingleUse); // True
Console.WriteLine(PixPayload.IsValid(dynamic.ToString())); // True

// Nome/cidade longos ou fora do ASCII lançam exceção por padrão; Truncate limpa e corta.
PixPayload longCity = PixPayload
    .CreateStatic("fulano@example.com", "Fulano de Tal", "SÃO JOSÉ DOS CAMPOS", PixTextPolicy.Truncate)
    .Build();
Console.WriteLine(longCity.City);       // SAO JOSE DOS CA
```

Chaves Pix são detectadas como CPF, CNPJ (inclusive alfanumérico), e-mail, telefone `+55` ou EVP
(UUID v4). Os dois exemplos de EVP publicados pelo Banco Central no manual do BR Code e na
documentação do DICT também são aceitos.

```csharp
using BrDocs;

Console.WriteLine(PixKey.Detect("123e4567-e12b-12d1-a456-426655440000")); // Evp
Console.WriteLine(PixKey.Detect("12ABC34501DE35"));                      // Cnpj
Console.WriteLine(PixKey.IsValid("+5511912345678"));                     // True
Console.WriteLine(PixKey.IsValid("garbage key"));                        // False
```

Uma string de 11 dígitos que não é um CPF válido é ambígua com um celular local e é rejeitada por
`Normalize`/`CreateStatic` (como `Detect` já faz); deixe a intenção de telefone explícita com
`+55`, formatação local ou prefixo de país.

### Geração de QR Code

O pacote principal não tem dependência de QR. `BrDocs.QrCode` é um codificador ISO/IEC 18004
completo (modos byte e alfanumérico, versões 1–40, ECC L/M/Q/H, oito máscaras, saída SVG e PNG).
A saída PNG tem limite de 8192 pixels por lado.

```csharp
using BrDocs;
using BrDocs.QrCode;

PixPayload pix = PixPayload.Parse(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D");
string svg = pix.ToQrSvg();                 // documento SVG completo
QrCode qr = QrCode.Encode("https://example.com");
byte[] png = qr.ToPng();                    // bytes PNG
Console.WriteLine(svg.StartsWith("<svg", StringComparison.Ordinal)); // True
Console.WriteLine(png.Length > 0);          // True
```

## Integrações

### DataAnnotations

Atributos com mensagens em pt-BR e recursos sobrescrevíveis. Todos aceitam `null` como válido e
texto vazio como inválido; `[Cnpj(AllowAlphanumeric = true)]` habilita o novo formato e
`[TelefoneBr(MobileOnly = true)]` rejeita fixos.

```csharp
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using BrDocs.DataAnnotations;

public sealed class Customer
{
    [Cpf]
    public string? Cpf { get; set; }

    [Cnpj(AllowAlphanumeric = true)]
    public string? Cnpj { get; set; }

    [TelefoneBr(MobileOnly = true)]
    public string? Phone { get; set; }
}

var customer = new Customer
{
    Cpf = "111.444.777-35",
    Cnpj = "12.ABC.345/01DE-35",
    Phone = "(11) 91234-5678",
};
var results = new List<ValidationResult>();
bool valid = Validator.TryValidateObject(customer, new ValidationContext(customer), results, true);
Console.WriteLine(valid); // True
```

Atributos disponíveis: `[Cpf]`, `[Cnpj]`, `[CpfOrCnpj]`, `[Cep]`, `[Pis]`, `[TituloEleitor]`,
`[Cnh]`, `[Renavam]`, `[Placa]`, `[TelefoneBr]`, `[PixKey]`, `[LinhaDigitavel]`, `[ChaveAcesso]`,
`[Cns]` e `[InscricaoEstadual]`. A UF de `[InscricaoEstadual]` é fixa (`[InscricaoEstadual(Uf.SP)]`) ou lida de
outra propriedade (`[InscricaoEstadual(UfProperty = nameof(Uf))]`, um `Uf` ou uma string `"SP"`); a
propriedade é encontrada por reflexão, então o setter de `UfProperty` é marcado com
`[RequiresUnreferencedCode]`, como o `[Compare]`.

### FluentValidation

```csharp
using BrDocs.FluentValidation;
using FluentValidation;

public sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(x => x.Cpf).MustBeCpf();
        RuleFor(x => x.Cnpj).MustBeCnpj(allowAlphanumeric: true);
        RuleFor(x => x.Phone).MustBeTelefoneBr(mobileOnly: true);
    }
}

bool valid = new CustomerValidator().Validate(customer).IsValid; // customer acima
Console.WriteLine(valid); // True
```

Outras extensões: `MustBeCpfOrCnpj`, `MustBeCep`, `MustBePis`, `MustBeTituloEleitor`, `MustBeCnh`,
`MustBeRenavam`, `MustBePlaca`, `MustBePixKey`, `MustBeLinhaDigitavel`, `MustBeChaveAcesso`,
`MustBeCns` e `MustBeInscricaoEstadual` (com `Uf` fixo, ou um seletor que retorna `Uf?` ou a sigla da UF).

### System.Text.Json

Conversores formatam na serialização e aceitam os dois estilos na desserialização. Valores inválidos
geram `JsonException`. Contextos source-generated funcionam com `[JsonConverter(typeof(...))]`.

```csharp
using System.Text.Json;
using BrDocs;
using BrDocs.Json;

JsonSerializerOptions options = new JsonSerializerOptions().AddBrDocsConverters();
Cpf cpf = Cpf.Parse("111.444.777-35");
string json = JsonSerializer.Serialize(cpf, options);                  // "111.444.777-35"
Cpf back = JsonSerializer.Deserialize<Cpf>(json, options)!;            // mesmo valor
JsonSerializerOptions digits = new JsonSerializerOptions()
    .AddBrDocsConverters(BrDocsJsonOptions.DigitsOnly);
string digitsJson = JsonSerializer.Serialize(cpf, digits);             // "11144477735"
Console.WriteLine(back == cpf); // True
```

Existem conversores para todos os value objects, `Boleto`, `Arrecadacao` e `PixPayload`.

### Entity Framework Core

`AddBrDocsConventions()` mapeia toda propriedade `Cpf`, `Cnpj`, `Cep`, `Pis`, `TituloEleitor`, `Cnh`,
`Renavam`, `Placa`, `TelefoneBr`, `Boleto`, `Arrecadacao`, `ChaveAcesso` e `Cns` — inclusive as
anuláveis — para uma coluna de texto não Unicode com a forma só com dígitos (`ToString("N")`; boletos
e códigos de arrecadação guardam o código de barras de 44 dígitos) e um tamanho máximo por
documento. As classes `ValueConverter<T, string>` (`CpfValueConverter`, ...) são públicas para uso
com `HasConversion<T>()`. `InscricaoEstadual` não é mapeada, porque uma única coluna não guarda a
UF. EF Core 8 no `net8.0`, EF Core 10 no `net10.0`; ao contrário do restante do BrDocs, este pacote
não é compatível com trimming/AOT, porque o EF Core não é.

```csharp
using BrDocs;
using BrDocs.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class Supplier
{
    public int Id { get; set; }
    public Cnpj Cnpj { get; set; }          // coluna: "12ABC34501DE35"
    public TelefoneBr? Phone { get; set; }  // coluna: NULL ou "11912345678"
}

public sealed class SuppliersContext : DbContext
{
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.AddBrDocsConventions();
}

var cnpjConverter = new CnpjValueConverter();
Console.WriteLine(cnpjConverter.ConvertToProvider(Cnpj.Parse("12.ABC.345/01DE-35"))); // 12ABC34501DE35
Console.WriteLine(cnpjConverter.ConvertFromProvider("12ABC34501DE35"));               // 12.ABC.345/01DE-35
```

### OpenAPI (.NET 10)

O gerador OpenAPI do ASP.NET Core inspeciona as structs por reflexão; sem ajuda, um `Cpf` é
documentado como `{"type": "object", "properties": {"fiscalRegion": ...}}` (e como um `{}` sem tipo
quando os conversores JSON estão registrados). Com `builder.Services.AddOpenApi(options => options.AddBrDocsSchemas())`
do `BrDocs.OpenApi`, os tipos de documento cobertos são descritos como as strings que seus
conversores leem e escrevem:
`{"type": "string", "pattern": "^(\\d{3}\\.\\d{3}\\.\\d{3}-\\d{2}|\\d{11})$", "example": "529.982.247-25"}`.
O padrão aceita a forma formatada e a só com dígitos; os dígitos verificadores continuam sendo
validados pelos parsers. Veja [src/BrDocs.OpenApi/README.md](src/BrDocs.OpenApi/README.md) e a API de exemplo.

## Performance

`benchmarks/BrDocs.Benchmarks` contém classes BenchmarkDotNet com `[MemoryDiagnoser]` para
validação, parsing e formatação. Os testes de alocação registram `0 B` em `IsValid`, `TryParse`
e `TryFormat` com spans nas structs de documento e em `PixPayload.IsValid`.
`PixPayload.TryParse` aloca a árvore de campos tipados.

```shell
dotnet run -c Release --project benchmarks/BrDocs.Benchmarks -- --filter "*"
```

## API de exemplo

`samples/BrDocs.Samples.Api` é uma minimal API que usa DataAnnotations, FluentValidation,
conversores JSON e geração de QR do Pix; no `net10.0` ela também publica o documento OpenAPI em
`GET /openapi/v1.json` (com o `BrDocs.OpenApi`). Execute com

```shell
dotnet run --project samples/BrDocs.Samples.Api -f net10.0
```

## Contribuindo

Veja [CONTRIBUTING.md](CONTRIBUTING.md). Changelog: [CHANGELOG.md](CHANGELOG.md).
Especificação: [SPEC.md](SPEC.md). Auditoria: [SPEC-AUDIT.md](SPEC-AUDIT.md).

## Licença

MIT — Copyright (c) Hadagalberto Junior. Veja [LICENSE](LICENSE).
