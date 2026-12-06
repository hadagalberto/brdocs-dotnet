# Verification against real-world data

This page records one-off verification runs against official open data. The runs print aggregate
counts only; no document number was committed, logged or kept (the downloaded archives were
deleted after each run).

## Título de Eleitor — TSE candidate files (2026-12-03)

Tool: [`tools/VerifyTitulosTse`](../tools/VerifyTitulosTse/Program.cs), run with
`dotnet run -c Release --project tools/VerifyTitulosTse -- <year>`. It downloads the TSE open-data
file `consulta_cand_<year>.zip` (portal: <https://dadosabertos.tse.jus.br>, dataset "Candidatos"),
reads the consolidated `consulta_cand_<year>_BRASIL.csv`, column `NR_TITULO_ELEITORAL_CANDIDATO`,
and runs `TituloEleitor.IsValid` over every row. Independently of the library, it also recomputes
the two weighted sums (weights 2–9 for DV1 and 7, 8, 9 over UF + DV1 for DV2) and counts which DV the
issued títulos actually carry in each disputed branch. To run the same analysis offline, supply a
local CSV or ZIP. The tests use a synthetic CSV.

```shell
dotnet run -c Release --project tools/VerifyTitulosTse -- --file ./synthetic.csv
```

| Dataset | Year | URL | Rows | Sentinel/non-numeric | Checked (12 digits) | Valid | Invalid |
|---|---|---|---|---|---|---|---|
| Candidatos (municipal elections) | 2024 | <https://cdn.tse.jus.br/estatistica/sead/odsele/consulta_cand/consulta_cand_2024.zip> | 463,935 | 47 | 463,888 | 463,888 (100.000%) | 0 |
| Candidatos (general elections) | 2022 | <https://cdn.tse.jus.br/estatistica/sead/odsele/consulta_cand/consulta_cand_2022.zip> | 29,322 | 29 | 29,293 | 29,293 (100.000%) | 0 |

No value had 13 digits or fewer than 12 digits, and every UF code was in 01–28.

### Disputed branches (counted by the tool, not by the library)

| Branch | 2024 | 2022 | Conclusion |
|---|---|---|---|
| SP/MG (UF 01/02), DV1 remainder 0 | 13,863 rows: DV1 = 1 in 13,863, DV1 = 0 in 0 | 569 rows: DV1 = 1 in 569, DV1 = 0 in 0 | remainder 0 gives **1** for SP and MG |
| SP/MG, DV2 remainder 0 | 13,656 rows: DV2 = 1 in all | 613 rows: DV2 = 1 in all | the SP/MG exception also applies to DV2 |
| Other UFs, DV1 remainder 0 | 28,363 rows: DV1 = 0 in all | 2,109 rows: DV1 = 0 in all | remainder 0 gives 0 elsewhere |
| Remainder 10 (DV1 or DV2) | 78,039 DVs: all 0 | 4,955 DVs: all 0 | remainder 10 gives 0 |

This confirms the rule implemented by `TituloEleitor` (`0 => ufCode is 1 or 2 ? 1 : 0`,
`10 => 0`). It contradicts the SP/MG handling of Caelum.Stella.CSharp 1.4.7 and DocsBRValidator
1.4.2 (for example Stella accepts `3393 5875 02 05`, whose DV1 remainder is 0 in Minas Gerais):
a library that applied their rule would reject roughly 14,000 of the 464,000 títulos above.
The synthetic vectors in `TituloEleitorTests.Disputed_Branch_Vectors` are pinned to this result.

## CNH — no public dataset

No official open dataset of CNH registration numbers exists (they are personal data under the
LGPD), and no SENATRAN/Detran publication of the check-digit weights was found: Resolução CONTRAN
nº 886/2021 and nº 1.020/2025 fix only the layout. See `Cnh` and `CnhCheckDigitRule` for how the
disputed "decrement" branch is handled.
