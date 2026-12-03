# 2026-12 maintainer improvements — status

Plan: the 2026-12-03 maintainer review (score 7/10, evaluated at `bb56651`). The partial
`chore: checkpoint after milestone 10` commit (`ba1f023`) was reviewed: its direction for P1-1 was
kept, and its defects (62-50 never decoded as a template, no charset check on 62-50..99, validator
and decoder disagreeing, six red tests) were fixed forward.

| Item | Status | Tests |
|---|---|---|
| P1-1 Pix EMV interoperability | DONE | `PixInteropTests` (5 external payloads, field assertions, builder, parse-side limits); `PixPayloadTests.Punctuated_Names_Are_Accepted`, updated `Malformed_Payloads_Fail_With_The_Expected_Message`, `Unreserved_Templates_Require_A_Valid_Id_And_The_Pix_Gui` |
| P1-2 CNH / Título de Eleitor oracles | NOT STARTED | |
| P1-3 Packaging | NOT STARTED | |
| P2-4 README commands and executable README tests | NOT STARTED | |
| P2-5 Non-throwing parse with reasons | NOT STARTED | |
| P2-6 Inscrição Estadual | NOT STARTED | |
| P2-7 ChaveAcesso and CNS | NOT STARTED | |
| P2-8 EF Core, TypeConverter, OpenAPI | NOT STARTED | |
| P2-9 Pix text truncation policy | NOT STARTED | |
| P3-10 CI hardening | NOT STARTED | |
| P3-11 TelefoneBr non-geographic numbers | NOT STARTED | |
| P3-12 LGPD-safe exception messages | NOT STARTED | |
