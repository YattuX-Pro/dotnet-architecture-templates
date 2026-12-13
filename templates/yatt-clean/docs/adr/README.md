# Architecture decision records

Significant design decisions are recorded as ADRs: the context, the options considered, the decision and its consequences. An accepted ADR is not edited to change its decision; a new ADR supersedes it.

| ADR | Title | Status |
| --- | --- | --- |
| [0001](0001-in-house-mediator.md) | Use an in-house mediator instead of a mediator library | Accepted |
| [0002](0002-exceptions-mapped-to-problem-details.md) | Signal expected failures with exceptions mapped to ProblemDetails | Accepted |
| [0003](0003-identity-in-a-dedicated-project.md) | Manage accounts with ASP.NET Core Identity in a dedicated project | Accepted |

To record a decision, copy [0000-template.md](0000-template.md) to `NNNN-short-title.md` with the next number, fill it in, and add it to this table in the same pull request as the change it describes.
