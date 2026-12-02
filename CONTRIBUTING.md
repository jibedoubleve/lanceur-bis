# Contributing to Lanceur

## Workflow

- Every change starts from a GitHub issue.
- Work on a branch named `issue/N`, where `N` is the issue number (e.g. `issue/1546`).
- Pull requests are rebase-merged into `master`: every commit of the PR lands on `master` as is.

## Commit messages

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>(#<issue>): <Subject>
```

- `type` is one of `feat`, `fix`, `perf`, `refactor`, `docs`, `test`, `build`, `ci`, `chore`, `style`, `revert`.
- The scope is the issue number and is mandatory: `feat(#1521): Support new chart types`. Only the bots use another scope: `deps` for Renovate, `todo` for the TODO job of `on_push.yml`.

To amend an earlier commit of your branch, use `git commit --fixup <hash>`, then squash the fixups before merging with `git rebase -i --autosquash master`.

The [commit messages workflow](.github/workflows/commit_messages.yml) checks every commit of the PR: a PR containing a commit that doesn't follow the convention, or a leftover `fixup!` commit, can't be merged.

## Versioning

The version is computed by [GitVersion](https://gitversion.net/) ([`GitVersion.yml`](GitVersion.yml)) from the git tags and the commit messages. Between two tags, GitVersion applies **once** the strongest increment found in the commits since the last tag:

| Commit message | Increment |
|---|---|
| `feat:` / `feat(scope):` | minor |
| `fix:` / `perf:` | patch |
| `<type>!:` (breaking change) | major |
| anything else (`chore:`, `docs:`…) | patch |

Example, starting from the tag `3.15.0`:

| History | Version |
|---|---|
| `fix: …` | `3.15.1-beta.1` |
| then `feat: …` | `3.16.0-beta.1` |
| then `fix: …` | `3.16.0-beta.1` |
| tag `3.16.0` | `3.16.0` |
| then `chore: …` | `3.16.1-beta.1` |
| then `feat!: …` | `4.0.0-beta.1` |

On an `issue/N` branch, the label is the branch name (e.g. `3.16.0-alpha-issue.1546.1`).

`!` bumps the version to the next major (e.g. `4.0.0`). Use it only when a major version is intended: the commit messages check rejects it unless the PR carries the `breaking change` label.

[Renovate](renovate.json) PRs follow the convention (`chore(deps): Update …`).
