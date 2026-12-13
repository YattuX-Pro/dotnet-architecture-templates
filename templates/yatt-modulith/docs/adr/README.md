# Architecture decision records

Significant design decisions are recorded as ADRs: the context, the options considered, the decision and its consequences. An accepted ADR is not edited to change its decision; a new ADR supersedes it.

| ADR | Title | Status |
| --- | --- | --- |
| [0001](0001-modular-monolith-with-contracts.md) | Split the monolith into modules that talk through contracts and own their schema | Accepted |
| [0002](0002-exceptions-mapped-to-problem-details.md) | Signal expected failures with exceptions mapped to ProblemDetails | Accepted |
| [0003](0003-production-defaults.md) | Ship security, observability and schema migrations as defaults | Accepted |
| [0004](0004-integration-events-with-outbox.md) | Communicate asynchronously between modules with integration events, an outbox and an inbox | Accepted |
| [0005](0005-one-type-per-file-in-slices.md) | One type per file inside a slice | Accepted |
| [0006](0006-identity-provider-in-one-place.md) | Keep identity provider specifics in one place | Accepted |

To record a decision, copy [0000-template.md](0000-template.md) to `NNNN-short-title.md` with the next number, fill it in, and add it to this table in the same pull request as the change it describes.
