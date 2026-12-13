# Security policy

## Supported versions

Security fixes are released for the latest published version of the `Yatt.Templates` package only. Update with `dotnet new update` to get them.

| Version | Supported |
| --- | --- |
| Latest 1.x release | Yes |
| Older releases | No |

A solution generated from a template belongs to you once it is created: a fix in a later template version does not change it. Each release note describes the change so you can apply it to your own solution.

## Reporting a vulnerability

**Do not open a public issue, discussion or pull request for a security problem.**

Report it privately through GitHub: open the [Security tab](https://github.com/YattuX-Pro/dotnet-architecture-templates/security) of the repository and choose **Report a vulnerability**. Only the maintainer can see the report.

If you cannot use GitHub reporting, email the maintainer at <yattara.pro@gmail.com> (or <fabid.net@gmail.com> if you get no answer), with "Security" in the subject.

Please include:

- the template (`yatt-clean`, `yatt-vsa`, `yatt-modulith`) and the package version;
- the affected file or feature (for example JWT validation, authorization policies, rate limiting, a Dockerfile);
- the steps to reproduce, and what an attacker could do.

## What to expect

- An acknowledgement within 7 days.
- An assessment and, when the report is confirmed, a planned fix and release date.
- A GitHub security advisory published with the fixed release. You are credited unless you prefer not to be.

## Scope

In scope: the code and configuration produced by the templates (authentication, authorization, error handling that could leak data, default settings, Docker images, CI workflows) and the packaging of `Yatt.Templates`.

Out of scope: vulnerabilities in .NET, ASP.NET Core, EF Core or other third-party packages (report them to their maintainers; Dependabot keeps the templates' versions up to date), and changes you made to a generated solution.
