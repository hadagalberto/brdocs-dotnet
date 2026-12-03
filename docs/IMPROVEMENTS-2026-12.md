# 2026-12 maintainer improvements — status

Plan: the 2026-12-03 maintainer review (score 7/10, evaluated at `bb56651`). The partial
`chore: checkpoint after milestone 10` commit (`ba1f023`) was reviewed: its direction for P1-1 was
kept, and its defects (62-50 never decoded as a template, no charset check on 62-50..99, validator
and decoder disagreeing, six red tests) were fixed forward.

| Item | Status | Tests |
|---|---|---|
| P1-1 Pix EMV interoperability | DONE | `PixInteropTests` (5 external payloads, field assertions, builder, parse-side limits); `PixPayloadTests.Punctuated_Names_Are_Accepted`, updated `Malformed_Payloads_Fail_With_The_Expected_Message`, `Unreserved_Templates_Require_A_Valid_Id_And_The_Pix_Gui` |
| P1-2 CNH / Título de Eleitor oracles | DONE — títulos: `tools/VerifyTitulosTse` run on the TSE 2024 and 2022 candidate files (493,181 títulos, 100% valid; SP/MG remainder-0 rows all carry DV 1), recorded in `docs/verification.md`. CNH: no primary source exists, so the plan's fallback was implemented — opt-in `CnhCheckDigitRule` (`Denatran2002WithDecrement` default, `NoDecrement`), XML-doc and README footnote stating the rule is unverified | `TituloEleitorTests.Disputed_Branch_Vectors` (15 hand-derived vectors), `Disputed_Branch_Alternatives_Are_Rejected`; `CnhTests.Decrement_Branch_Vectors`, `NoDecrement_Rule_Accepts_13479252001`, `Both_Rules_Agree_Outside_The_Disputed_Branch` |
| P1-3 Packaging | NOT STARTED | |
| P2-4 README commands and executable README tests | NOT STARTED | |
| P2-5 Non-throwing parse with reasons | NOT STARTED | |
| P2-6 Inscrição Estadual | PARTIAL — all 27 SEFAZ algorithms, `ISENTO`, masks, DataAnnotations/FluentValidation/JSON integrations are done; every UF has ≥2 valid and ≥2 mutation vectors, but AM and MS have no published worked example (both vectors hand-derived from the SINTEGRA formula, arithmetic in comments), TO's 9-digit form has no official source, and GO's SEFAZ roteiro could only be read through a summary. Six documented disagreements with DocsBRValidator 1.4.2 (GO, MS, PA, PE, RR, TO), each pinned with the SINTEGRA/SEFAZ source where one exists | `InscricaoEstadualTests`, `InscricaoEstadualDifferentialTests` (DocsBRValidator 1.4.2), allocation, attribute, rule and converter tests |
| P2-7 ChaveAcesso and CNS | PARTIAL — `ChaveAcesso` (incl. alphanumeric issuer CNPJ per NT Conjunta 2025.001) and `Cns` with all integrations are done. Only one chave is an official published example (the MOC 7.00 worked DV example); the other eight are synthetic, because this repository does not commit real companies' documents; their DVs come from an independent script transcribing the MOC rule and were cross-checked with erpbrasil.base 2.5.1. The CNS rule source is the ANS SIB-XML algorithm document (not a DATASUS page), cross-checked with validate-docbr 2.0.1. A `000`+CPF issuer is accepted for any model/série (documented leniency; erpbrasil limits it to séries 910–969) | `ChaveAcessoTests`, `CnsTests`, coverage tests in the integration projects |
| P2-8 EF Core, TypeConverter, OpenAPI | NOT STARTED | |
| P2-9 Pix text truncation policy | NOT STARTED | |
| P3-10 CI hardening | NOT STARTED | |
| P3-11 TelefoneBr non-geographic numbers | NOT STARTED | |
| P3-12 LGPD-safe exception messages | NOT STARTED | |
