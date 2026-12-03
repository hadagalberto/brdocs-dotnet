using FluentValidation;
using FluentValidation.Results;
using Xunit;

namespace BrDocs.FluentValidation.Tests;

// Vectors: SINTEGRA worked examples (cad_SP.html 110.042.490.114, cad_MG.html 062.307.904/0081),
// the same ones used by the core InscricaoEstadualTests.
[Collection(FluentValidationTestGroup.Name)]
public sealed class InscricaoEstadualRuleTests
{
    private const string SpValid = "110.042.490.114";
    private const string SpInvalid = "110.042.490.115";
    private const string MgValid = "062.307.904/0081";

    public sealed class Empresa
    {
        public Uf? Uf { get; set; }

        public string? UfSigla { get; set; }

        public string? Ie { get; set; }
    }

    private static ValidationResult Validate(Empresa model, Action<InlineValidator<Empresa>> configure)
    {
        var validator = new InlineValidator<Empresa>();
        configure(validator);
        return validator.Validate(model);
    }

    [Theory]
    [InlineData(SpValid, true)]
    [InlineData("110042490114", true)]
    [InlineData(SpInvalid, false)]
    [InlineData(MgValid, false)]
    [InlineData("ISENTO", false)]
    [InlineData("", false)]
    [InlineData(null, true)]
    public void Fixed_Uf(string? ie, bool expected)
    {
        ValidationResult result = Validate(new Empresa { Ie = ie }, v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual(Uf.SP));
        Assert.Equal(expected, result.IsValid);
        if (!expected)
        {
            ValidationFailure failure = Assert.Single(result.Errors);
            Assert.Equal("Ie deve conter uma Inscrição Estadual válida para a UF informada.", failure.ErrorMessage);
        }
    }

    [Fact]
    public void Fixed_Uf_Can_Allow_Isento()
    {
        Assert.True(Validate(new Empresa { Ie = " isento " }, v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual(Uf.SP, allowIsento: true)).IsValid);
        Assert.False(Validate(new Empresa { Ie = SpInvalid }, v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual(Uf.SP, allowIsento: true)).IsValid);
    }

    [Fact]
    public void Fixed_Uf_Must_Be_Defined()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Validate(new Empresa(), v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual((Uf)0)));
    }

    [Theory]
    [InlineData(Uf.SP, SpValid, true)]
    [InlineData(Uf.MG, MgValid, true)]
    [InlineData(Uf.MG, SpValid, false)]
    [InlineData(null, SpValid, false)]       // no UF: the IE cannot be checked
    [InlineData(null, null, true)]
    [InlineData((Uf)0, SpValid, false)]      // undefined Uf value
    public void Uf_Selector(Uf? uf, string? ie, bool expected)
    {
        ValidationResult result = Validate(new Empresa { Uf = uf, Ie = ie }, v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual(x => x.Uf));
        Assert.Equal(expected, result.IsValid);
    }

    [Theory]
    [InlineData("SP", SpValid, true)]
    [InlineData("mg", MgValid, true)]
    [InlineData("MG", SpValid, false)]
    [InlineData("XX", SpValid, false)]
    [InlineData(null, SpValid, false)]
    [InlineData("SP", "ISENTO", true)]       // allowIsento: true below
    public void Uf_Abbreviation_Selector(string? sigla, string? ie, bool expected)
    {
        ValidationResult result = Validate(
            new Empresa { UfSigla = sigla, Ie = ie },
            v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual(x => x.UfSigla, allowIsento: true));
        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void Null_Arguments_Throw()
    {
        IRuleBuilder<Empresa, string?> builder = null!;
        Assert.Throws<ArgumentNullException>(() => builder.MustBeInscricaoEstadual(Uf.SP));
        Assert.Throws<ArgumentNullException>(() =>
            Validate(new Empresa(), v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual((Func<Empresa, Uf?>)null!)));
        Assert.Throws<ArgumentNullException>(() =>
            Validate(new Empresa(), v => v.RuleFor(x => x.Ie).MustBeInscricaoEstadual((Func<Empresa, string?>)null!)));
    }
}
