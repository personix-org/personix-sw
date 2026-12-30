# Personix SW

Software implementation of Personix — a decentralized reputation and
identity system. Monorepo, .NET 11.

## What it is

Personix lets participants make verifiable statements about identity and
reputation across a network — claims (issuer → subject), their verification,
delegation via policy, and multi-signature. No central authority.

## Monorepo

One codebase runs in two modes:

- **real node** + UI — switched through the Aspire orchestrator
- **network simulation** — N nodes in a single process, driven as tests over
  a simulated internet, Tor, and clock (`Personix.Environment`)

## Status

Solution skeleton only. Filled in feature by feature.

## Layout

- `src/Personix.Domain` — domain model
- `src/Personix.Application` — application logic
- `src/Personix.Infrastructure` / `Persistence` — infrastructure, persistence
- `src/Personix.WebApi.Common` — node core
- `src/Personix.Ui` — Blazor UI
- `src/Personix.Orchestrator` — Aspire orchestration (node / simulation)
- `test/Personix.Environment` — simulated internet / Tor / clock
- `test/Personix.Simulation.Tests` — network-as-tests

## License

[MIT](LICENSE) © Personix
