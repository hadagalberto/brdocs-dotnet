using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using BrDocs;
using BrDocs.DataAnnotations;
using BrDocs.FluentValidation;
using BrDocs.Json;
using BrDocs.QrCode;
using FluentValidation;

// P3-10: exercises every package under Native AOT. Each check prints "ok <name>" or throws, so a
// missing trimmed member or a broken code path fails the process with a non-zero exit code.
int failures = 0;

Check("cpf", Cpf.Parse("529.982.247-25").ToString("N") == "52998224725");
Check("cnpj", Cnpj.Parse("12.ABC.345/01DE-35").IsAlphanumeric);

// Official BCB example payload (Manual de Padrões para Iniciação do Pix, static QR example).
PixPayload pix = PixPayload.Parse(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D");
Check("pix", pix.Crc == "1D3D");
Check("qr-svg", pix.ToQrSvg().StartsWith("<svg", StringComparison.Ordinal));

Customer customer = new() { Cpf = Cpf.Parse("52998224725"), Cep = Cep.Parse("01310100") };
string json = JsonSerializer.Serialize(customer, SmokeJsonContext.Default.Customer);
Check("json-write", json == "{\"Cpf\":\"529.982.247-25\",\"Cep\":\"01310-100\"}");
Customer? roundTrip = JsonSerializer.Deserialize(json, SmokeJsonContext.Default.Customer);
Check("json-read", roundTrip is not null && roundTrip.Cpf == customer.Cpf && roundTrip.Cep == customer.Cep);

// DataAnnotations: validate a value against the attribute through the trim-safe overloads
// (Validator.TryValidateObject itself is annotated RequiresUnreferencedCode by the BCL).
List<ValidationResult> results = new();
ValidationContext context = new(new object(), "Cpf", null, null) { MemberName = "Cpf" };
Check("data-annotations-valid", Validator.TryValidateValue("529.982.247-25", context, results, new[] { new CpfAttribute() }));
Check("data-annotations-invalid", !Validator.TryValidateValue("529.982.247-26", context, results, new[] { new CpfAttribute() }) && results.Count == 1);

SignupValidator validator = new();
Check("fluent-validation", validator.Validate(new Signup { Cpf = "529.982.247-25" }).IsValid
    && !validator.Validate(new Signup { Cpf = "529.982.247-26" }).IsValid);

return failures == 0 ? 0 : 1;

void Check(string name, bool condition)
{
    Console.WriteLine((condition ? "ok " : "FAIL ") + name);
    if (!condition)
    {
        failures++;
    }
}

internal sealed class Customer
{
    public Cpf Cpf { get; set; }

    public Cep Cep { get; set; }
}

internal sealed class Signup
{
    public string? Cpf { get; set; }
}

internal sealed class SignupValidator : AbstractValidator<Signup>
{
    public SignupValidator() => RuleFor(signup => signup.Cpf).MustBeCpf();
}

[JsonSourceGenerationOptions(Converters = new[] { typeof(CpfJsonConverter), typeof(CepJsonConverter) })]
[JsonSerializable(typeof(Customer))]
internal sealed partial class SmokeJsonContext : JsonSerializerContext
{
}
