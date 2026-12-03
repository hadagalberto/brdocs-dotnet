using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// P2-9: <see cref="PixTextPolicy.Truncate"/> sanitizes merchant names (field 59, EMV max 25) and
/// cities (field 60, EMV max 15) instead of throwing. Expected values are derived by hand from the
/// rule in the plan (strip diacritics, non-printable-ASCII → space, collapse spaces, trim, cut,
/// no trailing space), or computed by the independent <see cref="AsciiOracle"/> below.
/// </summary>
public sealed partial class PixBuilderTextPolicyTests
{
    private const string Key = "fulano@example.com";

    // A real municipality (IBGE 3549904) whose name is 19 characters, longer than field 60 allows.
    private const string LongCity = "SÃO JOSÉ DOS CAMPOS";

    // 40 characters; the 25th is a space, so the cut must drop it: "PADARIA E CONFEITARIA DO".
    private const string LongName = "PADARIA E CONFEITARIA DO JOAO DA ESQUINA";

    [Fact]
    public void Truncate_Strips_Accents_And_Cuts_The_City_To_15()
    {
        PixPayload payload = PixPayload.CreateStatic(Key, "N", LongCity, PixTextPolicy.Truncate).Build();

        // "SAO JOSE DOS CAMPOS"[..15] = "SAO JOSE DOS CA" (S-A-O-_-J-O-S-E-_-D-O-S-_-C-A).
        Assert.Equal("SAO JOSE DOS CA", payload.City);
        Assert.True(PixPayload.IsValid(payload.ToString()));
    }

    [Fact]
    public void Truncate_Cuts_A_40_Character_Name_To_25_Without_A_Trailing_Space()
    {
        Assert.Equal(40, LongName.Length);
        Assert.Equal(' ', LongName[24]);

        PixPayload payload = PixPayload.CreateStatic(Key, LongName, "B", PixTextPolicy.Truncate).Build();
        Assert.Equal("PADARIA E CONFEITARIA DO", payload.Name);

        PixPayload repeated = PixPayload.CreateStatic(Key, new string('N', 40), "B", PixTextPolicy.Truncate).Build();
        Assert.Equal(new string('N', 25), repeated.Name);
        Assert.True(PixPayload.IsValid(repeated.ToString()));
    }

    [Fact]
    public void Strict_Still_Throws_For_Text_That_Does_Not_Fit()
    {
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(Key, "N", LongCity));
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(Key, "N", LongCity, PixTextPolicy.Strict));
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(Key, new string('N', 40), "B"));
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(Key, LongName, "B", PixTextPolicy.Strict));
        Assert.Throws<ArgumentException>(() => PixPayload.CreateDynamic("pix.example.com/qr/1", LongName, "B"));
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(Key, "N", "B").WithCity(LongCity));
    }

    [Theory]
    [InlineData("  Café   do\tJoão  ", "Cafe do Joao")]            // trim, tab → space, collapse
    [InlineData("Loja Ñandú", "Loja Nandu")]                 // NBSP → space, Ñ/ú stripped
    [InlineData("S̃ao Paulo", "Sao Paulo")]                  // combining tilde dropped
    [InlineData("Ærøskøbing 東京 Shop", "r sk bing Shop")]        // Æ ø 東 京 → spaces
    [InlineData("M&M DOCES 😀 LTDA.", "M&M DOCES LTDA.")]          // emoji (surrogate pair) → space
    public void Truncate_Sanitizes_Names(string input, string expected)
        => Assert.Equal(expected, PixPayload.CreateStatic(Key, input, "B", PixTextPolicy.Truncate).Build().Name);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("東京")]
    [InlineData("́́")]
    public void Truncate_Still_Throws_When_Nothing_Printable_Remains(string input)
        => Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(Key, input, "B", PixTextPolicy.Truncate));

    [Fact]
    public void Builder_Overrides_Accept_The_Policy()
    {
        PixPayload payload = PixPayload.CreateDynamic("pix.example.com/qr/1", "N", "B", PixTextPolicy.Truncate)
            .WithName(LongName, PixTextPolicy.Truncate, uppercase: true)
            .WithCity("vitória da conquista", PixTextPolicy.Truncate, uppercase: true)
            .Build();

        Assert.Equal("PADARIA E CONFEITARIA DO", payload.Name);
        Assert.Equal("VITORIA DA CONQ", payload.City);
        Assert.True(PixPayload.IsValid(payload.ToString()));
    }

    [Fact]
    public void Builder_Overrides_Default_To_No_Uppercasing()
    {
        PixPayload payload = PixPayload.CreateStatic(Key, "N", "B")
            .WithName("Padaria São João da Esquina Ltda", PixTextPolicy.Truncate)
            .WithCity("São José dos Campos", PixTextPolicy.Truncate)
            .Build();

        // "Padaria Sao Joao da Esquina Ltda"[..25] = "Padaria Sao Joao da Esqui".
        Assert.Equal("Padaria Sao Joao da Esqui", payload.Name);
        Assert.Equal("Sao Jose dos Ca", payload.City);
    }

    [Fact]
    public void Undefined_Policy_Is_Rejected()
        => Assert.Throws<ArgumentOutOfRangeException>(() => PixPayload.CreateStatic(Key, "N", "B", (PixTextPolicy)7));

    /// <summary>
    /// 1,000 random Unicode strings (ASCII, Latin-1, combining marks, CJK, controls, emoji). Every
    /// payload built under Truncate must be valid; for inputs that are pure printable ASCII the
    /// result must equal the regex-based <see cref="AsciiOracle"/>.
    /// </summary>
    [Fact]
    public void Random_Unicode_Text_Always_Yields_A_Valid_Payload()
    {
        Random random = new(20261203);
        int built = 0;
        for (int i = 0; i < 1000; i++)
        {
            string name = RandomText(random, random.Next(0, 61));
            string city = RandomText(random, random.Next(1, 31)) + "x"; // keep the city non-empty
            PixPayload payload;
            try
            {
                payload = PixPayload.CreateStatic(Key, name, city, PixTextPolicy.Truncate).Build();
            }
            catch (ArgumentException)
            {
                // Only allowed when no printable ASCII character exists in the name and no
                // Latin-1 letter could be mapped to one.
                Assert.DoesNotContain(name, c => c is > ' ' and <= '~' || c is >= 'À' and <= 'ÿ');
                continue;
            }
            built++;
            Assert.True(PixPayload.IsValid(payload.ToString()), payload.ToString());
            AssertSanitized(payload.Name, 25);
            AssertSanitized(payload.City, 15);
            if (name.All(c => c is >= ' ' and <= '~'))
            {
                Assert.Equal(AsciiOracle(name, 25), payload.Name);
            }
        }
        Assert.True(built > 500, $"only {built} payloads were built");
    }

    private static void AssertSanitized(string value, int max)
    {
        Assert.InRange(value.Length, 1, max);
        Assert.All(value, c => Assert.InRange(c, ' ', '~'));
        Assert.NotEqual(' ', value[0]);
        Assert.NotEqual(' ', value[^1]);
        Assert.DoesNotContain("  ", value, StringComparison.Ordinal);
    }

    /// <summary>Independent rule for printable-ASCII input: collapse spaces, trim, cut, trim end.</summary>
    private static string AsciiOracle(string value, int max)
    {
        string collapsed = Spaces().Replace(value, " ").Trim();
        return (collapsed.Length <= max ? collapsed : collapsed[..max]).TrimEnd();
    }

    [GeneratedRegex(" +")]
    private static partial Regex Spaces();

    private static string RandomText(Random random, int length)
    {
        StringBuilder builder = new(length * 2);
        for (int i = 0; i < length; i++)
        {
            switch (random.Next(8))
            {
                case 0:
                case 1:
                case 2:
                    builder.Append((char)random.Next(0x20, 0x7F)); // printable ASCII
                    break;
                case 3:
                    builder.Append(' ');
                    break;
                case 4:
                    builder.Append((char)random.Next(0xA0, 0x100)); // Latin-1 supplement
                    break;
                case 5:
                    builder.Append((char)random.Next(0x300, 0x370)); // combining marks
                    break;
                case 6:
                    builder.Append((char)random.Next(0x00, 0x20)); // C0 controls
                    break;
                default:
                    builder.Append(random.Next(2) == 0
                        ? char.ConvertFromUtf32(random.Next(0x1F600, 0x1F650)) // emoji
                        : ((char)random.Next(0x4E00, 0x9FFF)).ToString()); // CJK
                    break;
            }
        }
        return builder.ToString();
    }
}
