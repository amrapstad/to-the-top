#!/usr/bin/env python3
"""Epics: an idea too big for one PR, split into child issues. Standard library + the gh CLI.

  epic.py split PARENT     create the child issues from the parent's latest split proposal
                           (after the owner comments /split), link them as sub-issues, label
                           the ones that wait for others `blocked`, and start the spec of the rest
  epic.py closed ISSUE     after ISSUE was closed: remove its pipeline status labels, unblock parts whose
                           dependencies are now all done (and start their spec), and close the epic
                           when all its parts are done
  epic.py merged ISSUE PR  safety net after the agent's PR for ISSUE was merged: if ISSUE is still open
                           (the PR body lost its "Closes #N"), close it and do what `closed` does
  epic.py links ISSUE      print the issue's links as JSON: {"epic": N or null, "depends_on": [...]}
  epic.py context ISSUE    print what the spec writer must know about the issue's place in an epic
                           (markdown): new idea, a part of epic P (with P's spec and its parts' status),
                           or an epic that is already split

How the pieces know about each other (all stored on GitHub, re-read on every run):
- the parent's latest spec comment holds the split (a JSON block after <!-- split-proposal -->) and the
  Shared contracts every child follows;
- each child's body starts with hidden markers: <!-- epic: P --> and <!-- depends-on: A, B -->;
- the parent's <!-- epic-children --> comment maps the split to the issues it created;
- GitHub sub-issues give the owner the parent/child view and progress bar.
Uses GH_TOKEN; the repo comes from GITHUB_REPOSITORY or the current directory's remote.
"""
import functools
import json
import os
import re
import subprocess
import sys

SPEC_MARKER = "<!-- refined-spec -->"
SPLIT_MARKER = "<!-- split-proposal -->"
CHILDREN_MARKER = "<!-- epic-children -->"
EPIC_RE = re.compile(r"<!--\s*epic:\s*(\d+)\s*-->")
DEPENDS_RE = re.compile(r"<!--\s*depends-on:\s*([\d,\s#]*)-->")
JSON_BLOCK = re.compile(r"```json\s*(\{.*?\})\s*```", re.S)
VISUALS_RE = re.compile(r"###\s*Visuals\s*\n+\s*([^\n]+)")
MAX_CHILDREN = 8
MAX_DEPTH = 2          # epic -> parts -> (a too-big part split once more) -> parts; no deeper
# Labels that say where an open issue is in the pipeline. A closed issue's state says it all, so
# these are removed on close (`epic` stays: it says what kind of issue it was).
STATUS_LABELS = ("idea", "refining", "needs-approval", "needs-split", "approved", "art-generating",
                 "art-review", "art-approved", "planning", "backlog", "in-progress", "in-review",
                 "needs-human", "blocked")


# ---------------------------------------------------------------- gh helpers
@functools.lru_cache(maxsize=None)
def repo() -> str:
    if os.getenv("GITHUB_REPOSITORY"):
        return os.environ["GITHUB_REPOSITORY"]
    return gh("repo", "view", "--json", "nameWithOwner", "-q", ".nameWithOwner", with_repo=False).strip()


def gh(*args, input_text=None, with_repo=True, check=True) -> str:
    cmd = ["gh", *args] + (["--repo", repo()] if with_repo and args[0] in ("issue", "workflow", "label") else [])
    proc = subprocess.run(cmd, input=input_text, capture_output=True, text=True)
    if check and proc.returncode != 0:
        raise RuntimeError(f"{' '.join(cmd[:4])}... failed: {proc.stderr.strip()[-500:]}")
    return proc.stdout


def issue(number: int, fields="number,title,body,state,stateReason,labels,comments") -> dict:
    return json.loads(gh("issue", "view", str(number), "--json", fields))


def comment(number: int, body: str) -> None:
    gh("issue", "comment", str(number), "--body-file", "-", input_text=body)


def edit_labels(number: int, add=(), remove=()) -> None:
    args = ["issue", "edit", str(number)]
    for name in add:
        args += ["--add-label", name]
    for name in remove:
        args += ["--remove-label", name]
    gh(*args, check=False)          # a label that isn't on the issue is fine


def start_spec(number: int) -> None:
    """Starts refine.yml for an issue. A label set from a workflow never starts another workflow,
    but a workflow_dispatch does."""
    gh("workflow", "run", "refine.yml", "-f", f"issue={number}")


def links(body: str) -> dict:
    epic = EPIC_RE.search(body or "")
    deps = DEPENDS_RE.search(body or "")
    return {"epic": int(epic.group(1)) if epic else None,
            "depends_on": [int(d) for d in re.findall(r"\d+", deps.group(1))] if deps else []}


def depth(number: int, body: str | None = None) -> int:
    """0 for a top-level issue, 1 for a part of an epic, 2 for a part of a split part."""
    level, seen = 0, {number}
    epic = links(body if body is not None else issue(number, "body")["body"] or "")["epic"]
    while epic and epic not in seen and level < 5:
        level += 1
        seen.add(epic)
        epic = links(issue(epic, "body")["body"] or "")["epic"]
    return level


def latest(comments: list, marker: str) -> str | None:
    found = [c["body"] for c in comments if marker in (c.get("body") or "")]
    return found[-1] if found else None


def done(number: int) -> bool:
    """A dependency counts as done when it was closed as completed (a merged PR closes it that way)."""
    i = issue(number, "state,stateReason")
    return i["state"] == "CLOSED" and (i.get("stateReason") or "COMPLETED") == "COMPLETED"


# ---------------------------------------------------------------- split
def parse_split(spec: str) -> list:
    """The children from the JSON block after the split marker, validated."""
    after = spec.split(SPLIT_MARKER, 1)[1]
    m = JSON_BLOCK.search(after)
    if not m:
        raise ValueError("the split proposal has no ```json block")
    children = json.loads(m.group(1)).get("children")
    if not isinstance(children, list) or not 2 <= len(children) <= MAX_CHILDREN:
        raise ValueError(f"a split needs 2 to {MAX_CHILDREN} children")
    seen = set()
    for c in children:
        key, title, scope = c.get("key"), (c.get("title") or "").strip(), (c.get("scope") or "").strip()
        if not isinstance(key, int) or key in seen or not title or not scope:
            raise ValueError(f"each child needs a unique number 'key', a 'title' and a 'scope': {c}")
        deps = c.get("depends_on") or []
        if any(d not in seen for d in deps):
            raise ValueError(f"child {key} depends on {deps}: dependencies must be earlier children")
        c["depends_on"] = deps
        seen.add(key)
    return children


def child_body(parent: dict, child: dict, dep_numbers: list, visuals: str) -> str:
    lines = [f"<!-- epic: {parent['number']} -->"]
    if dep_numbers:
        lines.append(f"<!-- depends-on: {', '.join(str(d) for d in dep_numbers)} -->")
    lines += [f"**Part of #{parent['number']}: {parent['title']}.** The parent's spec has the overall design "
              "and the Shared contracts this part follows.", "",
              "### What do you want?", "", child["scope"], "",
              "### Visuals", "", visuals, ""]
    if dep_numbers:
        refs = ", ".join(f"#{d}" for d in dep_numbers)
        lines += [f"Depends on {refs}. This issue gets its spec automatically once "
                  f"{'that is' if len(dep_numbers) == 1 else 'those are'} merged, so it is planned against the real code.", ""]
    return "\n".join(lines)


def split(parent_number: int) -> None:
    parent = issue(parent_number)
    if latest(parent["comments"], CHILDREN_MARKER):
        comment(parent_number, "This issue was already split; its parts are listed above. To change the "
                               "design for the parts that haven't started, comment and `/refine`.")
        return
    if depth(parent_number, parent.get("body") or "") >= MAX_DEPTH:
        comment(parent_number, "This is already a part of a split part, so it can't be split again. Shrink "
                               "its scope instead (comment what to leave out, then `/refine`), or approve it as "
                               "one bigger PR.")
        return
    spec = latest(parent["comments"], SPEC_MARKER) or ""
    if SPLIT_MARKER not in spec:
        comment(parent_number, "The latest spec doesn't propose a split, so there is nothing to `/split`.")
        return
    try:
        children = parse_split(spec)
    except (ValueError, json.JSONDecodeError) as err:
        comment(parent_number, f"Could not read the split proposal: {err}. Comment `/refine` for a new spec.")
        raise SystemExit(1)
    m = VISUALS_RE.search(parent.get("body") or "")
    visuals = m.group(1).strip() if m else "Decide for me"
    area = [l["name"] for l in parent.get("labels") or [] if l["name"] in ("product", "pipeline")] or ["product"]
    numbers, created = {}, []
    for child in children:
        deps = [numbers[d] for d in child["depends_on"]]
        url = gh("issue", "create", "--title", child["title"], "--body-file", "-",
                 input_text=child_body(parent, child, deps, visuals)).strip().splitlines()[-1]
        number = int(url.rstrip("/").rsplit("/", 1)[1])
        numbers[child["key"]] = number
        created.append((child, number, deps))
        add_sub_issue(parent_number, number)
        # Issues created with the workflow's token start no workflow, so area-label.yml won't see
        # them: give each part its epic's area here.
        edit_labels(number, add=area + (["blocked"] if deps else []))
    table = ["| Part | Issue | Depends on | Status |", "|---|---|---|---|"]
    for child, number, deps in created:
        table.append(f"| {child['key']}. {child['title']} | #{number} | "
                     f"{', '.join(f'#{d}' for d in deps) or 'none'} | {'blocked' if deps else 'spec coming'} |")
    mapping = json.dumps({str(c['key']): n for c, n, _ in created})
    comment(parent_number, f"{CHILDREN_MARKER}\n<!-- epic-map: {mapping} -->\n## Split into {len(created)} parts\n\n"
                           + "\n".join(table) + "\n\n"
                           "Parts without dependencies get their spec now. A blocked part gets its spec when the "
                           "parts it depends on are merged. Each part is a normal issue: approve its spec, review its "
                           "PR. This issue closes by itself when every part is done.")
    edit_labels(parent_number, add=["epic"], remove=["needs-split", "needs-approval", "refining"])
    # A split part keeps its own <!-- epic: --> and <!-- depends-on: --> markers: parts that depended on
    # it now wait until all its new parts are done (it closes itself then, see close_epic_if_done).
    for child, number, deps in created:
        if not deps:
            start_spec(number)
    print(f"split #{parent_number} into " + ", ".join(f"#{n}" for _, n, _ in created))


def add_sub_issue(parent: int, child: int) -> None:
    """Links the child as a GitHub sub-issue (parent/child view, progress bar). Best effort: the
    markers in the child's body are what the pipeline relies on."""
    child_id = gh("api", f"repos/{repo()}/issues/{child}", "--jq", ".id", with_repo=False).strip()
    out = subprocess.run(["gh", "api", "-X", "POST", f"repos/{repo()}/issues/{parent}/sub_issues",
                          "-F", f"sub_issue_id={child_id}"], capture_output=True, text=True)
    if out.returncode != 0:
        print(f"warning: could not link #{child} as a sub-issue of #{parent}: {out.stderr.strip()[-200:]}")


# ---------------------------------------------------------------- closed
def closed(number: int) -> None:
    closed_issue = issue(number, "number,title,body,state,stateReason,labels")
    stale = [l["name"] for l in closed_issue.get("labels") or [] if l["name"] in STATUS_LABELS]
    if stale:
        edit_labels(number, remove=stale)
    epic = links(closed_issue.get("body") or "")["epic"]
    if not done(number):
        if epic:
            comment(epic, f"#{number} was closed without being completed. Parts that depend on it stay "
                          "blocked: edit their `depends-on` line, or close them.")
        return
    blocked = json.loads(gh("issue", "list", "--label", "blocked", "--state", "open",
                            "--json", "number,body", "--limit", "200"))
    for b in blocked:
        deps = links(b.get("body") or "")["depends_on"]
        if number not in deps:
            continue
        waiting = [d for d in deps if d != number and not done(d)]
        if waiting:
            comment(b["number"], f"#{number} is done; still waiting for {', '.join(f'#{d}' for d in waiting)}.")
            continue
        edit_labels(b["number"], remove=["blocked"])
        comment(b["number"], f"Unblocked: #{number} is merged. Writing the spec now, against the code on `main`.")
        start_spec(b["number"])
    if epic:
        close_epic_if_done(epic)


def close_epic_if_done(epic: int) -> None:
    parent = issue(epic, "number,state,comments")
    if parent["state"] != "OPEN":
        return
    note = latest(parent["comments"], CHILDREN_MARKER) or ""
    m = re.search(r"<!--\s*epic-map:\s*(\{.*?\})\s*-->", note)
    if not m:
        return
    parts = sorted(json.loads(m.group(1)).values())
    open_parts = [p for p in parts if issue(p, "state")["state"] == "OPEN"]
    if open_parts:
        return
    comment(epic, "All parts are done: " + ", ".join(f"#{p}" for p in parts) + ". Closing this epic.")
    gh("issue", "close", str(epic), "--reason", "completed")
    # A close made with the workflow's token doesn't start workflows, so handle this close here: it
    # unblocks parts that waited for this (split) part, and may finish the epic above it.
    closed(epic)


# ---------------------------------------------------------------- context for the spec writer
def parts_status(parent: dict) -> list:
    note = latest(parent["comments"], CHILDREN_MARKER) or ""
    m = re.search(r"<!--\s*epic-map:\s*(\{.*?\})\s*-->", note)
    rows = []
    for key, number in sorted(json.loads(m.group(1)).items(), key=lambda kv: int(kv[0])) if m else []:
        i = issue(number, "number,title,state,stateReason,labels")
        state = ("done (merged)" if i["state"] == "CLOSED" and (i.get("stateReason") or "COMPLETED") == "COMPLETED"
                 else "closed, not done" if i["state"] == "CLOSED"
                 else "open: " + (", ".join(l["name"] for l in i["labels"]) or "no label"))
        notes = f".agent/notes/issue-{number}.md"
        rows.append(f"- Part {key}: #{number} {i['title']}: {state}"
                    + (f" (implementation notes: {notes})" if os.path.exists(notes) else ""))
    return rows


def grandparent_spec(parent: dict) -> list:
    """For a part of a split part: the top epic's spec too, whose contracts still apply."""
    top = links(parent.get("body") or "")["epic"]
    if not top:
        return []
    t = issue(top, "number,title,comments")
    return ["", f"## The top epic's latest spec (#{top}: {t['title']}); its Shared contracts apply too", "",
            latest(t["comments"], SPEC_MARKER) or "(no spec)"]


def context(number: int) -> str:
    me = issue(number, "number,title,body,comments,labels")
    link = links(me.get("body") or "")
    if latest(me["comments"], CHILDREN_MARKER):
        return "\n".join([
            f"# Issue #{number} is an EPIC that is already split into parts", "",
            "Don't propose a new split and don't write the generate-art marker: the parts exist. Write an",
            "updated epic spec: keep the split table as it is, and update **Shared contracts** with what the",
            "owner asked for, listing what changed under a **Contract changes** heading. Parts that haven't",
            "got their spec yet will follow it; parts already done keep their code.",
            "", "## Parts", *parts_status(me)])
    if link["epic"]:
        parent = issue(link["epic"], "number,title,body,comments,labels")
        spec = latest(parent["comments"], SPEC_MARKER) or "(the parent has no spec)"
        deps = ", ".join(f"#{d}" for d in link["depends_on"]) or "none"
        return "\n".join([
            f"# Issue #{number} is a PART of epic #{parent['number']}: {parent['title']}", "",
            f"Depends on: {deps}. Parts it depends on are merged: their code is on main; read it.", "",
            "Write a normal spec for THIS part only (its scope is in its body). Rules:",
            "- Follow the epic spec's **Shared contracts** exactly (names, signatures, events, layers,",
            "  Animator parameters, folders). If the code on main already differs from a contract, the code",
            "  wins: say so under a **Contract changes** heading so later parts follow the real names.",
            ("- If this part is still too big for one PR (Size L), you may propose a split exactly as for a new\n"
             "  idea (Shared contracts that extend the epic's, and the split). Its parts can't be split again."
             if depth(number, me.get("body") or "") < MAX_DEPTH else
             "- Never propose a split: this is already a part of a split part. If it still looks too big, say\n"
             "  so under Open questions and suggest what to leave out."),
            "- Put the line \"Part of #" + str(parent['number']) + ".\" right under the spec's heading.",
            "", "## Parts of the epic", *parts_status(parent),
            "", f"## The epic's latest spec (#{parent['number']})", "", spec, *grandparent_spec(parent)])
    return (f"# Issue #{number} is a new idea\n\nIf it is too big for one PR (Size L), propose a split as "
            "described in the prompt, unless the owner said not to split it.\n")


def merged(number: int, pr: int) -> None:
    closed_issue = issue(number, "state,labels")
    if closed_issue["state"] != "OPEN":
        # The `closed` job does the rest. Clearing status labels again is harmless and covers a
        # `closed` run that GitHub cancelled before it started.
        stale = [l["name"] for l in closed_issue.get("labels") or [] if l["name"] in STATUS_LABELS]
        if stale:
            edit_labels(number, remove=stale)
        print(f"#{number} is already closed; the `closed` job handles the rest.")
        return
    comment(number, f"PR #{pr} for this issue was merged, but it didn't close the issue (its description "
                    "had no `Closes #N`), so it's closed now.")
    gh("issue", "close", str(number), "--reason", "completed")
    closed(number)          # a close made with the workflow's token starts no workflow


def main():
    if len(sys.argv) == 4 and sys.argv[1] == "merged" and sys.argv[2].isdigit() and sys.argv[3].isdigit():
        merged(int(sys.argv[2]), int(sys.argv[3]))
        return
    if len(sys.argv) != 3 or sys.argv[1] not in ("split", "closed", "links", "context") or not sys.argv[2].isdigit():
        sys.exit(__doc__)
    cmd, number = sys.argv[1], int(sys.argv[2])
    if cmd == "split":
        split(number)
    elif cmd == "closed":
        closed(number)
    elif cmd == "context":
        print(context(number))
    else:
        print(json.dumps(links(issue(number, "body")["body"] or "")))


if __name__ == "__main__":
    main()
