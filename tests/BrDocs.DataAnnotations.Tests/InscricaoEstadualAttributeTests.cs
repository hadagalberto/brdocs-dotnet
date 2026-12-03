using System.ComponentModel.DataAnnotations;
using BrDocs.DataAnnotations;
using Xunit;

namespace BrDocs.DataAnnotations.Tests;

// Vectors: SINTEGRA worked examples (cad_SP.html 110.042.490.114, cad_MG.html 062.307.904/0081),
// the same ones used by the core InscricaoEstadualTests.
[Collection(DataAnnotationsTestGroup.Name)]
public sealed class InscricaoEstadualAttributeTests
{
    private const string SpValid = "110.042.490.114";
    private const string SpInvalid = "110.042.490.115";
    private const string MgValid = "062.307.904/0081";

    private sealed class StringUfModel
    {
        public string? Uf { get; set; }

        [InscricaoEstadual(UfProperty = nameof(Uf))]
        public string? Ie { get; set; }
    }

    private sealed class EnumUfModel
    {
        public Uf Uf { get; set; }

        [InscricaoEstadual(UfProperty = nameof(Uf), AllowIsento = true)]
        public string? Ie { get; set; }
    }

    private sealed class NullableUfModel
    {
        public Uf? Estado { get; set; }

        [InscricaoEstadual(UfProperty = nameof(Estado))]
        public InscricaoEstadual? Ie { get; set; }
    }

    private sealed class FixedUfModel
    {
        [InscricaoEstadual(Uf.SP)]
        public string? Ie { get; set; }
    }

    private sealed class MissingPropertyModel
    {
        [InscricaoEstadual(UfProperty = "Nope")]
        public string? Ie { get; set; }
    }

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData("SP", SpValid, true)]
    [InlineData("sp", "110042490114", true)]
    [InlineData(" SP ", SpValid, true)]
    [InlineData("SP", SpInvalid, false)]
    [InlineData("MG", SpValid, false)]       // valid in SP, not in MG
    [InlineData("MG", MgValid, true)]
    [InlineData("XX", SpValid, false)]       // unknown UF
    [InlineData(null, SpValid, false)]       // no UF: the IE cannot be checked
    [InlineData(null, null, true)]           // null IE is valid; presence is [Required]'s job
    [InlineData("SP", "ISENTO", false)]      // AllowIsento defaults to false
    [InlineData("SP", "", false)]
    public void Reads_The_Uf_From_A_String_Property(string? uf, string? ie, bool expected)
    {
        List<ValidationResult> results = Validate(new StringUfModel { Uf = uf, Ie = ie });
        Assert.Equal(expected, results.Count == 0);
        if (!expected)
        {
            ValidationResult result = Assert.Single(results);
            Assert.Equal("O campo Ie deve conter uma Inscrição Estadual válida para a UF informada.", result.ErrorMessage);
            Assert.Equal("Ie", Assert.Single(result.MemberNames));
        }
    }

    [Theory]
    [InlineData(Uf.SP, SpValid, true)]
    [InlineData(Uf.MG, MgValid, true)]
    [InlineData(Uf.MG, SpValid, false)]
    [InlineData(Uf.SP, "isento", true)]      // AllowIsento = true on this model
    [InlineData((Uf)0, SpValid, false)]      // undefined Uf value
    public void Reads_The_Uf_From_An_Enum_Property(Uf uf, string ie, bool expected)
    {
        Assert.Equal(expected, Validate(new EnumUfModel { Uf = uf, Ie = ie }).Count == 0);
    }

    [Fact]
    public void Validates_A_Value_Object_Against_A_Nullable_Uf_Property()
    {
        InscricaoEstadual sp = InscricaoEstadual.Parse(SpValid, Uf.SP);
        Assert.Empty(Validate(new NullableUfModel { Estado = Uf.SP, Ie = sp }));
        Assert.Single(Validate(new NullableUfModel { Estado = Uf.MG, Ie = sp }));
        Assert.Single(Validate(new NullableUfModel { Estado = null, Ie = sp }));
        Assert.Empty(Validate(new NullableUfModel { Estado = null, Ie = null }));
        // ISENTO parsed by the core type is still refused when AllowIsento is false.
        Assert.Single(Validate(new NullableUfModel { Estado = Uf.SP, Ie = InscricaoEstadual.Parse("ISENTO", Uf.SP) }));
    }

    [Fact]
    public void Fixed_Uf_Works_With_And_Without_A_Context()
    {
        Assert.Empty(Validate(new FixedUfModel { Ie = SpValid }));
        Assert.Single(Validate(new FixedUfModel { Ie = MgValid }));

        var attribute = new InscricaoEstadualAttribute(Uf.SP);
        Assert.Equal(Uf.SP, attribute.Uf);
        Assert.False(attribute.RequiresValidationContext);
        Assert.True(attribute.IsValid(SpValid));
        Assert.True(attribute.IsValid(null));
        Assert.False(attribute.IsValid(SpInvalid));
        Assert.False(attribute.IsValid("ISENTO"));
        Assert.True(new InscricaoEstadualAttribute(Uf.SP) { AllowIsento = true }.IsValid("ISENTO"));
        Assert.True(attribute.IsValid(InscricaoEstadual.Parse(SpValid, Uf.SP)));
    }

    [Fact]
    public void UfProperty_Without_A_Context_Throws()
    {
        var attribute = new InscricaoEstadualAttribute { UfProperty = "Uf" };
        Assert.True(attribute.RequiresValidationContext);
        Assert.Throws<InvalidOperationException>(() => attribute.IsValid(SpValid));
        // Null short-circuits before the UF is needed.
        Assert.True(attribute.IsValid(null));
    }

    [Fact]
    public void A_Missing_Uf_Property_Is_A_Configuration_Error()
    {
        Assert.Throws<InvalidOperationException>(() => Validate(new MissingPropertyModel { Ie = SpValid }));
    }

    [Fact]
    public void An_Attribute_Without_Uf_Nor_UfProperty_Is_A_Configuration_Error()
    {
        var attribute = new InscricaoEstadualAttribute();
        var model = new FixedUfModel { Ie = SpValid };
        Assert.Throws<InvalidOperationException>(() => attribute.GetValidationResult(SpValid, new ValidationContext(model)));
        Assert.Throws<InvalidOperationException>(() => attribute.IsValid(SpValid));
    }

    [Fact]
    public void Undefined_Fixed_Uf_Is_Rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new InscricaoEstadualAttribute((Uf)0));
    }

    [Fact]
    public void Message_Can_Be_Overridden()
    {
        string key = nameof(ValidationMessages.InscricaoEstadualInvalid);
        try
        {
            ValidationMessages.SetMessage(key, "IE inválida em {0}.");
            Assert.Equal("IE inválida em Ie.", Assert.Single(Validate(new StringUfModel { Uf = "SP", Ie = SpInvalid })).ErrorMessage);
            var attribute = new InscricaoEstadualAttribute(Uf.SP) { ErrorMessage = "Mensagem local" };
            Assert.Equal("Mensagem local", attribute.FormatErrorMessage("Ie"));
        }
        finally
        {
            ValidationMessages.SetMessage(key, null);
        }
        Assert.Equal("O campo Ie deve conter uma Inscrição Estadual válida para a UF informada.", ValidationMessages.InscricaoEstadualInvalid.Replace("{0}", "Ie", StringComparison.Ordinal));
    }
}
