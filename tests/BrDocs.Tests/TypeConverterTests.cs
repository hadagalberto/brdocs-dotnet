using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// P2-8: every value object carries a <see cref="TypeConverter"/>, so configuration binding and
/// <see cref="TypeDescriptor"/> consumers handle it as text. Inputs are the conventional sample
/// numbers used throughout this suite; expected formatted strings are written by hand.
/// </summary>
public sealed class TypeConverterTests
{
    private sealed class Settings
    {
        public Cpf Cpf { get; set; }

        public Cnpj? Cnpj { get; set; }

        public Cep? Cep { get; set; }
    }

    [Fact]
    public void Configuration_Binds_Cpf()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cpf"] = "529.982.247-25",
                ["Cnpj"] = "12ABC34501DE35",
            })
            .Build();

        Settings settings = configuration.Get<Settings>()!;

        Assert.Equal(Cpf.Parse("52998224725"), settings.Cpf);
        Assert.Equal("529.982.247-25", settings.Cpf.ToString());
        Assert.Equal("12.ABC.345/01DE-35", settings.Cnpj?.ToString());
        Assert.Null(settings.Cep);
    }

    [Fact]
    public void Configuration_Rejects_An_Invalid_Cpf()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Cpf"] = "529.982.247-26" })
            .Build();

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => configuration.Get<Settings>());
        Assert.IsType<FormatException>(ex.InnerException);
    }

    // (type, input, expected ToString()) — the expected column is the documented mask, by hand.
    public static TheoryData<Type, string, string> Samples => new()
    {
        { typeof(Cpf), "52998224725", "529.982.247-25" },
        { typeof(Cnpj), "11222333000181", "11.222.333/0001-81" },
        { typeof(Cep), "01310100", "01310-100" },
        { typeof(Placa), "abc1d23", "ABC1D23" },
        { typeof(Boleto), "10499898100000214032006561000100040099726390", "10492.00650 61000.100042 00997.263900 9 89810000021403" },
        { typeof(Arrecadacao), "83860000005096000190000008017823000034306271", "83860000005-0 09600019000-9 00080178230-9 00034306271-2" },
    };

    [Theory]
    [MemberData(nameof(Samples))]
    public void TypeDescriptor_Converts_From_And_To_Text(Type type, string input, string expected)
    {
        TypeConverter converter = TypeDescriptor.GetConverter(type);

        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.True(converter.CanConvertTo(typeof(string)));
        object value = converter.ConvertFromInvariantString(input)!;
        Assert.IsType(type, value);
        Assert.Equal(expected, converter.ConvertToInvariantString(value));
    }

    [Fact]
    public void Every_Parsable_Value_Object_Has_The_Converter()
    {
        Type[] parsable = typeof(Cpf).Assembly.GetExportedTypes()
            .Where(t => t.IsValueType && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ISpanParsable<>)))
            .ToArray();

        Assert.Equal(13, parsable.Length);
        foreach (Type type in parsable)
        {
            Type expected = typeof(DocumentTypeConverter<>).MakeGenericType(type);
            Assert.IsType(expected, TypeDescriptor.GetConverter(type));
        }
    }

    [Fact]
    public void Nullable_Properties_Use_The_Converter_Too()
    {
        TypeConverter converter = TypeDescriptor.GetConverter(typeof(Cep?));
        Assert.Equal(Cep.Parse("01310-100"), converter.ConvertFrom(null, CultureInfo.InvariantCulture, "01310100"));
        Assert.Null(converter.ConvertFrom(null, CultureInfo.InvariantCulture, string.Empty));
    }

    [Fact]
    public void Invalid_Text_Throws_FormatException()
        => Assert.Throws<FormatException>(() => TypeDescriptor.GetConverter(typeof(Cpf)).ConvertFromInvariantString("123"));
}
