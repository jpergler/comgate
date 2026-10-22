# Triage Labels

The skills speak in terms of canonical triage roles. This file maps those roles to what this repo's Linear project actually uses: some roles are statuses, some are labels.

| Role in mattpocock/skills | In Linear | Meaning |
| --- | --- | --- |
| `bug` | label **Bug** | Something is broken |
| `enhancement` | label **Feature** (new capability) or **Improvement** (better existing capability) | New feature or improvement |
| `needs-triage` | status **Backlog** | Not evaluated yet; not decided that it will be done |
| `needs-info` | label **Waiting for info** | Waiting on the reporter for more information |
| `ready-for-agent` | status **Todo** + label **Ready › For Agent** | Fully specified, ready for an AFK agent |
| `ready-for-human` | status **Todo** + label **Ready › For Human** | Requires the maintainer (judgment, access, manual steps) |
| `wontfix` | status **Canceled** | Will not be actioned |

**Ready** is a single-select label group with the members **For Agent** and **For Human**. Labels that don't exist yet (Waiting for info, the Ready group) are created in team Personal Projects the first time they're needed.

The maintainer decides what moves from Backlog to Todo. Triage may recommend it but doesn't do it unasked.
