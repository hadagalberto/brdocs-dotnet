using System.Globalization;
using System.IO.Compression;
using System.Text;
using BrDocs;

// VerifyTitulosTse — checks TituloEleitor.IsValid against the títulos of every candidate in a
// TSE open-data "consulta_cand_<year>" file (dadosabertos.tse.jus.br, column
// NR_TITULO_ELEITORAL_CANDIDATO) and reports, for each disputed check-digit branch, how the real
// issued títulos behave. Only aggregate counts are printed; no document number is ever written to
// the console or to disk (the downloaded archive is deleted unless --keep is passed).
//
// Usage:
//   dotnet run -c Release --project tools/VerifyTitulosTse -- 2024
//   dotnet run -c Release --project tools/VerifyTitulosTse -- --file path/to/consulta_cand_2024.zip

const string Column = "NR_TITULO_ELEITORAL_CANDIDATO";

if (args.Length == 0)
{
    Console.Error.WriteLine("usage: VerifyTitulosTse <year> [--keep] | --file <consulta_cand_<year>.zip|.csv>");
    return 2;
}

string path;
bool delete = false;
string source;
if (args[0] == "--file" && args.Length > 1)
{
    path = args[1];
    source = Path.GetFileName(path);
}
else
{
    int year = int.Parse(args[0], CultureInfo.InvariantCulture);
    source = $"https://cdn.tse.jus.br/estatistica/sead/odsele/consulta_cand/consulta_cand_{year}.zip";
    path = Path.Combine(Path.GetTempPath(), $"consulta_cand_{year}_{Guid.NewGuid():N}.zip");
    delete = !args.Contains("--keep");
    using HttpClient http = new() { Timeout = TimeSpan.FromMinutes(10) };
    using (Stream body = await http.GetStreamAsync(new Uri(source)))
    using (FileStream file = File.Create(path))
    {
        await body.CopyToAsync(file);
    }
}

Counters counters = new();
HashSet<long> distinct = new();
try
{
    if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
    {
        using ZipArchive zip = ZipFile.OpenRead(path);
        // The archive holds one CSV per UF plus a consolidated _BRASIL file; prefer the latter
        // so no candidacy is counted twice.
        List<ZipArchiveEntry> csvs = zip.Entries.Where(e => e.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)).ToList();
        List<ZipArchiveEntry> brasil = csvs.Where(e => e.Name.Contains("_BRASIL", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (ZipArchiveEntry entry in brasil.Count > 0 ? brasil : csvs)
        {
            using StreamReader reader = new(entry.Open(), Encoding.Latin1);
            Scan(reader, counters, distinct);
        }
    }
    else
    {
        using StreamReader reader = new(path, Encoding.Latin1);
        Scan(reader, counters, distinct);
    }
}
finally
{
    if (delete)
    {
        File.Delete(path);
    }
}

counters.Print(source, distinct.Count);
return counters.Total == 0 ? 1 : 0;

static void Scan(StreamReader reader, Counters counters, HashSet<long> distinct)
{
    string? header = reader.ReadLine();
    if (header is null)
    {
        return;
    }
    int column = Array.IndexOf(Split(header), Column);
    if (column < 0)
    {
        throw new InvalidDataException($"Column {Column} not found.");
    }
    string? line;
    while ((line = reader.ReadLine()) is not null)
    {
        string[] fields = Split(line);
        if (column < fields.Length)
        {
            counters.Add(fields[column].Trim(), distinct);
        }
    }
}

// TSE files quote every field and separate them with ';'.
static string[] Split(string line)
{
    List<string> fields = new();
    StringBuilder current = new();
    bool quoted = false;
    foreach (char c in line)
    {
        if (c == '"')
        {
            quoted = !quoted;
        }
        else if (c == ';' && !quoted)
        {
            fields.Add(current.ToString());
            current.Clear();
        }
        else
        {
            current.Append(c);
        }
    }
    fields.Add(current.ToString());
    return fields.ToArray();
}

internal sealed class Counters
{
    public long Total;
    public long Sentinel;          // empty, masked or non-numeric values
    public long Padded;            // fewer than 12 digits (leading zeros stripped), left-padded
    public long ThirteenDigits;    // historic SP/MG 13-digit títulos (not validated by BrDocs)
    public long OtherLength;
    public long Checked;           // 12-digit values after padding
    public long Valid;             // TituloEleitor.IsValid
    public long UfOutOfRange;

    // Branch statistics computed independently of the library: r = weighted sum mod 11.
    public long SpMgDv1Rem0;
    public long SpMgDv1Rem0Dv1Is1;
    public long SpMgDv1Rem0Dv1Is0;
    public long SpMgDv2Rem0;
    public long SpMgDv2Rem0Dv2Is1;
    public long SpMgDv2Rem0Dv2Is0;
    public long OtherDv1Rem0;
    public long OtherDv1Rem0Dv1Is0;
    public long OtherDv1Rem0Dv1Is1;
    public long Rem10;
    public long Rem10DvIs0;

    public void Add(string raw, HashSet<long> distinct)
    {
        Total++;
        if (raw.Length == 0 || !raw.All(char.IsAsciiDigit))
        {
            Sentinel++;
            return;
        }
        if (raw.Length == 13)
        {
            ThirteenDigits++;
            return;
        }
        if (raw.Length > 13)
        {
            OtherLength++;
            return;
        }
        if (raw.Length < 12)
        {
            Padded++;
            raw = raw.PadLeft(12, '0');
        }
        if (long.Parse(raw, CultureInfo.InvariantCulture) == 0)
        {
            Sentinel++;
            return;
        }
        Checked++;
        distinct.Add(long.Parse(raw, CultureInfo.InvariantCulture));
        if (TituloEleitor.IsValid(raw))
        {
            Valid++;
        }

        int[] d = raw.Select(c => c - '0').ToArray();
        int uf = d[8] * 10 + d[9];
        if (uf is < 1 or > 28)
        {
            UfOutOfRange++;
        }
        int r1 = 0;
        for (int i = 0; i < 8; i++)
        {
            r1 += d[i] * (i + 2);
        }
        r1 %= 11;
        int r2 = (d[8] * 7 + d[9] * 8 + d[10] * 9) % 11;
        bool spMg = uf is 1 or 2;
        if (r1 == 0)
        {
            if (spMg)
            {
                SpMgDv1Rem0++;
                SpMgDv1Rem0Dv1Is1 += d[10] == 1 ? 1 : 0;
                SpMgDv1Rem0Dv1Is0 += d[10] == 0 ? 1 : 0;
            }
            else
            {
                OtherDv1Rem0++;
                OtherDv1Rem0Dv1Is0 += d[10] == 0 ? 1 : 0;
                OtherDv1Rem0Dv1Is1 += d[10] == 1 ? 1 : 0;
            }
        }
        if (r2 == 0 && spMg)
        {
            SpMgDv2Rem0++;
            SpMgDv2Rem0Dv2Is1 += d[11] == 1 ? 1 : 0;
            SpMgDv2Rem0Dv2Is0 += d[11] == 0 ? 1 : 0;
        }
        if (r1 == 10)
        {
            Rem10++;
            Rem10DvIs0 += d[10] == 0 ? 1 : 0;
        }
        if (r2 == 10)
        {
            Rem10++;
            Rem10DvIs0 += d[11] == 0 ? 1 : 0;
        }
    }

    public void Print(string source, int distinctCount)
    {
        CultureInfo inv = CultureInfo.InvariantCulture;
        Console.WriteLine($"source: {source}");
        Console.WriteLine(string.Create(inv, $"rows: {Total}; sentinel/non-numeric: {Sentinel}; 13-digit (historic SP/MG): {ThirteenDigits}; other length: {OtherLength}"));
        Console.WriteLine(string.Create(inv, $"checked (12 digits after left-padding {Padded}): {Checked}; distinct: {distinctCount}"));
        Console.WriteLine(string.Create(inv, $"TituloEleitor.IsValid: {Valid} valid, {Checked - Valid} invalid ({(Checked == 0 ? 0 : 100.0 * Valid / Checked):F3}% valid); UF code outside 01-28: {UfOutOfRange}"));
        Console.WriteLine(string.Create(inv, $"SP/MG DV1 remainder 0: {SpMgDv1Rem0} (DV1=1: {SpMgDv1Rem0Dv1Is1}, DV1=0: {SpMgDv1Rem0Dv1Is0})"));
        Console.WriteLine(string.Create(inv, $"SP/MG DV2 remainder 0: {SpMgDv2Rem0} (DV2=1: {SpMgDv2Rem0Dv2Is1}, DV2=0: {SpMgDv2Rem0Dv2Is0})"));
        Console.WriteLine(string.Create(inv, $"other UFs DV1 remainder 0: {OtherDv1Rem0} (DV1=0: {OtherDv1Rem0Dv1Is0}, DV1=1: {OtherDv1Rem0Dv1Is1})"));
        Console.WriteLine(string.Create(inv, $"remainder 10 (DV1 or DV2): {Rem10} (DV=0: {Rem10DvIs0})"));
    }
}
