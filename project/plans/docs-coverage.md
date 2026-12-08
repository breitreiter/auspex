---
type: plan
title: Docs coverage — what an Exam is about and never touched
created: 2026-12-07
status: draft from one conversation (the user and Claude, 2026-12-07); decided only that it lands in Auspex; nothing built; six decisions open (end of file)
---

# Docs coverage

## The case

A product's setup instructions covered several languages. Nobody at the
company used one of them, so that page was never run and rotted for
years. The company learned of it from a customer: the agent followed the
page, it did not work, and the tokens were spent on junk.

Nothing unusual happened in the world. A path the instructions claimed
was never tried, and nothing said so. An Exam of those instructions with
Scenarios for three other languages would have reported well and been
silent about the fourth.

## What it is

A statement about the Exam, not about the agent or the docs. An Exam
that names a body of docs as its subject asserts something like "these
docs get an agent through setup". If its Tries never touched part of
those docs, the Exam does not show that for that part, and it is on the
author to improve the Exam (the user, 2026-12-07). Auspex says which
part; it recommends nothing (`axes.md`, decision 17).

It sits with what Auspex already says about itself: "cannot confirm",
"not yet graded", "the standard moved".

## It proves only the negative

A doc file no counted Try opened is certainly not covered. A file that
was opened is not thereby shown to work: an agent may open the PHP page
during a Ruby Stage. So the answer is a list of what was never touched,
and of what was, with the Tries that touched it. It is never a
percentage covered, and "covered" is not a word it uses.

## Two layers

**1. Read, from the Tries.** Deterministic, no model. For each file of
the docs the Exam names, the counted Tries whose actions opened it, by
Scenario and Configuration. A file with none is said. This alone would
have caught the case: no Try ever opened the page.

**2. Claimed, from an inventory.** What layer 1 cannot see is a file
that was read while a part of it was never exercised: one page with a
section per language. An agent reads the docs and writes an inventory:
each path the docs claim to support, a quote from the docs that claims
it, and the Scenario that exercises it or "none". The agent does the
reading, in the planning step of `skills/auspex-exam`, which already has
an inventory. Auspex does the bookkeeping:

- the inventory is a committed file beside the Exam, with a schema name
  and number, in no hash, like `predictions/` and `kept.json`;
- every quote must be found in the docs, as a judge's evidence is
  verified (whitespace removed from both), or the entry is refused;
- every Scenario it names must exist;
- it records the hash of the docs it was written against, and is said
  to be out of date when that moves.

How fine a "path" is (PHP, or PHP on each framework) is the agent's and
the author's judgment. Auspex checks the quote and the Scenario, never
the granularity.

Layer 1 first. It needs no model and no new file an author writes.

## What exists

- `surface.docs` in `exam.json` already names the docs under test, as
  globs over the paths the agent sees, and `surface.hosts` a docs site
  reached by URL.
- The friction rules already sort each Attempt's actions by surface
  part (`Friction/Friction.cs`, `Friction/Shell.cs`). Layer 1 is the
  inverse of that match: the declared files no action matched.
- `Exam/Tree.cs` lists a directory's files; a tree parameter or a
  Value's `files` is such a directory.
- A service can hand over what it was asked (`image.collect`), as
  `fixtures/tally` does.

## What is missing

- **From a glob to files.** `surface.docs` is patterns in the agent's
  paths. To say what was never opened Auspex needs the files
  themselves: which tree the pattern is over (the Fixture's `repo/`, a
  tree parameter, a Value's files) and where that tree sits for the
  agent.
- **A docs site.** For docs served over HTTP the agent's paths are
  URLs, and how a URL maps to a file of the tree is the service's
  business. The service's own request log is the better evidence, and
  nothing ingests `image.collect` evidence into an Attempt today; a bare
  run has none.
- **Reads the rules do not see.** A `grep -r` over the docs directory
  touches every file and opens none in the sense meant. What counts as
  opening a file needs a rule, with its own version as the friction
  rules have.

## Which Tries

The counted ones: `Bank.Of`, so never a Practice Try, a Stale one or an
Orphaned Attempt. Where an Axis sets the docs (`tern-docs`'s `docs`),
each Value's tree is answered apart, and a Value that supplies no docs
has nothing to answer.

## Rules it is built under

- The answer is JSON with a schema name and number, and the verb says
  what its exit codes mean (`remix.md`).
- Every number is computed once, in `Report/`; the viewer formats.
- A Scenario's key is written and read through `Scenarios`.

## Not this

Whether docs that once worked still work against today's package
registries is a different question: the world moved, and no part of a
Try's record did. It needs a run against the live world, which Auspex
does not make. Nothing here addresses it.

## Open

1. **The word.** `coverage` is the verb for how many Tries each
   Configuration has. This needs another, fixed in the vocabulary
   before any code. "Unread" for a file no counted Try opened is one
   candidate.
2. **Where it is said.** A verb of its own, a section of the report, or
   both. A line in `list` when part of the subject was never touched
   would be in keeping.
3. **Whether `surface.docs` is the declaration**, or the subject is
   named some other way. `surface` is optional and was written for
   friction; an Exam whose docs are a tree parameter may name none.
4. **What opening a file is**, for the rule: a read tool, `cat` and its
   kin, a URL fetched; and what a search over the directory counts as.
5. **Docs over HTTP**: read URLs from the agent's actions, or ingest
   the service's record into the Attempt.
6. **The inventory's file**: its name, its schema, and whether an entry
   may say "not covered, on purpose" with a reason, as `retired.json`
   carries one.
