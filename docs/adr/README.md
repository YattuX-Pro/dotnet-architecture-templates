# Architecture decision records

Decisions about the `Yatt.Templates` package and this repository are recorded as ADRs: the context, the options considered, the decision and its consequences. Decisions about the architecture of a generated solution live in each template under `templates/<short name>/docs/adr/`.

An accepted ADR is not edited to change its decision; a new ADR supersedes it.

| ADR | Title | Status |
| --- | --- | --- |
| [0001](0001-distribute-as-dotnet-new-template.md) | Distribute the solution as a `dotnet new` template package | Accepted, layout superseded by 0002 |
| [0002](0002-one-package-several-architecture-templates.md) | Ship several architecture templates in one package | Accepted |

To record a decision, copy [0000-template.md](0000-template.md) to `NNNN-short-title.md` with the next number, fill it in, and add it to this table in the same pull request as the change it describes.
