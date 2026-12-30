# Personix SW

Software implementation of Personix — a decentralized reputation and
identity system. Monorepo, .NET 11.

## What it is

Personix lets participants make verifiable statements about identity and
reputation across a network — claims (issuer → subject), their verification,
delegation via policy, and multi-signature. No central authority.

## Monorepo

One codebase is meant to run in two modes:

- **network simulation** — N nodes in a single process, driven as tests over
  a simulated Tor network and clock (`Personix.Environment`)
- **real node** — the same node core over real Tor, not built yet

## Status

Early work in progress. What runs today:

- many nodes in one process over a simulated Tor network and a tick-driven clock
- onion addresses derived from each node's own key
- signed packets: forged senders and altered packets are dropped
- request and reply between nodes, with the reply on the next tick

What does not exist yet: reputation, verifier selection, the cost of publishing, replay protection, rate limiting and authorization. Several pipeline steps are placeholders marked `TODO`.

## Simulation plan

The [whitepaper](https://doi.org/10.5281/zenodo.20366216) makes claims nobody has tested. The simulation tries to break them, and the results will be published either way.

| Claim | Attack |
|---|---|
| Fake identities do not pay off (10.2) | one attacker builds reputation for hundreds of identities |
| Colluding groups lose their weight (10.3) | a cartel praises itself and attacks an honest member |
| Verifiers cannot be picked or bribed in advance (5.2, 10.4) | an attacker controls a growing share of verifiers |
| Radical claims are expensive, not silenced (5.4) | a true complaint that most people do not believe |
| People with little money can still speak (13.1) | a justified complaint from a poor participant |

## Layout

- `src/Personix.Domain` — domain model
- `src/Personix.Application` — application logic
- `src/Personix.Networking` — packets, onion addresses, signatures
- `src/Personix.Infrastructure` / `Persistence` — infrastructure, persistence
- `src/Personix.WebApi.Common` — node core
- `src/Plugins` — plugin contracts
- `testsupport/Personix.Environment` — simulated Tor network, clock and node host
- `test/Personix.Simulation.Tests` — network-as-tests
