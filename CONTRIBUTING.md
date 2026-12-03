# Contributing to Lanceur

## Workflow

- Every change starts from a GitHub issue and is done on a branch `issue/N`, rebase-merged into `master` through a PR.
- Branches, versions and tags: see [Branching policy](https://github.com/jibedoubleve/lanceur-bis/wiki/branching_policy).

## Commit messages

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>(#<issue>): <Subject>
```

- `type` is one of `feat`, `fix`, `perf`, `refactor`, `docs`, `test`, `build`, `ci`, `chore`, `style`, `revert`.
- The scope is the issue number and is mandatory: `feat(#1521): Support new chart types`. Only the bots use another scope: `deps` for Renovate, `todo` for the TODO job of `on_push.yml`.

To amend an earlier commit of your branch, use `git commit --fixup <hash>`, then squash the fixups before merging with `git rebase -i --autosquash master`.

The [commit messages workflow](.github/workflows/commit_messages.yml) checks every commit of the PR: a PR containing a commit that doesn't follow the convention, or a leftover `fixup!` commit, can't be merged.

[Renovate](renovate.json) PRs follow the convention (`chore(deps): Update …`).

The commit messages drive the version number: see [How the version is computed](https://github.com/jibedoubleve/lanceur-bis/wiki/branching_policy#how-the-version-is-computed).

## Releases

See the wiki:

- [Release new version](https://github.com/jibedoubleve/lanceur-bis/wiki/how_to_release): tag, draft, publication and WinGet, release notes and labels
- [Release hotfix](https://github.com/jibedoubleve/lanceur-bis/wiki/how_to_hotfix)
