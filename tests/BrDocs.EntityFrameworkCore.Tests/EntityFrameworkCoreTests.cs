using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Xunit;

namespace BrDocs.EntityFrameworkCore.Tests;

/// <summary>
/// Saves entities through EF Core + SQLite (an in-memory database kept alive by an open
/// connection), reloads them in a fresh <see cref="DbContext"/> and reads the raw columns back with
/// <see cref="SqliteCommand"/>. The expected column text is the sample written by hand without its
/// punctuation, never computed with the library's own formatting.
/// </summary>
public sealed class EntityFrameworkCoreTests : IDisposable
{
    // Sample documents used throughout the BrDocs test suite and READMEs.
    private const string CpfText = "529.982.247-25";
    private const string CnpjText = "12.ABC.345/01DE-35";
    private const string NumericCnpjText = "11.222.333/0001-81";
    private const string CepText = "01310-100";
    private const string MobileText = "(11) 91234-5678";
    private const string FixedLineText = "(11) 3123-4567";
    private const string PisText = "120.70458.82-4";
    private const string TituloText = "1234 5678 20 97";
    private const string CnhText = "026503064-61";
    private const string RenavamText = "639884962";
    private const string PlacaText = "ABC-1234";
    private const string MercosulText = "ABC1D23";
    private const string LinhaDigitavelText = "10492.00650 61000.100042 00997.263900 9 89810000021403";
    private const string ArrecadacaoLinhaText = "83860000005-0 09600019000-9 00080178230-9 00034306271-2";
    private const string ChaveText = "5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615";
    private const string AlphanumericChaveText = "3126 0812 ABC3 4501 DE35 5800 2000 0048 2117 3019 2840";
    private const string CnsText = "898 7654 3210 9870";

    private readonly SqliteConnection _connection;

    public EntityFrameworkCoreTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using DocumentsContext context = new(_connection);
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void Every_Type_Round_Trips_Through_A_Fresh_Context()
    {
        Person saved = SamplePerson();
        Save(saved);

        using DocumentsContext context = new(_connection);
        Person loaded = context.People.Single();

        Assert.Equal(Cpf.Parse(CpfText), loaded.Cpf);
        Assert.Equal(Cnpj.Parse(CnpjText), loaded.Cnpj);
        Assert.True(loaded.Cnpj.IsAlphanumeric);
        Assert.Equal(Cep.Parse(CepText), loaded.Cep);
        Assert.Equal(TelefoneBr.Parse(MobileText), loaded.Telefone);
        Assert.Equal(Pis.Parse(PisText), loaded.Pis);
        Assert.Equal(TituloEleitor.Parse(TituloText), loaded.TituloEleitor);
        Assert.Equal(Cnh.Parse(CnhText), loaded.Cnh);
        Assert.Equal(Renavam.Parse(RenavamText), loaded.Renavam);
        Assert.Equal(Placa.Parse(PlacaText), loaded.Placa);
        Assert.False(loaded.Placa.IsMercosul);
        Assert.Equal(Boleto.Parse(LinhaDigitavelText), loaded.Boleto);
        Assert.Equal(Arrecadacao.Parse(ArrecadacaoLinhaText), loaded.Arrecadacao);
        Assert.Equal(ChaveAcesso.Parse(AlphanumericChaveText), loaded.ChaveAcesso);
        Assert.Equal(Cns.Parse(CnsText), loaded.Cns);
        Assert.Equal(saved, loaded);
    }

    [Fact]
    public void Columns_Hold_The_Digits_Only_Text()
    {
        Save(SamplePerson());

        Dictionary<string, object> row = ReadRow("People");

        Assert.Equal("52998224725", row["Cpf"]);
        Assert.Equal("12ABC34501DE35", row["Cnpj"]);
        Assert.Equal("01310100", row["Cep"]);
        Assert.Equal("11912345678", row["Telefone"]);
        Assert.Equal("12070458824", row["Pis"]);
        Assert.Equal("123456782097", row["TituloEleitor"]);
        Assert.Equal("02650306461", row["Cnh"]);
        Assert.Equal("00639884962", row["Renavam"]); // legacy 9-digit RENAVAM, zero-padded
        Assert.Equal("ABC1234", row["Placa"]);
        // Boleto and arrecadação are stored as the 44-digit código de barras, not the linha.
        Assert.Equal("10499898100000214032006561000100040099726390", row["Boleto"]);
        Assert.Equal("83860000005096000190000008017823000034306271", row["Arrecadacao"]);
        Assert.Equal("31260812ABC34501DE35580020000048211730192840", row["ChaveAcesso"]);
        Assert.Equal("898765432109870", row["Cns"]);
    }

    [Fact]
    public void Nullable_Properties_Store_Null_And_Values()
    {
        Save(new OptionalDocuments { Id = 1 });
        Save(new OptionalDocuments
        {
            Id = 2,
            Cpf = Cpf.Parse(CpfText),
            Cnpj = Cnpj.Parse(NumericCnpjText),
            Cep = Cep.Parse(CepText),
            Telefone = TelefoneBr.Parse(FixedLineText),
            Pis = Pis.Parse(PisText),
            TituloEleitor = TituloEleitor.Parse(TituloText),
            Cnh = Cnh.Parse(CnhText),
            Renavam = Renavam.Parse(RenavamText),
            Placa = Placa.Parse(MercosulText),
            Boleto = Boleto.Parse(LinhaDigitavelText),
            Arrecadacao = Arrecadacao.Parse(ArrecadacaoLinhaText),
            ChaveAcesso = ChaveAcesso.Parse(ChaveText),
            Cns = Cns.Parse(CnsText),
        });

        using (DocumentsContext context = new(_connection))
        {
            OptionalDocuments empty = context.Optional.Single(d => d.Id == 1);
            Assert.Equal(new OptionalDocuments { Id = 1 }, empty);

            OptionalDocuments full = context.Optional.Single(d => d.Id == 2);
            Assert.Equal(Cpf.Parse(CpfText), full.Cpf);
            Assert.Equal(Cnpj.Parse(NumericCnpjText), full.Cnpj);
            Assert.Equal(TelefoneBr.Parse(FixedLineText), full.Telefone);
            Assert.False(full.Telefone!.Value.IsMobile);
            Assert.Equal(Placa.Parse(MercosulText), full.Placa);
            Assert.Equal(ChaveAcesso.Parse(ChaveText), full.ChaveAcesso);
            Assert.Equal(Cns.Parse(CnsText), full.Cns);
        }

        Dictionary<string, object> nulls = ReadRow("Optional", id: 1);
        Assert.All(nulls.Where(column => column.Key != "Id"), column => Assert.Equal(DBNull.Value, column.Value));

        Dictionary<string, object> values = ReadRow("Optional", id: 2);
        Assert.Equal("52998224725", values["Cpf"]);
        Assert.Equal("11222333000181", values["Cnpj"]);
        Assert.Equal("01310100", values["Cep"]);
        Assert.Equal("1131234567", values["Telefone"]);
        Assert.Equal("12070458824", values["Pis"]);
        Assert.Equal("123456782097", values["TituloEleitor"]);
        Assert.Equal("02650306461", values["Cnh"]);
        Assert.Equal("00639884962", values["Renavam"]);
        Assert.Equal("ABC1D23", values["Placa"]);
        Assert.Equal("10499898100000214032006561000100040099726390", values["Boleto"]);
        Assert.Equal("83860000005096000190000008017823000034306271", values["Arrecadacao"]);
        Assert.Equal("52060433009911002506550120000007800267301615", values["ChaveAcesso"]);
        Assert.Equal("898765432109870", values["Cns"]);
    }

    public static TheoryData<string, Type, int> Mappings => new()
    {
        { "Cpf", typeof(CpfValueConverter), 11 },
        { "Cnpj", typeof(CnpjValueConverter), 14 },
        { "Cep", typeof(CepValueConverter), 8 },
        { "Telefone", typeof(TelefoneBrValueConverter), 11 },
        { "Pis", typeof(PisValueConverter), 11 },
        { "TituloEleitor", typeof(TituloEleitorValueConverter), 12 },
        { "Cnh", typeof(CnhValueConverter), 11 },
        { "Renavam", typeof(RenavamValueConverter), 11 },
        { "Placa", typeof(PlacaValueConverter), 7 },
        { "Boleto", typeof(BoletoValueConverter), 44 },
        { "Arrecadacao", typeof(ArrecadacaoValueConverter), 44 },
        { "ChaveAcesso", typeof(ChaveAcessoValueConverter), 44 },
        { "Cns", typeof(CnsValueConverter), 15 },
    };

    [Theory]
    [MemberData(nameof(Mappings))]
    public void Conventions_Configure_Plain_And_Nullable_Properties(string property, Type converter, int maxLength)
    {
        using DocumentsContext context = new(_connection);
        foreach (Type entity in new[] { typeof(Person), typeof(OptionalDocuments) })
        {
            IProperty mapped = context.Model.FindEntityType(entity)!.FindProperty(property)!;
            Assert.IsType(converter, mapped.GetValueConverter());
            Assert.Equal(typeof(string), mapped.GetValueConverter()!.ProviderClrType);
            Assert.Equal(maxLength, mapped.GetMaxLength());
            Assert.False(mapped.IsUnicode());
            Assert.Equal(entity == typeof(OptionalDocuments), mapped.IsNullable);
        }
    }

    [Fact]
    public void Queries_Compare_On_The_Stored_Text()
    {
        Save(SamplePerson());

        using DocumentsContext context = new(_connection);
        Cpf cpf = Cpf.Parse("52998224725");
        Cnpj cnpj = Cnpj.Parse("12abc34501de35");

        Assert.Equal(1, context.People.Count(p => p.Cpf == cpf && p.Cnpj == cnpj));
        Assert.Equal(0, context.People.Count(p => p.Cpf == Cpf.Parse("111.444.777-35")));
    }

    [Fact]
    public void Invalid_Stored_Text_Fails_On_Read()
    {
        Save(SamplePerson());
        using (SqliteCommand command = _connection.CreateCommand())
        {
            command.CommandText = "UPDATE People SET Cpf = '52998224726'";
            Assert.Equal(1, command.ExecuteNonQuery());
        }

        using DocumentsContext context = new(_connection);
        Assert.Throws<FormatException>(() => context.People.Single());
    }

    [Fact]
    public void Converters_Can_Be_Used_Directly()
    {
        ValueConverter converter = new CnpjValueConverter();

        Assert.Equal("12ABC34501DE35", converter.ConvertToProvider(Cnpj.Parse(CnpjText)));
        Assert.Equal(Cnpj.Parse(CnpjText), converter.ConvertFromProvider("12ABC34501DE35"));
        Assert.Equal(14, converter.MappingHints!.Size);
        Assert.False(converter.MappingHints.IsUnicode);
        Assert.Equal(20, new CnpjValueConverter(new ConverterMappingHints(size: 20)).MappingHints!.Size);
        Assert.Throws<ArgumentNullException>(() => BrDocsModelConfigurationBuilderExtensions.AddBrDocsConventions(null!));
    }

    private static Person SamplePerson() => new()
    {
        Id = 1,
        Cpf = Cpf.Parse(CpfText),
        Cnpj = Cnpj.Parse(CnpjText),
        Cep = Cep.Parse(CepText),
        Telefone = TelefoneBr.Parse(MobileText),
        Pis = Pis.Parse(PisText),
        TituloEleitor = TituloEleitor.Parse(TituloText),
        Cnh = Cnh.Parse(CnhText),
        Renavam = Renavam.Parse(RenavamText),
        Placa = Placa.Parse(PlacaText),
        Boleto = Boleto.Parse(LinhaDigitavelText),
        Arrecadacao = Arrecadacao.Parse(ArrecadacaoLinhaText),
        ChaveAcesso = ChaveAcesso.Parse(AlphanumericChaveText),
        Cns = Cns.Parse(CnsText),
    };

    private void Save(object entity)
    {
        using DocumentsContext context = new(_connection);
        context.Add(entity);
        context.SaveChanges();
    }

    private Dictionary<string, object> ReadRow(string table, int id = 1)
    {
        using SqliteCommand command = _connection.CreateCommand();
        command.CommandText = $"SELECT * FROM \"{table}\" WHERE \"Id\" = $id";
        command.Parameters.AddWithValue("$id", id);
        using SqliteDataReader reader = command.ExecuteReader();
        Assert.True(reader.Read(), $"no row {id} in {table}");
        Dictionary<string, object> row = new(StringComparer.Ordinal);
        for (int i = 0; i < reader.FieldCount; i++)
        {
            row[reader.GetName(i)] = reader.GetValue(i);
        }
        Assert.False(reader.Read());
        return row;
    }
}

public sealed record Person
{
    public int Id { get; set; }

    public Cpf Cpf { get; set; }

    public Cnpj Cnpj { get; set; }

    public Cep Cep { get; set; }

    public TelefoneBr Telefone { get; set; }

    public Pis Pis { get; set; }

    public TituloEleitor TituloEleitor { get; set; }

    public Cnh Cnh { get; set; }

    public Renavam Renavam { get; set; }

    public Placa Placa { get; set; }

    public Boleto Boleto { get; set; }

    public Arrecadacao Arrecadacao { get; set; }

    public ChaveAcesso ChaveAcesso { get; set; }

    public Cns Cns { get; set; }
}

public sealed record OptionalDocuments
{
    public int Id { get; set; }

    public Cpf? Cpf { get; set; }

    public Cnpj? Cnpj { get; set; }

    public Cep? Cep { get; set; }

    public TelefoneBr? Telefone { get; set; }

    public Pis? Pis { get; set; }

    public TituloEleitor? TituloEleitor { get; set; }

    public Cnh? Cnh { get; set; }

    public Renavam? Renavam { get; set; }

    public Placa? Placa { get; set; }

    public Boleto? Boleto { get; set; }

    public Arrecadacao? Arrecadacao { get; set; }

    public ChaveAcesso? ChaveAcesso { get; set; }

    public Cns? Cns { get; set; }
}

internal sealed class DocumentsContext(SqliteConnection connection) : DbContext
{
    public DbSet<Person> People => Set<Person>();

    public DbSet<OptionalDocuments> Optional => Set<OptionalDocuments>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlite(connection);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.AddBrDocsConventions();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>().ToTable("People");
        modelBuilder.Entity<OptionalDocuments>().ToTable("Optional");
    }
}
