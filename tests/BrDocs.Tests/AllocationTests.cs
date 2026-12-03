using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// Verifies the SPEC requirement that validation is allocation-free: <c>IsValid</c>,
/// <c>TryParse</c> and <c>TryFormat</c> must not allocate anything on the GC heap.
/// </summary>
/// <remarks>
/// Determinism rules for this suite (a cold-run allocation test once flaked on net8.0):
/// <list type="bullet">
/// <item><description>Only <see cref="GC.GetAllocatedBytesForCurrentThread"/> is used. It counts
/// exactly the allocations performed by this thread, so unrelated threads in the xUnit host,
/// the finalizer thread and background tiered-JIT work cannot pollute a measurement.</description></item>
/// <item><description>The measured call is warmed up thousands of times on the very same thread
/// before any counter is read. That puts static initialization and tiered compilation into a
/// settled state; the test never depends on which tier happened to be active on the first call.</description></item>
/// <item><description>Every window measures thousands of iterations, so even a single small
/// allocation per call would produce a delta far above zero. The smallest of several windows is
/// reported and a perfectly clean window short-circuits the loop.</description></item>
/// </list>
/// Test parallelization is also disabled for the whole assembly (TestAssemblyInfo.cs).
/// </remarks>
public sealed class AllocationTests
{
    private const int WarmupIterations = 10_000;
    private const int MeasuredIterations = 10_000;
    private const int MaxWindows = 16;

    /// <summary>
    /// Warms the call up, then measures several windows of many iterations using the per-thread
    /// allocation counter and returns the smallest delta observed.
    /// </summary>
    private static long MeasureAllocations(Func<bool> action)
    {
        // Static constructors, lazy tables and tier-0 → tier-1 promotion all happen here.
        for (int i = 0; i < WarmupIterations; i++)
        {
            _ = action();
        }

        long minimum = long.MaxValue;
        for (int window = 0; window < MaxWindows; window++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < MeasuredIterations; i++)
            {
                _ = action();
            }
            long delta = GC.GetAllocatedBytesForCurrentThread() - before;
            if (delta == 0)
            {
                return 0;
            }
            minimum = Math.Min(minimum, delta);
        }
        return minimum;
    }

    // ---- CPF ---------------------------------------------------------------

    [Fact]
    public void Cpf_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cpf.IsValid("111.444.777-35")));
    }

    [Fact]
    public void Cpf_IsValid_Raw_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cpf.IsValid("11144477735")));
    }

    [Fact]
    public void Cpf_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cpf.IsValid("111.444.777-36")));
    }

    [Fact]
    public void Cpf_IsValid_AllSame_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cpf.IsValid("111.111.111-11")));
    }

    [Fact]
    public void Cpf_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cpf.TryParse("529.982.247-25", out _)));
    }

    [Fact]
    public void Cpf_TryFormat_Does_Not_Allocate()
    {
        Cpf cpf = Cpf.Parse("11144477735");
        char[] buffer = new char[14];
        Assert.Equal(0, MeasureAllocations(() => cpf.TryFormat(buffer, out _, "G", null)));
    }

    // ---- CNPJ --------------------------------------------------------------

    [Fact]
    public void Cnpj_IsValid_Numeric_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnpj.IsValid("11.222.333/0001-81")));
    }

    [Fact]
    public void Cnpj_IsValid_Alphanumeric_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnpj.IsValid("12.ABC.345/01DE-35")));
    }

    [Fact]
    public void Cnpj_IsValid_Lowercase_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnpj.IsValid("12abc34501de35")));
    }

    [Fact]
    public void Cnpj_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnpj.IsValid("12.ABC.345/01DE-36")));
    }

    [Fact]
    public void Cnpj_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnpj.TryParse("12.ABC.345/01DE-35", out _)));
    }

    [Fact]
    public void Cnpj_TryFormat_Does_Not_Allocate()
    {
        Cnpj cnpj = Cnpj.Parse("12ABC34501DE35");
        char[] buffer = new char[18];
        Assert.Equal(0, MeasureAllocations(() => cnpj.TryFormat(buffer, out _, "G", null)));
    }

    // ---- CEP ---------------------------------------------------------------

    [Fact]
    public void Cep_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cep.IsValid("01310-100")));
    }

    [Fact]
    public void Cep_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cep.IsValid("01310-10a")));
    }

    [Fact]
    public void Cep_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cep.TryParse("01310-100", out _)));
    }

    [Fact]
    public void Cep_TryFormat_Does_Not_Allocate()
    {
        Cep cep = Cep.Parse("01310100");
        char[] buffer = new char[9];
        Assert.Equal(0, MeasureAllocations(() => cep.TryFormat(buffer, out _, "G", null)));
    }

    [Fact]
    public void Cep_Uf_Does_Not_Allocate()
    {
        Cep cep = Cep.Parse("01310100");
        Assert.Equal(0, MeasureAllocations(() => cep.Uf is not null));
    }

    // ---- PIS ---------------------------------------------------------------

    [Fact]
    public void Pis_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Pis.IsValid("120.70458.82-4")));
    }

    [Fact]
    public void Pis_IsValid_Raw_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Pis.IsValid("12070458824")));
    }

    [Fact]
    public void Pis_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Pis.IsValid("120.70458.82-5")));
    }

    [Fact]
    public void Pis_IsValid_AllSame_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Pis.IsValid("111.11111.11-1")));
    }

    [Fact]
    public void Pis_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Pis.TryParse("120.70458.82-4", out _)));
    }

    [Fact]
    public void Pis_TryFormat_Does_Not_Allocate()
    {
        Pis pis = Pis.Parse("12070458824");
        char[] buffer = new char[14];
        Assert.Equal(0, MeasureAllocations(() => pis.TryFormat(buffer, out _, "G", null)));
    }

    // ---- Título de Eleitor ------------------------------------------------

    [Fact]
    public void TituloEleitor_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TituloEleitor.IsValid("1023 8501 06 71")));
    }

    [Fact]
    public void TituloEleitor_IsValid_Raw_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TituloEleitor.IsValid("102385010671")));
    }

    [Fact]
    public void TituloEleitor_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TituloEleitor.IsValid("1234 5678 00 91")));
    }

    [Fact]
    public void TituloEleitor_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TituloEleitor.TryParse("1234 5678 20 97", out _)));
    }

    [Fact]
    public void TituloEleitor_TryFormat_Does_Not_Allocate()
    {
        TituloEleitor titulo = TituloEleitor.Parse("123456782097");
        char[] buffer = new char[15];
        Assert.Equal(0, MeasureAllocations(() => titulo.TryFormat(buffer, out _, "G", null)));
    }

    [Fact]
    public void TituloEleitor_UfCode_Does_Not_Allocate()
    {
        TituloEleitor titulo = TituloEleitor.Parse("123456782097");
        Assert.Equal(0, MeasureAllocations(() => titulo.UfCode is >= 1 and <= 28));
    }

    // ---- CNH ---------------------------------------------------------------

    [Fact]
    public void Cnh_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnh.IsValid("026503064-61")));
    }

    [Fact]
    public void Cnh_IsValid_Raw_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnh.IsValid("02650306461")));
    }

    [Fact]
    public void Cnh_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnh.IsValid("026503064-60")));
    }

    [Fact]
    public void Cnh_IsValid_AllSame_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnh.IsValid("111111111-11")));
    }

    [Fact]
    public void Cnh_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cnh.TryParse("026503064-61", out _)));
    }

    [Fact]
    public void Cnh_TryFormat_Does_Not_Allocate()
    {
        Cnh cnh = Cnh.Parse("02650306461");
        char[] buffer = new char[12];
        Assert.Equal(0, MeasureAllocations(() => cnh.TryFormat(buffer, out _, "G", null)));
    }

    // ---- RENAVAM -----------------------------------------------------------

    [Fact]
    public void Renavam_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Renavam.IsValid("0063988.4962")));
    }

    [Fact]
    public void Renavam_IsValid_Legacy_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Renavam.IsValid("639884962")));
    }

    [Fact]
    public void Renavam_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Renavam.IsValid("12345678901")));
    }

    [Fact]
    public void Renavam_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Renavam.TryParse("639884962", out _)));
    }

    [Fact]
    public void Renavam_TryFormat_Does_Not_Allocate()
    {
        Renavam renavam = Renavam.Parse("639884962");
        char[] buffer = new char[11];
        Assert.Equal(0, MeasureAllocations(() => renavam.TryFormat(buffer, out _, "G", null)));
    }

    // ---- Inscrição Estadual ------------------------------------------------

    [Fact]
    public void InscricaoEstadual_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => InscricaoEstadual.IsValid("110.042.490.114", Uf.SP)));
    }

    [Fact]
    public void InscricaoEstadual_IsValid_Rural_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => InscricaoEstadual.IsValid("P-01100424.3/002", Uf.SP)));
    }

    [Fact]
    public void InscricaoEstadual_IsValid_Every_Uf_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() =>
            InscricaoEstadual.IsValid("062.307.904/0081", Uf.MG)
            && InscricaoEstadual.IsValid("10.987.654-7", Uf.GO)
            && InscricaoEstadual.IsValid("1000003-06", Uf.BA)
            && InscricaoEstadual.IsValid("030123459", Uf.AP)
            && InscricaoEstadual.IsValid("29010227836", Uf.TO)
            && InscricaoEstadual.IsValid("18.1.001.0000004-9", Uf.PE)
            && InscricaoEstadual.IsValid("24006153-6", Uf.RR)));
    }

    [Fact]
    public void InscricaoEstadual_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => InscricaoEstadual.IsValid("110042490115", Uf.SP)));
    }

    [Fact]
    public void InscricaoEstadual_IsValid_Isento_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => InscricaoEstadual.IsValid(" isento ", Uf.SP, allowIsento: true)));
    }

    [Fact]
    public void InscricaoEstadual_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => InscricaoEstadual.TryParse("110.042.490.114".AsSpan(), Uf.SP, out _)));
    }

    [Fact]
    public void InscricaoEstadual_TryFormat_Does_Not_Allocate()
    {
        InscricaoEstadual ie = InscricaoEstadual.Parse("P011004243002", Uf.SP);
        char[] buffer = new char[24];
        Assert.Equal(0, MeasureAllocations(() => ie.TryFormat(buffer, out _, "G", null) && ie.TryFormat(buffer, out _, "N", null)));
    }

    // ---- Placa -------------------------------------------------------------

    [Fact]
    public void Placa_IsValid_Legacy_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Placa.IsValid("ABC-1234")));
    }

    [Fact]
    public void Placa_IsValid_Mercosul_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Placa.IsValid("abc1d23")));
    }

    [Fact]
    public void Placa_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Placa.IsValid("ABC12D3")));
    }

    [Fact]
    public void Placa_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Placa.TryParse("ABC-1234", out _)));
    }

    [Fact]
    public void Placa_TryFormat_Does_Not_Allocate()
    {
        Placa placa = Placa.Parse("ABC1234");
        char[] buffer = new char[8];
        Assert.Equal(0, MeasureAllocations(() => placa.TryFormat(buffer, out _, "G", null)));
    }

    [Fact]
    public void Placa_ToMercosul_Does_Not_Allocate()
    {
        Placa legacy = Placa.Parse("ABC1234");
        Placa mercosul = Placa.Parse("ABC1D23");
        Assert.Equal(0, MeasureAllocations(() => legacy.ToMercosul().IsMercosul));
        Assert.Equal(0, MeasureAllocations(() => mercosul.ToMercosul() == mercosul));
    }

    [Fact]
    public void Placa_IsMercosul_Does_Not_Allocate()
    {
        Placa mercosul = Placa.Parse("ABC1D23");
        Assert.Equal(0, MeasureAllocations(() => mercosul.IsMercosul));
    }

    // ---- Telefone BR --------------------------------------------------------

    [Fact]
    public void TelefoneBr_IsValid_Display_Form_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TelefoneBr.IsValid("(11) 91234-5678")));
    }

    [Fact]
    public void TelefoneBr_IsValid_E164_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TelefoneBr.IsValid("+5511912345678")));
    }

    [Fact]
    public void TelefoneBr_IsValid_Bare_Country_Code_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TelefoneBr.IsValid("5511987654321")));
    }

    [Fact]
    public void TelefoneBr_IsValid_Fixed_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TelefoneBr.IsValid("(11) 3123-4567")));
    }

    [Fact]
    public void TelefoneBr_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TelefoneBr.IsValid("11712345678")));
    }

    [Fact]
    public void TelefoneBr_TryParse_E164_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => TelefoneBr.TryParse("+55 11 91234-5678", out _)));
    }

    [Fact]
    public void TelefoneBr_TryFormat_Does_Not_Allocate()
    {
        TelefoneBr phone = TelefoneBr.Parse("11912345678");
        char[] buffer = new char[15];
        Assert.Equal(0, MeasureAllocations(() => phone.TryFormat(buffer, out _, "G", null)));
    }

    [Fact]
    public void TelefoneBr_Ddd_And_IsMobile_Do_Not_Allocate()
    {
        TelefoneBr phone = TelefoneBr.Parse("11912345678");
        Assert.Equal(0, MeasureAllocations(() => phone.Ddd == 11));
        Assert.Equal(0, MeasureAllocations(() => phone.IsMobile));
    }

    // ---- Boleto -------------------------------------------------------------

    [Fact]
    public void Boleto_IsValid_Barcode_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Boleto.IsValid("10499898100000214032006561000100040099726390")));
    }

    [Fact]
    public void Boleto_IsValid_Formatted_Linha_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Boleto.IsValid("10492.00650 61000.100042 00997.263900 9 89810000021403")));
    }

    [Fact]
    public void Boleto_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Boleto.IsValid("10498898100000214032006561000100040099726390")));
    }

    [Fact]
    public void Boleto_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Boleto.TryParse("10492.00650 61000.100042 00997.263900 9 89810000021403", out _)));
    }

    [Fact]
    public void Boleto_TryFormat_Does_Not_Allocate()
    {
        Boleto boleto = Boleto.Parse("10499898100000214032006561000100040099726390");
        char[] buffer = new char[54];
        Assert.Equal(0, MeasureAllocations(() => boleto.TryFormat(buffer, out _, "G", null)));
        Assert.Equal(0, MeasureAllocations(() => boleto.TryFormat(buffer, out _, "N", null)));
        Assert.Equal(0, MeasureAllocations(() => boleto.TryFormat(buffer, out _, "B", null)));
    }

    [Fact]
    public void Boleto_Properties_Do_Not_Allocate()
    {
        Boleto boleto = Boleto.Parse("10499898100000214032006561000100040099726390");
        Assert.Equal(0, MeasureAllocations(() => boleto.BankCode == 104));
        Assert.Equal(0, MeasureAllocations(() => boleto.CurrencyCode == 9));
        Assert.Equal(0, MeasureAllocations(() => boleto.DueDateFactor == 8981));
        Assert.Equal(0, MeasureAllocations(() => boleto.Amount == 214.03m));
        Assert.Equal(0, MeasureAllocations(() => boleto.DueDate is not null));
    }

    [Fact]
    public void Boleto_Fator_Encode_And_Decode_Do_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Boleto.Encode(new DateOnly(2030, 1, 1)) == 1000 + 1774));
        Assert.Equal(0, MeasureAllocations(() => Boleto.TryDecode(1000, new DateOnly(2026, 1, 1), out _)));
    }

    // ---- Arrecadação ---------------------------------------------------------

    [Fact]
    public void Arrecadacao_IsValid_Barcode_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Arrecadacao.IsValid("83860000005096000190000008017823000034306271")));
    }

    [Fact]
    public void Arrecadacao_IsValid_Formatted_Linha_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Arrecadacao.IsValid("83860000005-0 09600019000-9 00080178230-9 00034306271-2")));
    }

    [Fact]
    public void Arrecadacao_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Arrecadacao.IsValid("83870000005096000190000008017823000034306271")));
    }

    [Fact]
    public void Arrecadacao_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Arrecadacao.TryParse("83860000005-0 09600019000-9 00080178230-9 00034306271-2", out _)));
    }

    [Fact]
    public void Arrecadacao_TryFormat_Does_Not_Allocate()
    {
        Arrecadacao arrecadacao = Arrecadacao.Parse("83860000005096000190000008017823000034306271");
        char[] buffer = new char[55];
        Assert.Equal(0, MeasureAllocations(() => arrecadacao.TryFormat(buffer, out _, "G", null)));
        Assert.Equal(0, MeasureAllocations(() => arrecadacao.TryFormat(buffer, out _, "N", null)));
        Assert.Equal(0, MeasureAllocations(() => arrecadacao.TryFormat(buffer, out _, "B", null)));
    }

    [Fact]
    public void Arrecadacao_Properties_Do_Not_Allocate()
    {
        Arrecadacao arrecadacao = Arrecadacao.Parse("83860000005096000190000008017823000034306271");
        Assert.Equal(0, MeasureAllocations(() => arrecadacao.Segment == 3));
        Assert.Equal(0, MeasureAllocations(() => arrecadacao.IsEffectiveValue));
        Assert.Equal(0, MeasureAllocations(() => arrecadacao.Value == 509.60m));
    }

    // ---- Pix ------------------------------------------------------------------

    // The BCB static vector (Manual de Padrões para Iniciação do Pix, section 2.6.3).
    private const string PixStaticVector =
        "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D";

    // The BCB dynamic vector (section 2.7.2).
    private const string PixDynamicVector =
        "00020101021226700014br.gov.bcb.pix2548pix.example.com/8b3da2f39a4140d1a91abd93113bd4415204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***630464E4";

    [Fact]
    public void PixPayload_IsValid_Static_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => PixPayload.IsValid(PixStaticVector)));
    }

    [Fact]
    public void PixPayload_IsValid_Dynamic_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => PixPayload.IsValid(PixDynamicVector)));
    }

    [Fact]
    public void PixPayload_IsValid_Composite_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => PixPayload.IsValid(
            "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865406100.505802BR5913Fulano de Tal6008BRASILIA62070503***80740014br.gov.bcb.pix2552pix.example.com/rec/2353c790eefb11eaadc10242ac12000263042875")));
    }

    [Fact]
    public void PixPayload_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => PixPayload.IsValid(PixStaticVector.AsSpan()[..^1])));
    }

    [Fact]
    public void PixKey_IsValid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => PixKey.IsValid("123e4567-e12b-12d1-a456-426655440000")));
        Assert.Equal(0, MeasureAllocations(() => PixKey.IsValid("111.444.777-35")));
        Assert.Equal(0, MeasureAllocations(() => PixKey.IsValid("fulano_da_silva.recebedor@example.com")));
        Assert.Equal(0, MeasureAllocations(() => PixKey.IsValid("+5511912345678")));
        Assert.Equal(0, MeasureAllocations(() => PixKey.IsValid("garbage key")));
    }

    [Fact]
    public void PixKey_TryNormalize_Canonical_Does_Not_Allocate()
    {
        char[] buffer = new char[PixKey.MaxLength];
        Assert.Equal(0, MeasureAllocations(() => PixKey.TryNormalize("123E4567-E12B-12D1-A456-426655440000", buffer, out _)));
    }

    [Fact]
    public void PixTlv_TryParseSequence_Invalid_Does_Not_Allocate()
    {
        // The all-allocating object tree is only materialized when the stream is valid.
        Assert.Equal(0, MeasureAllocations(() => PixTlv.TryParseSequence("not a tlv stream", out _)));
    }

    // ---- Chave de acesso (DF-e) ----------------------------------------------

    [Fact]
    public void ChaveAcesso_IsValid_Formatted_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => ChaveAcesso.IsValid("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615")));
    }

    [Fact]
    public void ChaveAcesso_IsValid_Alphanumeric_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => ChaveAcesso.IsValid("31260812abc34501de35580020000048211730192840")));
    }

    [Fact]
    public void ChaveAcesso_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => ChaveAcesso.IsValid("52060433009911002506550120000007800267301614")));
    }

    [Fact]
    public void ChaveAcesso_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => ChaveAcesso.TryParse("29261100011144477735559200000000771192837467", out _)));
    }

    [Fact]
    public void ChaveAcesso_TryFormat_Does_Not_Allocate()
    {
        ChaveAcesso chave = ChaveAcesso.Parse("52060433009911002506550120000007800267301615");
        char[] buffer = new char[54];
        Assert.Equal(0, MeasureAllocations(() => chave.TryFormat(buffer, out _, "G", null)));
    }

    [Fact]
    public void ChaveAcesso_TryGetCnpj_Does_Not_Allocate()
    {
        ChaveAcesso chave = ChaveAcesso.Parse("31260812ABC34501DE35580020000048211730192840");
        Assert.Equal(0, MeasureAllocations(() => chave.TryGetCnpj(out _)));
    }

    // ---- CNS -------------------------------------------------------------------

    [Fact]
    public void Cns_IsValid_Definitive_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cns.IsValid("100 0000 0006 0018")));
    }

    [Fact]
    public void Cns_IsValid_Provisional_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cns.IsValid("898765432109870")));
    }

    [Fact]
    public void Cns_IsValid_Invalid_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cns.IsValid("123456789010001")));
    }

    [Fact]
    public void Cns_TryParse_Does_Not_Allocate()
    {
        Assert.Equal(0, MeasureAllocations(() => Cns.TryParse("123 4567 8901 0000", out _)));
    }

    [Fact]
    public void Cns_TryFormat_Does_Not_Allocate()
    {
        Cns cns = Cns.Parse("123456789010000");
        char[] buffer = new char[18];
        Assert.Equal(0, MeasureAllocations(() => cns.TryFormat(buffer, out _, "G", null)));
    }
}
