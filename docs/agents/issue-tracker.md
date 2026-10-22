# Issue tracker: Linear

Issues and specs for this repo are tracked privately in Linear, in team **Personal Projects**, project **ComGate NuGet Package**. Use the Linear MCP tools for all operations.

The repository is public; Linear is not. Every issue title and body must still be safe to publish: no customer names, customer projects, credentials, or merchant data. Issue titles end up in public branch names.

## Conventions

- **Create an issue**: `save_issue` with team `Personal Projects` and project `ComGate NuGet Package`. New issues go to status **Backlog**; only the maintainer moves them to **Todo**.
- **Read an issue**: `get_issue` with the identifier (e.g. `P-12`), then `list_comments` for the discussion.
- **List issues**: `list_issues` with project `ComGate NuGet Package`, filtered by `state` and `label` as needed.
- **Comment on an issue**: `save_comment`.
- **Apply / remove labels**: `save_issue` with the updated label set. See `triage-labels.md` for the label vocabulary.
- **Close**: set status **Done** (or **Canceled** for won't-fix) with `save_issue`, after a closing comment.
- Don't set the **Model** label group.

## Branches and pull requests

- Work on a branch named exactly the issue's `gitBranchName` as Linear returns it (e.g. `feature/p-12-create-and-status-payment`). Don't invent branch names.
- Open a pull request into `main` with `Fixes P-12` in its description. The Linear GitHub integration moves the issue to In Progress / In Review / Done; don't duplicate those status changes by hand.

## GitHub Issues

The public repository's GitHub Issues are only for reports from package users. Skills don't use them as the tracker. A user report worth acting on is copied into a Linear issue by hand.

## When a skill says "publish to the issue tracker"

Create a Linear issue in project `ComGate NuGet Package`, status Backlog.

## When a skill says "fetch the relevant ticket"

Run `get_issue` with the identifier, plus `list_comments`.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a Linear issue holding the Notes / Decisions-so-far / Fog body.
- **Child ticket**: a sub-issue of the map (`save_issue` with `parentId` set to the map). Put the ticket type (`research` / `prototype` / `grilling` / `task`) at the top of the body.
- **Blocking**: Linear's native "blocked by" relation between issues. A ticket is unblocked when every blocker is Done or Canceled.
- **Frontier query**: `list_issues` with `parentId` set to the map, keep open children with no open blocker and no assignee; first in map order wins.
- **Claim**: assign the ticket to the maintainer (`me`) and set status In Progress, as the session's first write.
- **Resolve**: `save_comment` with the answer, set status Done, then append a context pointer (gist + issue identifier) to the map's Decisions-so-far.
