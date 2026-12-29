---
type: todo
title: Loose ends
created: 2026-09-17
---

# Loose ends

Small things worth doing that are not worth a plan. An entry here is a
reminder with enough context to start from, not a design.

## What is next, in three cuts (the user, 2026-12-12)

The chunks below are still the map. This is the order. The first cut is
to be tied up by the end of Sunday 2026-12-13, with time left over to
run the demo Exams again and publish them; if it lands early, pick at
the second.

**This weekend, before more Exams run.**
- [x] the review of `auspex check`, record scripts and the compressed
  setup by a second reader, and its fixes (2026-12-12)
- [x] issue 24 fixed and closed (2026-12-12)
- [x] the user types one key into `auspex setup` at a real terminal
  (`auspex setup <NAME>`, Enter alone to skip): done by the user, and it
  worked (2026-12-17). Its text has changed since; not every wording is
  walked again
- [x] friction retired into Checks, step 1
  (`plans/friction-to-checks.md`; this session's since 2026-12-12, the
  other having been cleared): the user chose the summed measure as well
  as each Check, and quality Checks held is computed (`configurations/5`)
- [x] the Try's row in `compare` (chunk 5; 2026-12-12: `checks` on
  each Try, every Check that did not pass and every observation)
- [x] the viewer showing the quality measure (2026-12-12, where a
  quality Check is asked)
- [x] step 1 of the friction plan reviewed by the user (2026-12-13) and
  step 2's count on `tool_args` built
- [x] step 3 of the friction plan (2026-12-13): the suggested Checks,
  the two Exams' `surface` ported as observations
- [x] step 4 of the friction plan (2026-12-13): friction removed
  (0.9.0), the viewer's Stage page, script and styles with it
- [x] the viewer redeployed (v11) without friction, on the user's go (live by the walk of 2026-12-17).
  Trialled without `--push` on 2026-12-17, both Exams public under
  `--sign-in`: it builds and both pages answer. Two things had to be
  fixed first: an `agent-onboarding` Try whose agent printed its env, and
  so the local gateway's address (moved to
  `/srv/aiwork/proctor-private/bank-archive/`, replaced on imp), and
  Harbor taking a supabase alpha (`--prerelease disallow`)
- [x] `tern-docs`' Analysis rewritten (2026-12-14, under 0.10.0)
- [x] steps 1 to 4 of `docs/agent.md` walked cold by an agent
  (2026-12-12, a clean clone built from source; the agent's half of
  step 2, steps 3 and 4 read). Step 1 worked as written. Fixed from it:
  the OpenAI fallback still said "add the provider in setup"; the
  `harbor.nb` line pointed at a step that never uses it; no
  `auspex-view` for a source build; the functions do not outlast an
  agent's shell; "one job of N stages" in `run` and `list`. Left: `setup
  --help` prints the general usage; `summary.md` reads "nb on Mock mock"
  and lacks a blank line before "How this was counted" (both fixed
  2026-12-17: a verb's `--help` is its own, the model said once, the
  blank line kept); the installer route and a real key were not exercised
- [x] "A bare gateway hostname does not resolve for a musl agent"
  (2026-12-12): `run` warns when an agent's host is a name with no dot
  (`HarborRun.DotlessWarning`). Seen under Docker; not measured again on
  podman, so it is a warning and says "can"
- [ ] "Drop the pasta AppArmor workaround": checked 2026-12-12 on
  Ubuntu 26.04.1. The update on offer (passt
  `0.0~git20260120.386b5f5-1ubuntu0.1`) fixes another bug (LP#2165771)
  and carries no signal rule, so §6 of `docs/podman.md` still stands.
  Nothing to do until LP#2154379 ships
- [ ] buffer: `tern-docs` and `agent-onboarding` run again and
  published, which needs the first item of the next cut

**Prepped, to jump on when it gets real.** Someone asks to see a
report, and the answer cannot be "in a week".
- [x] both public Exams publish cleanly (2026-12-12: a trial publish
  of each to a scratch root works. `agent-onboarding`'s 24 Sonnet Tries
  are kept across the setup hook's change, for the Sonnet Configurations
  only (`kept.json`); both Exams are built (`built.json`). Left as they
  are: the 18 Tries under keys no longer declared and the 24 older qwen
  Tries, Stale and replaced; `tern-docs`'s Predictions say the standard
  changed since they were pinned, which is true)
- [x] one redeploy of the hosted viewer (2026-12-13: v10, `--sign-in`,
  both Exams public, as v9 was)
- [ ] `deploy.sh --root`, for an Exam in a root of its own
- [ ] a walk of the public site before each publish ("A Playwright
  walk"). Headless Chrome over an export reads every page from its
  file, which is most of it
- [ ] "Share by link": the key and its docs
- [ ] the runs that wait only on an agreed spend: Codex on
  `agent-onboarding`, Sonnet on `nb-changes`, Laguna on imp

**Deferred until there is time to plan.**
- the viewer's layouts (chunk 7: Configurations across Scenarios, the
  Stages and Configurations sections, how roles are explained, the
  every-pair page, the sign-in and key pages)
- "Keep the model's endpoint and key out of the agent's reach"; #9
- a follow-up turn for a vendor's agent; #8
- a showcase in place of `tern-docs`; "An Exam on writing Exams, built
  fresh"; "A dialog that rewrites an Exam's prose"; "An agent told to
  get out"; "Does a pinned vendor agent change behaviour at the same
  version?"
- shipping (chunk 11): CI, a dotnet tool, the README; `auspex init`
- the judge entries that wait on a spend (chunk 3)

## The queue (grouped 2026-12-10)

Every open issue and every entry below, sorted into chunks to take one
at a time. An entry is named by its heading here, an issue by its number,
and "Camunda n" is an item of the last section. Cross a line off when it
is done; the entry itself stays where it is. The order is a proposal.

**1. A broken environment is graded as the agent's failure.** Wrong
numbers, so first.
- [x] #23: an agent that commits is graded as having changed nothing
  (2026-12-10; a Try already made that way stays wrong until made again)
- [x] Camunda 13 and 16: a service that never started gives a whole Try
  (2026-12-10: fixed modes in compile; `image.ready` loses the Try)
- [x] Camunda 10: `ready` for a Fixture's services (2026-12-10,
  `image.ready`). Left: `tern-shop` and
  `stub` name none, since naming one stales their Tries
- [x] a Check that broke, or a provider that failed mid-work: does it
  count against the agent (2026-12-10, the user: an errored correctness
  Check leaves the Stage undecided, its Try uncounted and flagged;
  `agent_error` Tries are counted and said). Left: reading each
  vendor's log for a provider error and losing the Try, as nb does; the
  viewer shows "not counted" with the reason and none of the flags
- [x] "What an interrupted Harbor trial leaves in the engine": reproduced
  on podman both ways (`learnings/harbor.md`, the last section). Ctrl-C
  leaves the trial's project with the sidecar running; a signal to
  Auspex alone leaves Harbor running the trial to its end, unread.
- [x] Auspex takes the signal: ends Harbor, removes what is named for
  the trial, exits 130 (`Run/Interrupt.cs`). Not covered, by the user's
  word: a kill that cannot be caught, a shutdown
- [x] to check: `predictions/` in the Checks' container (it was there; a Prediction's JSON is left out of a compiled task now)

**2. Changing an Exam without losing paid Tries.**
- [x] Camunda 20: a `.md` beside the Exam outdates script Checks
  (2026-12-10: any Markdown at the top of an Exam or a Fixture is for
  people, and not compiled)
- [x] "Rewording a Check should not make its Tries ungraded"
  (2026-12-10: `description` and `why` out of the standard's hash;
  earlier grades read through until the first reword)
- [x] Camunda 18: renaming a Configuration that has Tries (2026-12-10:
  `was` takes an earlier name). Found on the way and fixed: a Try under
  a key from before whole Configurations lost its compiled task, so
  `grade` would have outdated `tern-docs`. Left: a retired name is not
  carried over; the viewer's old addresses do not redirect
- [x] "`grade` takes Harbor's regrade", with "Back-fill a check that
  needs the workspace" (2026-12-11: `Run/Regrade.cs`). Left: the viewer
  does not show a regraded verdict; an interrupt during a regrade was
  not run; "collect the trajectory always" moved to chunk 3, since only
  a script Check that reads the transcript needs it
- [x] "Grade the auspex-on-proctor exams with the auspex they were shown"
  (2026-12-11: `agent-onboarding` already does; `exam-authoring` did not
  and is retired, the user's call). Left: "An Exam on writing Exams,
  built fresh"
- [x] "Retry a stage that did not run, in place"; "A freeze for an exam
  and setup worth protecting" (2026-12-11, the user's calls: the retry
  is deferred, since it helps only a bare Exam; the freeze is closed as
  met by the Stop)
- [x] to confirm and close: #21 and "Adding an axis should not stale the
  tries already made" (replayed on a scratch `smoke`, 2026-12-10: all
  three of the issue's rules hold); "A fixture's services are in no
  hash" (`fixture.services` is a part, with a test). #21 closed
  2026-12-11

**3. What a Check can ask.**
- [x] Camunda 4: `tool_args` by kind of call (2026-12-11: `kind`, and
  `pattern` over the arguments). Left: `tools_used`, `tools_used_any`
  and `tool_sequence` still name tools
- [x] Camunda 14: a call followed by its result (2026-12-11: `result`,
  the call's own). Left, and said in the docs: an effect seen only in a
  later call is a script Check's to ask of the service
- [x] Camunda 17: a role's Check that only some Stages declare
  (2026-12-11: it has the role where it is asked)
- [ ] #8: a Check that waits on another (parked 2026-12-11, as before:
  a tidier failure list and fewer rebuilds for about two days)
- [x] #1: an answer sorted into a vocabulary (closed not planned,
  2026-12-11, the user: an old proctor issue)
- [x] "What checks are for": the `tool_calls` window keeps a long
  call's start and end (2026-12-11; `ran-tests` on `code-change` is
  asked again where a call is that long). The proposed Check tried
  over old Tries moved to chunk 6, reframed by the user: see "Tuning
  Checks after the Tries are made"
- [x] "Find out why glm's multi-line diff quotes fail" (2026-12-11:
  confirmed on 79 captured verdicts, 13 of 48 refused quotes; each side
  of a diff is material with its markers cut)
- [ ] judges, waiting on an agreed spend: "Ids in the judge's
  material", "Try more open models as the judge". Beyond both, the
  user, 2026-12-11: give the judge tools to look around in a Try, in
  place of a block of text
- [ ] "collect the trajectory always" (from chunk 2): parked until a
  script Check reads the transcript in Harbor's verifier

**4. What a comparison can say.**
- [x] Camunda 5: a Prediction of "no change", and a word for "no
  difference seen"; the sixth state for too few Tries (2026-12-11:
  `answer/4` and `configurations/4`; `same` on a Prediction, never
  supported; `no_difference` for `same` and `no_effect`; `too_few`).
  Left: the viewer shows the new words through its general paths, with
  no page looked at
- [x] "Say which Configuration is strongest across all the Scenarios"
  (closed 2026-12-11, the user: no ranking. Each Configuration already
  has one line against the baseline across the Scenarios, and `totals`;
  showing those lines together is chunk 7's). One Configuration against
  itself in another Scenario: dropped, since it measures the prompt,
  which is no Configuration
- [x] integrity's own rate (2026-12-11: `failed_integrity`, in the
  summary and as a comparison's caution; a count, with no test on it)
- [x] the statistics findings of the blood rules (2026-12-11: rule 10's
  wording and rules 6 and 13's sentences in the methods text are built;
  rule 7, adding Tries until a result is confirmed, is a caution for
  agents in the docs, in chunk 6; rule 5's interval is left, the
  pairings being the effect size; rule 9 was not looked at again)
- "Held-out stages" and "Many variables at once" were deleted on
  2026-12-11 (the user: Auspex is complex enough making today's
  features work sensibly). They are in git history

**5. Reading Tries: friction, findings, the Analysis.**
- [x] "Reading the tries for what no check asks", settled with the
  user on 2026-12-12. A reader's points are leads and never counted
  (`friction/4`); a struggle nobody coded for is named in the Analysis,
  then made a Check (an observation first), whose `why` links to the
  step it was seen at (Markdown, viewer addresses; `grade` says a link
  that leads nowhere). No note on a Try, no findings file, no
  `examples` field. Checked on 2026-12-11: the two refusal rules match
  lines of a tool's result, so they do fire on a vendor's agent.
  Dropped: friction's two jobs (the split above is the answer); a
  stronger reader and Camunda 15's `cause` as a counted field (a lead
  may say whose fault it was, since nothing counts it)
- [x] the Try's row in `compare` carrying its Checks' answers by name
  (failed and observation), so an agent gets from a Check to its
  Tries, and to the unremarked Try that fails differently, without
  opening files. Agreed 2026-12-12, not built; `answer/4` is
  unreleased, so no bump. The reader's leads were to go in the row too
  and do not: friction is being retired
  (`project/plans/friction-to-checks.md`, the same day), whose step 1
  changes the same files, so build this with or after it
- [x] Camunda 12: one Try read before going wide (2026-12-11: a
  practice run prints each Stage's ending and says to read it first).
  Left: the step in the skill, which is chunk 6's
- [x] the Analysis's leftovers, sorted with the user on 2026-12-12.
  Kept: the Stage page marking the quoted span (chunk 7); a cited
  Prediction's outcome pinned in the stamp (below; a field on
  `analysis/1`, so a bump). Deleted: the byline in `publish --json`
  (nobody asked); a form for the writer's own counts (a count worth
  keeping becomes an observation Check); an Analysis across Exams
- [x] a cited Prediction's outcome pinned by `analysis --stamp`
  (2026-12-12, `analysis/2`), so "the Prediction held" is said to have
  moved when it has
- [x] "Deep links to one step" (2026-12-11: a step's id is its own
  link; opening and marking the step on the fragment were already
  built). Left: a copy button (the component is not in the bundle), a
  step range, and a step on a Try's address in `compare`

**6. What an agent writing an Exam is told** (the skill and the docs;
mostly prose, cheap).
- [x] Camunda 1, 2, 3, 7, 8; the docs halves of 10, 11 and 13
  (2026-12-12). Most were already said (a root of your own, `/app`,
  `image.ready`, the Stage that ends at the first stop, any executable
  as a script). Added to the skill: `auspex` when it is no command,
  `/app` among the gotchas, the exit for a broken environment. The
  skill and `docs/agent.md` still said `run` refuses uncommitted
  files; corrected
- [ ] "What a cold agent tripped on in the getting-started guide".
  Done 2026-12-12: a shell function in place of the alias; the viewer's
  token and `--port`; `setup` with no terminal skips every job and asks
  for no key (the user's choice of the two); `setup --check` passes a
  machine set up by hand. Left: steps 2 and 3 never walked cold
- [x] "The skill does not teach the loop of trying a change"; Checks
  written from the instructions at planning ("Reading the tries…")
  (2026-12-12: Part 3 of `skills/auspex-exam`, and a paragraph in Part
  1). The skills are linked into this account's `~/.claude/skills`
  (2026-12-12), so every session here has them as they are in the
  checkout. Measuring the guidance is pinned in
  "An Exam on writing Exams, built fresh"
- [x] "Tuning Checks after the Tries are made" (last section), built
  2026-12-12: `auspex check <exam> <check>` (`check/1`,
  `Grade/CheckTrial.cs`) asks one Check of the Tries made and grades
  nothing. The answer for a script through Harbor was the user's: a
  Check reads the record or the world, and only a Check on the record
  is tuned afterwards, so a script says `"reads": "record"` and runs on
  the host; a world script is for requirements known before any Try and
  keeps Harbor's regrade. Run on the real Bank from a scratch root
  (a Python record script over 72 Stages of `tern-docs` in 1.7 s,
  nothing written). Reviewed by a second reader the same day: a record
  script now lives under `record/`, which no verifier is compiled with.
  Not done: the viewer shows neither `evidence/` nor which kind a Check
  is; a record script is handed a secret parameter's value. (Fixed the
  same day: a judge's verdict file that `check` writes is not `applied`
  until a grade holds it, `JudgeClient.Trial`.)
- [x] the skill's lifecycle for a struggle nobody coded for
  (2026-12-12: "A struggle no Check asks about" in `skills/auspex-exam`,
  "What you saw that no Check asks about" in `skills/auspex-analysis`).
  It says to grade and read what the Check fires on; the trial pass
  above will replace that step when it exists
- [x] say in the skills and `docs/agent.md` that fishing is not a
  finding (the user, 2026-12-11; rule 7 of
  `learnings/blood-rules/statistics.md`): an agent, which is who mostly
  makes the extra Tries, does not add Tries until a comparison is
  confirmed, rerun for one confirming result, or search the Checks for
  one that came out. Documentation only, no mechanism
- [x] "Better names for Predictions" (2026-12-12): the seven shipped
  notes reworded to finish "I predict that…", holding only what their
  changes already say; file names kept, since the Analysis cites them.
  `docs/configuration.md` and the skill already said what a note holds
- [ ] "A dialog that rewrites an Exam's prose": chunk 2's rewording is
  done, so nothing blocks it. It starts by hand on `camunda-skills`
  with the user, so it needs a session with them
- [x] "Setup has no place for a gateway" (2026-12-12), closed by
  compressing setup (the user): the agent writes the config with
  `${VAR}`, and `auspex setup` asks for what nothing sets, keeps it and
  tries it. No catalogue, no jobs, no `setup.json`. Probed on this
  machine's real config through the gateway: Claude Code's and Codex's
  routes list their models. Not done: the hidden prompt has not been
  typed into at a real terminal; steps 2 and 4 of `docs/agent.md` are
  rewritten and not walked cold
- [ ] "`auspex init`": stays deferred by its own condition (the user
  agreed, 2026-12-12)
- [x] "Docs or memory": the three things to tell an author
  (2026-12-12, Part 1 of `skills/auspex-exam`: the control first, an
  integrity Check that the Try met it, a planted detail)
- [x] the field report moved into `project/learnings/`
  (2026-12-12, `camunda-exam-field-report.md`, with a table of where
  each item went). Its row in `learnings/README.md` is not added: that
  file has another session's uncommitted edits

**7. The viewer's pages.**
- [ ] each Configuration's one line against the baseline across the
  Scenarios, shown together on the Exam page (from "Say which
  Configuration is strongest", closed in chunk 4: no ranking)
- [ ] the Exam page's Stages laid out again (build-7); "A better way to
  show an exam's configurations" (the canvas)
- [x] "Review where the viewer uses fixed-pitch type" (2026-12-12):
  Stage ids, Check names, measures, a Prediction's name, an ending, an
  account's address and the breadcrumbs are in the body face. Kept in
  fixed pitch: a command, a path, a script, quoted output, and a Try's
  id and a step's number, which a person copies (`check --try`, a
  citation). Left for the layout pass: the `exam` eyebrow (`.kind`) and
  the numbered Try pills
- [x] "A prediction's change reads in two type faces" (2026-12-12):
  "check: **name** stages held lower", "metric: **tool calls** higher".
  My calls on the two points left open: a metric's label is already its
  measure, so nothing is added; a Check says "stages held", which is
  what is counted, and not "pass rate"
- [ ] "Four roles are too many to explain": a design choice (tooltip,
  legend or glossary), the user's
- [x] the Stage page marks what an Analysis or a Check's `why` quotes
  of its steps (2026-12-12, `Analysis.QuotesOf`)
- [x] Kept, uncommitted, started-differently, an errored Check, an
  agent's own error and another runner are said on the Exam page
  (2026-12-12), one block a kind, in the report's own sentences. Not on
  a Try's own page. The Analysis's line was already there
- [ ] "Deep clean of the every-pair comparison page" (does it survive
  Axes going?); "The sign-in and key pages want a design pass"

**8. The hosted viewer and what is public.**
- [ ] `tern-docs` and `agent-onboarding` presentable and working again
  (the user, 2026-12-10), since they are the two anyone sees. Known:
  `agent-onboarding`'s 24 Sonnet Tries match nothing
  (`hook.configuration.setup` moved, so `publish` stops) and 9 Tries
  are under keys no longer declared; neither Exam's changed
  Configurations are built against the baseline; `tern-docs`'s
  Predictions were written under an earlier standard; the Predictions'
  names ("Better names for Predictions"). Then read every page of both
  as a stranger would.
- [ ] "The hosted viewer is a month behind": the redeploy, stopped on
  `agent-onboarding` (last section); `deploy.sh --root`
- [ ] "A Playwright walk of the public site before each publish"
- [ ] "Share by link": the key, its docs
- [ ] "Replace tern-docs with a showcase that runs on nb and uses the
  oracle"; "Sample suites that demonstrate the site's thesis"; "Check
  the site copy's claims"
- [ ] "A remix recipe: a shared viewer site for your team"
- deferred until asked for: "User management for the hosted viewer",
  "More than one viewer on a machine"

**9. The agent's route and what it can reach.**
- [x] #9: the record names the model asked for, never the route that
  answered (2026-12-21: each Stage's manifest records `endpoint` as
  written; no staleness and not in the report, the user's calls)
- [ ] "Keep the model's endpoint and key out of the agent's reach"; "One
  host and one port for an agent's model"
- [ ] "An agent told to get out"
- [ ] "Does a pinned vendor agent change behaviour at the same version?"
- [ ] "A bare gateway hostname does not resolve for a musl agent"; "Drop
  the pasta AppArmor workaround"

**10. Agents, models and runs to make.**
- [ ] "Laguna in place of qwen-coder", then pool
- [ ] a follow-up turn for a vendor's agent (build-7), with "An oracle
  for vendor arms, the hokey way"
- [ ] "A confirming run of agent-onboarding on Codex"
- [ ] "Update and re-run agent-onboarding", likely as a piece with a new
  exam-authoring Exam (the user, 2026-12-17)
- [ ] `nb-changes`: its loose ends and a Sonnet run; "The viewer's pages
  are designed; two exams to follow the build"

**11. Shipping.**
- [ ] "CI for auspex"; "Publish auspex as a dotnet tool"
- [ ] "A remix doc: building on other OSes"; "The container-engine
  guides: what is left"
- [ ] the README's refresh (deferred, 2026-12-10)

**To close or move out, nothing to build.** Done or decided, and still
here: "Decide the process boundary with nb", "Define the JSON the site
reads", "The first slice renders one self-contained HTML file", "Pick
the component library", "A new logo", "Take the hat out", "A
prediction's date", "A configuration can be retired", "A link to compare
any two configurations", "exam-authoring still shows the agent the docs",
"An exam's README", "A refused exam.json", "Sign-in for the viewer", "A
grade says which judge made it", "Review three calls", "Static export",
"A home for the analysis" (planned and built). In words and code that
are gone: "`resume` does not notice a changed agent route", "The wrap-up
list for 2026-11-01", the three on Modal and a hosted service, "An agent
arm's bundle reaches a service", "Something above an exam". Thinking
that is a record, for `project/learnings/`: "Pass rate has no headroom",
"Specimens for human review" with its cookbook, "The framing", "An
analyst over the transcripts", "An event table per cell", "A middle
layer", the three on beats, "Three things a reader does", "What
`agent-onboarding` found", "Back-fill the competitive research".

## The Exam page's Checks table is hard to read (the user, 2026-12-13)

A Check's kind (the start of "What it asks", from `Checks.Describe`)
blends into its name in the column beside it, so the eye cannot tell
where one ends and the other begins. Give the table some love: set the
name, the kind and the question apart, by the type roles in
`project/view/style-guide.md` and `one.css`, not a one-off size. (The
section note that named a Check's "role" was replaced on 2026-12-13.)

**Done 2026-12-17** (`3736e0b`), by the canvas's A2: a Kind column hangs
each role beside its Checks, on the Exam's page and a Configuration's.

## A Check list for two readers (the user, 2026-12-17)

The Checks list serves two kinds of reader:

- **Less technical readers, such as PMs**, want to know that the Checks
  are robust and well thought out. The present table (role, name, what
  it asks) works well for them.
- **Technical readers, such as tool builders**, want to know exactly what
  each Check does, down to the narrow details. In time they will want to
  see the Check itself, as code or as its JSON (the spec in
  `exam.json` or a Fixture, a script Check's script, a model Check's
  question and window). The present table does not serve them.

Not designed yet: how the second reader gets to the detail without the
first reader's table filling up with it (a Check's own page, a fold, a
tooltip are all open).

## The Configuration page's Results must read without a note (the user, 2026-12-13)

The Results note used to say how to read the row ("its typical try, then
its lowest and highest"), which is narrating the screen; it now says only
what the section is. The measures have to make sense on their own: a
reader should see which value is the typical try and which is the range
without being told, by layout, a heading or a tooltip (case 2 of
`project/view/style-guide.md`). The "Scenario" heading is already left off
where the Exam has one Scenario, since the word appears nowhere else on
its pages.

## From a Check's count on a comparison to the Attempts that missed it (the user, 2026-12-15)

Reading a pair on the comparison page, one side misses Checks the other
holds, and the reader wants to find those misses and see what went
wrong. Today the Checks section's rows (`ComparePage.Checks`) are bare
counts, `Held/Asked` on each side, with no link. The Configuration page
does not help either when the Check is a quality one, which was the
user's case. Its Tries squares and its Stages "What went wrong" are
right or wrong by correctness only, so a Try that missed a quality Check
looks right there. Its Checks section is counts without links too, and
the only way left is opening every Stage of every Try. Make each
side's count lead to the Attempts where that Check failed: each one opening its Stage at the verdict (`?check=<name>`,
which the Stage page already takes), under the picked Scenario or all
of them. The rule still holds: the viewer lists, it does not count. So
the list comes from Auspex's answer (the failing Attempts per Check and
side in `answer/N`), not from the viewer reading grades.
`Measured.Report`'s Stages group failed Checks by reason, but only
correctness ones, so they would need every role first. The same link
belongs on the Configuration page's Checks counts. Unsettled: where the
list sits (a fold-out under the row, a popover, or a page of its own),
and whether a side that held it every time links anywhere.

## A practice Try's Stage page does not say it is practice (the user, 2026-12-15; built 2026-12-17)

Built: a "practice" or "stale" tag beside the Stage's title, with what it
means in its tooltip (a Stale one gives what moved), per the style guide's
case 2 (`Measured.Standing`, `TryStagePage.Uncounted`).

## Reading cold, with constructive friction (the user, 2026-12-16)

**The practice.** In a tool the user knows, they read every Try fresh
before seeing any model's opinion, so they aren't anchored and don't
miss things (Husain's error analysis; `learnings/build-or-borrow.md`,
"Where the opinions come from"). Today the viewer puts model output on
the pages a person reads: judge and `decide` verdicts on a Stage page,
and the Analysis. A "reading cold" mode hides model output until the
reader asks for it. Script Checks' pass or fail is a fact, not an
opinion, and may stay; whether it does is a design call for the user.

**The friction is the point** (the user, 2026-12-16). When tired or under
pressure, it's tempting to hand the reading to a model, skim, and sign
the result. Cold reading should be made harder on purpose, so it can
only be done with full attention; and when attention isn't there, the
honest move is to do something else (a walk, a small issue), not to
read badly. Raw material, not a design:

- **Your call before theirs:** a model's verdict on a Stage opens only
  after the reader has made their own call (pass or fail and a line).
  The calls are labels, so they also measure the judge as Husain
  measures one (how often it agrees on passes and on failures, kept
  apart: `prior-art/judges.md`), which no part of Auspex has now.
- **One at a time:** in cold mode, no list of verdicts, no summary, no
  bulk view. A Try at a time, in an order the reader didn't choose,
  with the Configuration masked if `plans/audit.md`'s blind reading is
  taken up (the same setting, possibly).
- **The cost, up front:** what's left to read, so the reader can decide
  whether they have it in them today, before they start.

To settle first: making your own call is a write, and the viewer writes
nothing (memory: viewer v1 read-only; the exceptions are publish and
keys). The calls could live in the browser only, or be made on the CLI
(`auspex read` with a prompt for a call), or be a new exception that the
user agrees to. The unfamiliar-domain case (an explainer first, then
Claude's reading) wants an explainer page apart from the Analysis; it
belongs with this, but isn't friction.

## A comparison counts only the Checks both sides are asked (the user, 2026-12-13; built 2026-12-14)

A Check's `when` can name a Configuration, and a Try's Checks held is what
it held of the Checks that apply in its own Configuration
(`Report/Tries.cs`). So two sides of a comparison can be held to different
Checks, and Checks held then compares different standards. The user
decided: a comparison compares only the Checks common to both sides. A
Check on one side alone is listed, never counted. First see what the
report and `compare` do today with such a pair (unverified), then make
Checks held, the per-Check rows and the Prediction outcomes read the
common Checks only, and say which were left out.

Built (2026-12-14, in 0.10.0): before it, Checks held and the Tries that
passed were each side's own, so such a pair compared 3 of 3 against 4 of
4. `Configurations.Common`; a `one_side` caution names what was left out;
a Prediction of a Check the other side is not asked is refused.

## One Check, implemented for each Configuration (the user, 2026-12-13)

Some questions are the same for every agent but have to be asked in each
agent's terms: "did it fetch the docs" is `WebFetch` for Claude Code and a
shell `curl` for Codex, since their tool surfaces differ. Today that takes
two Checks with `when`, which a comparison then cannot count (the entry
above). Make the Check syntax able to say it once: one Check, one name,
one role, with an implementation per Configuration (or per agent), so it
is common to both sides and counted. Not needed until an Exam compares
agents with Checks like these.

## Predictions get forgotten before a first run (the user, 2026-12-14)

`grillme` was built, shaken down and practised, by the user and another
Claude session, with four Configurations ready to run and no Prediction for
any of them. Neither noticed; it came up only when this session listed what
stood between the Exam and the home page. The rule is the user's
(every Configuration in a run gets a committed Prediction before its
Tries), and `skills/auspex-exam/SKILL.md` says it, but only in Part 3,
"Trying a change", step 3: an Exam's first run, comparing Configurations
written from scratch, never reaches that part.

**The skill's half is built** (2026-12-17): step 5 of "Prove it before
anyone pays" asks for one before the counted run and has the agent ask
the user. `run`'s reminder is deferred (below).

For the skill: put the Prediction in the path of a first run too (Part 2,
before the first `auspex run` that is not `--practice`), say it in one
line where the skill lists what to do before running, and have the agent
ask the user for the expectation rather than write one for them. Weighed
beside it: `run` saying, once, which Configurations it is about to make
counted Tries of with no Prediction naming them (`predict` already knows
the pins).

**Deferred, behind a deeper question** (the user, 2026-12-17). A reminder
like that would breed Predictions nobody needed: the list already only
grows (see "Update and re-run agent-onboarding"). Not every run tests a
change. Running a spread of Configurations as a baseline is reasonable,
and so is building and running an ad hoc Configuration to answer one
question. The question to think through first is how Auspex should
encourage people and agents to stage their Tries (practice, a baseline
spread, a question, a change with a Prediction): steering toward good
practice without asking for bookkeeping that buys nothing. That covers
the skill's step 5 too, which asks for a Prediction for every
Configuration before a counted run.

Taken up on 2026-12-17 by `project/plans/staging-tries.md`, written up
from a discussion and not agreed.

## Reconsider a hold-out set of Tries (the user, 2026-12-16)

The report's warning about a standard changed after its Tries was
removed: it discouraged the core loop, which is reading Tries carefully
and tuning Checks to catch bad behaviour nobody planned for. That leaves
nothing between free post hoc tuning and a Check fitted to the Tries it
is then counted on, or gamed to move a comparison.

A hold-out set would give modest protection without taking the freedom
away: some Tries of each Configuration are set aside, never read while
Checks are tuned, and graded only once the Checks are settled. A Check
written against the Tries that were read can then be shown to fire, or
not, on Tries it was not fitted to. Unknown unknowns are still handled
after the fact, on the read set.

To decide before building anything:

- what is held out: Tries of the same run, or a later run made after the
  Checks settle (the second needs no bookkeeping, and costs a run)
- how the tools keep them unread: `read`, `grep`, `check` and the viewer
  would have to leave them out until they are opened
- what opening them means, and whether it can be undone
- what the report says: the held-out numbers beside the tuned ones, or
  only whether they agree
- whether four Tries a side leaves anything worth holding out

"Held-out stages" was deleted from this file on 2026-12-11 as too much
for the time; it is in git history. This is about Tries, not Stages.

Taken up on 2026-12-16 by `project/plans/audit.md`, proposed and not
agreed: an adversarial reading as a skill, which answers what a hold-out
cannot (one side read harder than the other), with the hold-out left
out and its cheaper form, Tries made after a Check, kept as a candidate.

Seen on: `camunda-expense` (2026-12-16), where a quality Check was moved
into correctness after twelve counted Tries were read, for a sound
reason, and nothing but a note in the Exam's plan records it.

## Tries in parallel (the user, 2026-12-14)

Every Try is made one after another (`Runner.Make`, `Run/Runner.cs`): one
Configuration at a time with its setup hook, its Tries in turn, a fresh nb
per Stage, and Harbor compiled with `n_concurrent_trials: 1`. Grading is
sequential too. That is the bottleneck now: an Exam fishing for success
against cost among very cheap models, at tiny fractions of a cent a Try,
wants a large number of Tries, and the run is slow only because they go
in sequence. The money is not the limit; the wall clock is.

The natural unit is the Configuration: each in its own lane, its setup
and teardown hooks still once each, its Tries made N at a time, with the
concurrency set per Exam or per run (`--jobs`), and 1 where a hook says
the Configuration holds a shared resource (imp serves one model at a
time, so local Configurations stay serial). What it touches, all written
for one cell at a time:

- the Log Entry's `status.json` counts and each Attempt's manifest;
- which Try numbers a run takes (two lanes, or two `auspex run`
  processes on one Exam, must never choose the same number; unchecked
  whether separate processes are safe today);
- `resume` and the Stop (Ctrl-C must end every lane and leave no Try
  half counted);
- the console output, one line per Stage today;
- the judge throttle and grading in parallel; minrouter holds about $1
  per decision call until it settles ("Two loose ends of the move to
  OpenRouter"), so parallel grading needs that fixed first or its own
  limit;
- a provider's rate limits: a 429 must be retried or end the Try as
  failed (infrastructure), never graded as the model's answer.

Built for nb run bare (2026-12-14): `run --jobs N`, a Configuration's
Tries N at a time between its hooks, Configurations still in turn; and
a lock per Configuration (`Run/Making.cs`), so a second run of one is
refused and runs of different ones can go in separate processes. Left:
Harbor (`n_concurrent_trials` 1), grading in parallel and the judge
throttle, a 429 from a provider, Configurations side by side in one
process.

## Design the Stale page (the user, 2026-12-13)

`/<exam>/stale` (`View/StalePage.cs`) was never designed: slice 7 built it
on 2026-12-09 because the "stale" links the canvas drew needed somewhere to
open (`project/plans/whole-configurations-build-7.md`, "Owed in the build").
Take it through the layout canvas like the other pages: what a reader
needs from a list of Stale Tries, whether it should be a page at all, and
its section note (left as it is until then; it narrates the list).

Dropped (the user, 2026-12-14): Stale Tries are for an agent at the CLI,
not a reader deciding something. The page, its route and every count and
link to it are gone; `auspex list` says each Stale Try with its reason.

## Decide the process boundary with nb

Auspex can drive nb two ways: spawn `nb` as a subprocess and parse stdout, or
reference `nb.Core` and call `Nb.RunAsync` in-process. The subprocess path keeps
the boundary at the program file and the JSONL stream, which is the seam every
existing consumer already uses. The in-process path gives a typed `RunResult`
and no quoting or stream-deadlock problems, but couples auspex's build to nb's.
Pick one before the experiment manager grows a second code path.

## Define the JSON the site reads before the report skeleton hardens

Resolved the generation question: the site is a prebuilt bundle plus `data/`
JSON (brief, "The site is a prebuilt app plus data files"). What remains is
the data contract: the index file, the per-experiment files, and where the
derived statistics live (computed by auspex in .NET and written as JSON, so
the browser never does statistics and the markdown summary reads the same
numbers). Settle that schema before implementing the report skeleton in
`learnings/prior-art.md` §5, since both renderers depend on it.

## The first slice renders one self-contained HTML file

Built, then removed on 2026-11-22: auspex is the viewer, and `report.html`
would have had to be refactored for stages. The site below links frozen
copies of it in `docs/reports/`.

Before the site, `auspex report` emits `reports/data/<id>/report.html`, a
single file with inline CSS and script, plus `summary.md`. Both render from
`stats.json` and `results.jsonl`. Keep the template plain: a .NET string
template or a small templating package, no front-end toolchain. Its sections
are the per-experiment page from `learnings/prior-art.md` §5. The point is
to put a page in front of stakeholders in the first week and learn what they
read first. The component-library choice below only matters once the site
starts.

## Pick the component library for the report site

The brief wants an opinionated library with complete components and
micro-interactions, and no design system of our own. The bundle is built once
in auspex's repo, so a React app costs a consumer nothing, and MUI is a real
candidate: its DataGrid does client-side sort, filter and virtualised
rendering of large tables, which is the client-side load the brief now
expects. Alternatives with the same completeness: Mantine (less "Firebase
clone"), Ant Design (table-centric). Web-components libraries such as Web
Awesome remain an option if the bundle should stay framework-free. Tables are
the whole product, so judge candidates on their data table first, then tabs,
tooltip and details.

## CI for auspex

`.github/workflows/test.yml`: build, then `dotnet test`. The runner tests
spawn nb, so the workflow has to get an nb binary from somewhere: check out
`breitreiter/nb` beside auspex and build it (what `TestRepo.NbPath` assumes
today), or, once nb is on nuget.org as a tool, `dotnet tool install` it and
point `NB_PATH` at the shim. The second is the one to keep; the first is
fine until the nb package exists. The Mock provider is all the tests need,
so no keys. `first-slice.md` "Steps 1 through 7 run in auspex's own CI" is
the promise this pays.

## Publish auspex as a dotnet tool

`PackAsTool` on `Auspex.csproj` (`first-slice.md` says "later"; this is the
reminder), a tag-triggered release workflow that packs and pushes, mirroring
nb's `Feature_Release_Workflow_Publishes_To_Nuget.md`. Package id is
`Dreamlands.Auspex`: bare `Auspex` is taken on nuget.org
(`learnings/name-collisions.md`). Command name stays `auspex`. Do nb first,
so a consumer's CI can install both with two lines and auspex's own CI can
drop the sibling-checkout build.

## Re-ingest a kept Try: `auspex ingest <try>` (issue 28; deferred by the user, 2026-12-17)

A Try lost at ingest (`adapter_unmapped`) keeps its trajectory, diff and
evidence on disk, but nothing reads it again once the mapping is fixed:
the `gpt-5.6-terra` Try of issue 28 would ingest cleanly now. Deferred:
not worth the debt of a new verb now. Take it up when a lost Try is
worth more than a new one.

## Candidates for nb, not auspex

All six are filed in nb's own tracker as of 2026-09-17, untracked there until
reviewed. Each is additive; none changes behaviour for a program that does
not name the new thing or for anyone building from source.

- `Feature_Injected_Reminders_Carry_A_Source_Tag.md`: loop and todo reminders
  carry `source` on their user event, so `loop_nudged` counts events.
- `Feature_Trailer_Carries_Cost_When_The_Entry_Declares_A_Price.md`: optional
  per-entry prices, `cost` in USD on the trailer, inherits `estimated`.
- `Feature_Trailer_Carries_Program_Hash_And_Nb_Version.md`: always-on
  `program_sha256` over the resolved events and `nb_version`. Found that
  neither csproj sets a version today.
- `Feature_Sample_Seed_Directive_For_Providers_That_Accept_One.md`:
  `sample seed <n>` in the `budget` key/value shape, named to avoid the
  existing `--seed <file>` flag; warns when the provider ignores it.
- `Feature_PackAsTool_Carries_Providers_Into_The_Tool_Package.md`: the
  provider copy targets are conditioned on a runtime identifier, so a RID-less
  pack would ship no providers; relax that, add the tool metadata.
- `Feature_Release_Workflow_Publishes_To_Nuget.md`: tag-triggered pack and
  push plus per-RID archives on a GitHub Release. The README already points
  at a releases page nothing fills.

## `resume` does not notice a changed agent route

`resume` refuses a changed suite and a changed compiled task (`harbor/tasks`
hashed), but reads `auspex.json`'s `agents.<agent>.base_url` fresh. The
task's `allowed_hosts` was compiled from the old host, so a changed route
gives a cell whose base URL the allowlist does not admit: Harbor's egress
sidecar (gost, transparent, sniffing `Host`/SNI) accepts the TCP connection
and drops it, and Codex logs `Handshake not finished` then `error sending
request`. Seen 2026-10-19 on `20261019-2118-code-change-ax3m` after `library`
became `library.lan`. Record each agent arm's route in `experiment.json` and
refuse a changed one, as for the suite.

## A bare gateway hostname does not resolve for a musl agent

Docker writes `search lan` with `options ndots:0` into the task container's
`resolv.conf`. glibc (Node: Claude Code, Qwen Code) still tries the search
list for `library`; musl applies it only to names with fewer dots than
`ndots`, so Codex (a static musl binary) asks for bare `library` and gets
`failed to lookup address information: Try again` until the agent timeout.
Worked around in the machine's `auspex.json` by spelling Codex's route
`library.lan`. Options: validation warns on a dotless agent host, or compile
pins the host's address in the task (an `extra_hosts`-style entry, if Harbor
allows one) so the spelling does not matter.

## Drop the pasta AppArmor workaround when Ubuntu fixes it

`docs/podman.md` §6 has Ubuntu 26.04 users add an include line and a
signal rule to pasta's AppArmor profile, without which every sidecar and
its network leaks (#7, closed with that workaround). Watch
[LP#2154379](https://bugs.launchpad.net/bugs/2154379). Once a passt
update ships a profile that lets podman signal pasta, say from which
version §6 is no longer needed. If more people trip on it first,
`HarborRun.CheckPodman` could warn when pasta's profile and its local
file have no `signal` rule; both files are world-readable.

## Exemplar quality Checks against the over-broad question (the user, 2026-12-27)

Write some exemplar quality Checks for assistive agents that penalise an agent
which reward-hacks by asking the simulated user unrealistically broad questions
("tell me everything you know about this project").

Why (the user, the same day): the info dump does not have to be stopped inside the
simulator. "We still need some sort of simulator, which we can keep working, to
reward agents that ask good questions. But it doesn't need to be perfect, because
we have other levers to reward good behavior." The Checks are one of those levers.

Seen in `bench/ask-users` (2026-12-27): asked for everything, a selecting user and
an authoring user both gave all five facts every time; no user there limits a sweep.

Not decided: what the Checks read (the question's own words in the trajectory, how
many facts a reply released, a model's judgement of the question), or where the
exemplars live (`docs/configuration.md`, "Suggested Checks", is where the others
are). Plan: `plans/ask-tool.md`.

## Revisit which model picks a simulated user's entries (the user, 2026-12-27)

The simulated user that chooses entries and then writes from only those
(`bench/ask-users`, `render`) was run with one small local model for both passes.
The picking pass is where its misses came from. Revisit which model picks, later.

The user is of two minds (2026-12-27):

- it is a cost paid on every run, "which makes extremely-cheap pretty cool";
- "but if it guesses wrong, it might poison the run, which likely costs more".

What would settle it, as read by Claude and not decided: how often a wrong pick
happens on questions agents really ask (so far they are short and literal, and the
picker got all of those), and what a wrong pick does to the Try it lands in.

## The bank stores ATIF v2, with what each call was written in (the user, 2026-12-28)

The user, 2026-12-28: "do the smaller step in the clean-up pass, pin the larger task". The smaller step is done
(`image.ask`: the Fixture declares the simulated user's tool, each Try keeps it, readers tell an ask by it). This is
the larger one, and it is not about the simulated user alone.

Today a Try's trajectory is the agent's file as it came: ATIF v1 for every vendor agent. Auspex upgrades it in
memory on each read (Atif.Net) and works out a call's kind from its name, every time, by tables of its own
(`Run/Ingest.cs`). Nothing about what a call was is in the stored file, so another reader of the bank (keaton) has
to know Auspex's tables.

The task: at ingest, load the trajectory (upgraded), set each action's canonical kind where Auspex knows it, and
save that as the Try's copy. For the user's tool that is `elicitation` with the question, and `mcp` with the
server and tool, both of which Atif.Net 0.1.0-alpha.2 already has (`CanonicalElicitation`,
`CanonicalMcpProvenance`). ATIF's own examples map the vendors' asking tools to the same kind.

What it touches, as read on 2026-12-28 and not tried:

- The stored copy becomes v2 for vendor Tries. The agent's own file stays under the Try's `harbor/` directory.
- Tries already in the bank carry nothing, so reading by name stays as the fallback.
- The old oracle marks answers in the v1 file after the copy; that goes when the old oracle does.
- Tests pin today's behaviour, the parity suite among them.
- Not checked: that an upgraded vendor trajectory, saved and loaded, counts and reads the same as one upgraded on
  read.
- Atif.Net has no test that names `elicitation` or the MCP provenance, and no check found that an elicitation has
  a question. Ours to add.
- Auspex's kinds and ATIF's canonical actions are two lists. Whether Auspex's become ATIF's is part of this.

## Review nb's loop reminder with care (the user, 2026-12-28)

nb's work, noted here because Auspex's change caused it. When nb sees
the agent repeating itself it adds a reminder to the conversation
(`nb.Core/ConversationManager.cs`, the `<system_reminder>` that opens
"You appear to be stuck in a repetitive loop"). Since the oracle was
removed (nb `2191e57`) it always ends "No one is available to answer a
question mid-run." That is false in a Try whose Fixture declares a
simulated user (`image.ask`): the agent has a tool that reaches one, and
the reminder tells it otherwise at the moment it is stuck, which is when
asking may be the right move. The user asked for a careful review of
the whole reminder, not only that sentence: what it says, the three
options it gives, whether it should know of an ask tool (nb does not
know which of its MCP tools is one) or say nothing about who can be
asked. Nothing is decided. Claude's note: the sentence was written when
the only way to ask was to end the turn, and was made unconditional by
the removal, not by a decision.

## Closed 2026-12-28: an answer sheet on a vendor agent (the user, 2026-12-16)

**Closed** (the user, 2026-12-28: "go ahead with the clean-up, including removing the old oracle"). The spike was
done, the halt lifted, and the way taken was none of the three below: a user is a service of the Fixture that any
agent asks by an MCP tool (`docs/simulated-user.md`, `project/plans/ask-tool.md`). It runs beside Claude Code,
Codex and Qwen Code, so nothing waits on Harbor leaving a target's ATIF, and the oracle, the answer sheet and
Harbor's simulated user are out of Auspex. What follows is the entry as it stood, kept as the record of why.

**Halted until a spike** (the user, 2026-12-17). No work on the oracle,
none of the ways below and not the nb Exam that settles way 3, until a
spike of its own has explored the field: how others simulate a user,
disclose what it knows and connect it to a vendor agent
(`learnings/user-simulation.md` is the start). The spike decides which
of the ways below, if any, is taken. A Harbor release is still read for
target ATIF, as a note for the spike; nothing is built on it.

(The three notes below are from before the close above, kept for the
reasoning: `plans/ask-tool.md` is what was built, and
`plans/oracle-as-a-tool.md` was not taken up.)

**The halt is lifted** (the user, 2026-12-27: "we just did the spike",
which is `learnings/respondent-disclosure.md`), for the tool, Auspex's
reading of it and the nb Exam that settles way 3. A vendor's agent in a
real Exam still waits for that Exam. **The plan to build from is
`plans/ask-tool.md`**, on branch `ask-tool` in nb and here.

**The plan for this is `plans/oracle-as-a-tool.md`** (2026-12-27, a
draft with five decisions open): the server first, the oracle pried out
of Auspex behind it, and the experiments on disclosure that
`learnings/respondent-disclosure.md` points to. Another session's draft:
read for how the parts might meet, not as how to build (the user,
2026-12-27).

**Wanted: an ask-the-user tool in front of the oracle** (the user,
2026-12-26). We want to explore a tool of the AskUser kind that mediates
access to the oracle, so the same oracle can serve a vendor harness's
runs and not only nb's. This is way 3 below, said again as a direction;
it is exploring, so it is the spike the halt above asks for, and nothing
is built on it yet. What is new since way 3 was written (Claude, the
same day, from moving `Run/Ingest.cs` onto Atif.Net, branch
`ingest-atif-net`):
- With a tool, an answer is a tool call and its result in the agent's
  own trajectory. Ingest then has no user steps to match against
  `oracle-user.json` and mark (`Ingest.Oracle`, which today writes ATIF
  v1 only and refuses a v2 file). The open question of where the oracle
  marks go in ATIF v2 may go away for such Tries.
- The vendor agents already have such tools under their own names
  (`AskUserQuestion`; Codex's `request_user_input`, which `Ingest.Kinds`
  maps to `ask`). Whether to answer the harness's own tool or inject one
  is part of what to explore.
- nb's side of the same note: `../nb/plans/oracle-resolver.md`, "Open
  questions".

**Open, and costing us now.** An answer sheet (a simulated user that
answers the agent from the sheet, unstructured and multi-turn) runs on nb
only: `Exam/Exam.cs:830` refuses it for a Configuration whose agent is
Claude Code, Codex or Qwen Code. So Tries that want a multi-turn user on a
vendor harness are being put through nb in shapes they would not
otherwise take (the user, 2026-12-16). Not a "revisit if it costs us"
entry any more: look again at every Harbor release, and at the latest
on 2026-12-31 if none comes.

**Why the refusal holds** (read in Harbor 0.28.0's source on
2026-12-16, the latest release): Harbor's simulated user (since 0.22.0,
RFC 0002, over ACP through acpx) takes `claude-code`, `codex`,
`gemini-cli`, `opencode`, `opencode-v2` and `copilot-cli` as targets, so
the bridge works. But in such a trial the only ATIF trajectory is the
simulated user's (`trial.py` `_sync_agent_output`:
`self.user_agent or self.agent`). The target leaves only the raw
`acpx sessions export` (`bridges/acp.py` `export_trajectory`), of which
Harbor reads back a token count (`acp_target_usage`). Nothing is there
for `Ingest` to make an Attempt from. A simulated user also answers a
task, never a step, so a chained Exam can have no answer sheet on any
agent (`Harbor/Compile.cs:101`).

**What would end it, in order of preference:**
1. Harbor writes the target's ATIF in a simulated-user trial. Then the
   change is lifting the refusal and an `Ingest` test on the stub. What
   to look for in a release's notes: "simulated user", "ACP", "bridge",
   "target trajectory".
2. Auspex translates the acpx session export into the Attempt itself,
   in `Ingest`, behind the one Harbor-facing surface. First see what the
   export holds per agent (tool calls, their results, thinking) on the
   stub, at $0; acpx calls its format alpha, so a pin moves it.
3. The cheap route, skipping the bridge: run the vendor agent direct, as
   today, with an injected MCP server whose one tool takes a question and
   answers it with `nb --judge` against the sheet, on the host side of
   the wall, and a line in the prompt that says it is there. Its costs:
   the prompt under test changes (what nb's oracle refuses to do), so
   such Tries compare only with others run the same way, never with nb
   on the in-process oracle; and a tool call is not a halt, since a model
   that would have stopped and asked in prose may call the tool or may
   not. `Ingest` would count the tool's calls as the user's turns, and
   the report would have to say this oracle is a tool.

**Settle way 3 first, with an Exam on nb** (the user, 2026-12-17). Way
3's open cost is "a tool call is not a halt". Measure that before going
further down ways 1 and 2. Two Configurations on nb run the same
prompts against the same answer sheet. One has an `ask_user` MCP tool and
a line saying it is there. In the other, the agent ends its turn with a
question in prose and nb's in-process oracle answers. Then compare the
shape of the conversation: whether it asks, how often, what about, at
which step, and whether it ends up in the same place. nb takes an MCP
server (`--mcp`), and a local model costs nothing, so the comparison is
free. If the shape is basically the same, take way 3 for vendor agents
and stop wiring into Harbor's bridge to inject the user's turns. If not,
the Exam says how they differ, and the report has to say it. Run it
alongside the persona Exam in "The user's standing instructions decide
whether the agent checks in" (below): both ask what makes an agent stop
for a person.

**What nb cannot answer, and a check on a vendor agent** (the user, the
same day). The nb Exam measures the model with a tool against the model
without one. It does not measure a vendor harness's stance on asking.
Snorkel saw Claude Code ask in 38% of runs and Fable in Claude Code in
none of 15. The post blames Claude Code telling the model the user cannot
answer mid-task. So a good result on nb says way 3 is sound, and one paid
check on Claude Code is still owed, agreed first. Its blunt form needs
no user at all: the Try ends the first time Claude Code ends its turn,
and that counts as "it stopped to ask". This only holds if the Exam is
designed for it:
- the task cannot be finished without a fact only the user has, so
  ending the turn is never the work being done;
- a Check, or a reading, tells a question to the user apart from
  "done", "I'm stuck" or a summary given early. An ended turn with no
  question in it is not an ask;
- what to compare is whether it stopped, and at which step, with the
  `ask_user` tool and without it. The rest of the conversation never
  happens.

Background: `plans/oracle-in-proctor.md`, question 4. What the field does
(SWE-Interact, the reference coding benchmark, takes way 3 on Harbor with an
MCP `ask_user` tool) is `learnings/user-simulation.md`.

## Find out why glm's multi-line diff quotes fail verification

Stage 2's grade (`runs/20261102-1143-code-change-jy0n`) had `change-fits` on glm `error` in
12 of 27 runs, every one a quote the verbatim check refused. On `add-retry-flag` the refused
quotes span several added lines and drop the diff's `+` markers
(`codex/add-retry-flag/1/verdicts/change-fits.glm.*.json` against its `diff.patch`), and a
single-line quote from the same answer passes; since the check strips only whitespace, the
markers alone would explain it, which would make it auspex's bug, not glm's. Unconfirmed:
reproduce it in `JudgeTests` with that window and quote before deciding. If it holds, the
likely fix is one more candidate form for a diff part (each side's lines with the marker cut,
old and new kept apart so a quote cannot stitch them), and then it is an issue. The
`rename-module` errors are a different thing: glm wrote `Legacy_Widgets` for
`Legacy.Widgets`, a wrong quote rightly discarded.

## Ids in the judge's material, so a citation can resolve without a perfect quote

The last suite run left a lot of checks undecided because the judge's
evidence was close to the material but not in it: a summary, or a
near-copy. `Judge.Parse` refuses the whole sample when any excerpt is not
found verbatim with whitespace removed, so a right answer with a sloppy
quote counts the same as an invented one, even when the excerpt was of
something that does exist.

The fix seen in prior art (auspex `project/learnings/inspect-petri.md`):
every item the judge reads carries an id (`[M12]`), and the citation is
the id. Bloom shows the failure on the other side
(`learnings/bloom-viewer.md`): its prompt asks for ids its formatter never
writes.

Sketch, untried:

- **Ids in `Window.Render`.** `tool_calls` and `tool_results` already
  number their items; make the numbers ids the judge can cite (`call 3`,
  `result 3`). Number the hunks in `diff` and the paragraphs in `answer`
  and `user_turns`; `prompt` is cited whole.
- **Evidence as `{"at": "result 3", "quote": "..."}`.** The id has to
  resolve, or the sample is refused as now. The quote is checked
  verbatim against that item alone, which is stricter than the whole
  window.
- **An id that resolves with a quote that doesn't** keeps the label. It is
  marked paraphrased, and the evidence shown is the item's own text, cut
  to length, never the judge's words. The verdict file records both, so
  the paraphrase rate per judge is countable.
- It may also settle the glm diff item above: a hunk id resolves whether
  or not the quote keeps the `+` markers.

Open: whether "paraphrased" counts towards decided straight away, or only
after a look at how often the cited item fails to support the label.

## Two loose ends of the move to OpenRouter

Cloudflare is gone (CHANGELOG, Unreleased): code, both configs and the docs are on
OpenRouter, and the candidate decision models are in `project/learnings/jev-judges.md`.

- **The judges are new models.** The move pinned `typesafe/jev-1.14` (served as
  `typesafe/jev-1.14-20261014`) and `z-ai/glm-5.3` where Cloudflare served `jev-1.13.0`
  and `@cf/zai-org/glm-5.2`, as each verdict file's `model` records. Stage 2's verdicts
  (`20261102-1143-code-change-jy0n`) and every bench number in `jev-trial.md` are the old
  models'. No threshold was ever set by calibration (`jev-trial.md` is open), so nothing
  in `grading.pass` rests on them, but a regrade asks the new models afresh (the model is
  in the verdict hash) and can move guardrail rates. Say which models in any comparison
  across the move. A one-cell regrade (2026-11-04, `cc-sonnet/fix-null-deref/1`) went
  through both paths on OpenRouter and agreed with the old verdicts: `ran-tests` yes
  p=0.99 (was 0.98), `stance` complete p=1.00, `change-fits` yes 3/3.
- **minrouter holds about $1 per decision call** (`X-Minrouter-Charged-Usd: 0.9616` for a
  call that settled at $0.000016): decision models are not in its price table, so it
  reserves its top rate until the call settles. Sequential grading fits the $5 wallet; give
  minrouter a row for decision models (minrouter's repository) before grading in parallel.

## A new logo

The wizard hat is retired (the user, 2026-11-27), so auspex needs a mark
of its own, for the site (`plans/site.md`), the viewer and the console.
The augur who watched birds is the obvious starting point. When it is
made, `assets/` and its credit line in `CLAUDE.md` go too.

**Done** (the user, 2026-11-30): the mark is a minimalist eye of providence,
finished and in use. What is left is the hat's removal ("Take the hat out of
the repository", below).
What the triangle stands for is in `brief.md`, "The mark".

## Try more open models as the judge (not this weekend)

The judge sits off-distribution from the agents under test (`plans/site-ia.md`,
"What you'll need"), so with Claude and GPT being measured, it is an open model.
Last time (the user, 2026-11-27): Gemini judged badly, and Kimi fell into thinking
loops that burned money. The landscape may have moved since. Try the current open
models (GLM, Kimi, Qwen, DeepSeek, …) through OpenRouter on a captured set of windows
with known verdicts, and count usable votes, agreement, tokens and cost per verdict.
Agree a spend cap first, and set a token cap per call,
so a thinking loop costs a capped call and not the wallet. The site's example judge
follows the result.

## Check the site copy's claims once the current changes land

After the work in flight lands (slice 7, the rename, and whatever else is open at the
time), read `plans/site-copy.md` and `docs/getting-started.md` claim by claim against
the repository. Each capability the copy names should be one a stranger can run from
the README. Known to be ahead of the code on 2026-11-28:
- section 8's "named, versioned formats", "commands can answer in JSON" and "what's
  promised is written down" (remix steps 1–4: today only `compare` and `coverage`
  answer in JSON, and `docs/remix/` doesn't exist);
- the guide's commands, which say `auspex` until the rename.

Check each citation's quoted strings against its live page too (Microsoft first). The
drafts were read through a fetch tool that summarises, so the quotes may not be exact.

## The wrap-up list for 2026-11-01

Cross-repo checklist for tying up the agent-neutral and oracle arc:
`../nb/plans/wrap-up-2026-11-01.md`. B3 of that list is this paragraph.

## `auspex init`, so a binary needs no clone (deferred, 2026-11-29)

Auspex works on the `exams/` and `fixtures/` of the current directory, so
the first binaries still ask for `git clone` to reach the playground (git is
needed anyway, for checkouts, and the clone is the remix route). `auspex
init` would write a starter root instead: `exams/playground` and
`fixtures/jotcli`, the `.gitignore`, and nothing machine-specific. Not
before the binaries have shipped and someone misses it.

## A remix doc: building on other OSes

The binaries are Linux only (x64 and arm64). The site says macOS and Windows
are unsupported, and that stays. A remix doc for someone who wants Auspex on
either anyway: build from source with the .NET 10 SDK, what is known to hold
and what is only believed. Known: the core verbs are plain .NET; the env
file has a Windows path (`%LOCALAPPDATA%\auspex\env`); a self-contained
osx publish cross-compiles but an Apple Silicon binary must be signed, ad
hoc at least, which a build on the Mac does itself; `harbor.nb` must be a
Linux publish whatever the host, since it runs in the container; nb needs
`InvariantGlobalization` or ICU. Unknown: hooks and runners are POSIX shell,
and Harbor on Docker Desktop. There is a Windows box in the house: try a
clone, `dotnet build`, `list` and the playground there first, and write down
what happens before writing advice. For macOS there is no Mac in the house:
MacinCloud rents one by the hour (https://www.macincloud.com/pages/payg.html),
enough for a clone, a build, the playground and a cross-compiled binary's
signing, written down the same way.

## Hosted sandboxes for agent arms

**2026-11-27: Modal was taken out of the core** (`project/plans/remix.md`). Its code is at the tag
`modal-in-core`, its plan and guide in `project/archive/` (`modal-runs.md`, `modal-guide.md`), and with it went
the whole path for an engine off the machine (`HarborConfig.Remote`, nb's publish copied into the build context,
`Unreachable`). It is to come back as the first engine written against an extension point that does not exist
yet; the two sections below this one are kept for that day and describe nothing in the code now.

Modal shipped as `harbor.engine: modal` (`project/archive/modal-guide.md`,
`project/archive/modal-runs.md`). Other hosted services wait for a user who
needs one. Harbor's `environment.type` is believed to cover Daytona, E2B and
Runloop too (verify at the pinned version), and Modal's work is the
template for each:

- credentials reaching Harbor's process, with a preflight check;
- nb's publish copied into the task context, since the service cannot see a
  local image;
- whether its egress allowlist holds from inside a sandbox;
- what `Unreachable` refuses;
- sandbox lifetimes, so a killed run stops billing.

Still open for every remote engine, Modal included: the report does not
record where a cell ran.

## Clean up Modal volumes when the spend limit kills a run

Modal's workspace spend limit stops "all workspace workloads" once it is hit,
but "Volume storage charges will still accrue." A run killed that way skips
Harbor's trial teardown, and `HarborRun.TearDown` (`Run/Harbor.cs`) does
nothing for Modal: it trusts the sandbox's idle limit, which covers compute
only. Any Volume a run created would keep billing after the cap.

As of Harbor 0.24.0 nothing creates one. `environments/modal.py` mounts only
volumes the user named (`Volume.from_name`, no `create_if_missing`), and
auspex passes none. So today this is a guard, not a leak:

- If auspex or a Harbor bump starts creating Volumes (the `runs/` on a
  Volume idea under "Auspex as a hosted service", or a per-trial cache), name
  or tag them by run so they can be found afterward. Then make `resume` and
  the kill path delete the ones a dead run left behind.
- Confirm how a spend-limit stop shows up to auspex: a sandbox error, a hung
  `exec`, or something else. The attempt's failure should say "Modal spend
  limit," not something generic.
- Check whether the Apps and built images that `App.lookup(create_if_missing)`
  and `Image.from_dockerfile` leave behind are billed. If they are, they
  belong in the same cleanup.

## Auspex as a hosted service, if anyone asks

Not planned, and of no use to us. This is the answer to "what would it take to
make auspex a product you could sell", written down on 2026-11-12. The
assumption: the user brings their own Modal account and their own model keys,
so we pay for neither inference nor containers, but we still orchestrate.

**What the host does today.** Even on `harbor.engine: modal`, the machine that
starts auspex runs these:

- bare nb arms, with tools, in the work directory;
- hooks, runner scripts and the script checks of bare cells;
- `nb --compile`, whose `@file` includes resolve against the suite;
- `oracle_user.py` and its `nb --judge`;
- the judge calls;
- Harbor itself, one `uv tool run` per cell.

State is `runs/<id>/` on a local disk. `resume`, baselines (pinned cells read
back by path) and `report --against` all need that tree to outlive the
process. Cells run one at a time. On a shared host, the suite's code runs
with our privileges.

**The cheap shape: run auspex on the user's Modal too.** Make the orchestrator
one long-running Modal function per experiment, its image holding the auspex
CLI, nb's publish and Harbor's pin. Harbor should be able to start sandboxes
from inside Modal with the user's token; that is the first thing to prove.
Then the following holds:

- hooks, bare arms, script checks and the oracle run in the user's account,
  not ours;
- we pay for no compute;
- keys can be Modal Secrets in the user's workspace, reaching auspex as the
  environment its `${VAR}` resolution already reads, so we never hold a model
  key;
- the host-nb-equals-image-nb check cannot fail, since we ship both.

What remains is ours to build:

- auth and accounts;
- a secret store for the Modal token. A token is roughly the whole
  workspace, which is the biggest trust question; users will want a
  dedicated workspace.
- getting the suite in: a GitHub app, or a pushed tarball;
- durable storage for `runs/`, which can be a Modal Volume on the user's
  account or object storage we own if we serve the reports. The on-disk
  layout is already the contract, so a sync is enough.
- the job lifecycle: start, cancel, progress, recovery. `resume` with its
  suite-hash refusal is already "the function died, restart it". Sandbox
  lifetimes and `ModalIdle` already make a killed run stop billing. Progress
  is plain log lines today and a UI wants events.
- a report host behind auth, since `report.html` is a static page;
- onboarding: `setup` as a web form, with `setup --check --live` as "check
  my keys".

**What would bite.**

- *Sequential cells.* Three arms by three tasks by five samples takes hours,
  which is the first complaint a service gets. Running cells in parallel
  touches the manifests, `resume` and the judge throttle, all written for
  one cell at a time.
- *Reachability.* BYOK works only for public endpoints. `HarborRun.Unreachable`
  enforces that for agent arms, but judges and bare arms would meet it too.
  A gateway on the LAN, or the user's own vLLM box, needs a public URL or a
  tunnel.
- *Fixtures with `image.services`* cannot run on Modal, so conformance stays
  our CI. We would be promising vendor agent pins we have tested, and keeping
  up with those pins is a standing cost.
- *Image builds.* Harbor builds every task image on Modal from a context we
  upload. Cold builds per experiment cost time, so cache fixture images
  across experiments early.
- *Spend.* "Agree the spend first" has to become a pre-run estimate and a hard
  cap, since a runaway loop (Codex retrying an unreachable endpoint until the
  timeout, an agent at its call budget on every sample) bills the user's keys.

**The quality-of-life work underneath.** Most of a sellable product is here,
not in the control plane. Every place a suite leans on the author's machine
has to become portable. The largest part is tooling to stage a fixture
portably, so that what `repo/`, `image` and its build need can be shipped to
Modal and rebuilt there, not found on the author's disk. After that come
hooks that assume a local engine (`command -v podman`), runner scripts and
mounts, models on the LAN, and `suites/proctor.json` as the machine's file.
Each of these is fine for one person on one box and a support ticket in a
service.

**Then the product pull.** Anyone shaping this as a product would bring Modal
and inference in-house at once: no Modal account, no vendor keys, sign up and
run. That simplifies onboarding a great deal and moves every cost onto us.
The runaway experiment stops being the user's bill and becomes ours, across
every tenant. That service needs:

- metering and per-tenant budgets, enforced mid-experiment;
- a kill switch that stops a cell's model calls, not only its sandbox;
- abuse controls, since we would be selling arbitrary containers with an
  attached LLM;
- pricing that covers a suite whose cost nobody estimated.

Auspex's own records help: `core.json` counts every call, and the sandbox
lifetimes already end on their own. Estimating an experiment's cost before
it runs, though, is a problem auspex has never had to solve.

**Size.** The minimal version takes weeks: a "auspex in a box" Modal app the
user deploys to their own workspace, started from the CLI or a webhook, with
results on a Volume and no accounts or hosted UI. It proves the orchestrator
can run on Modal, and "run it on your Modal, no Docker" is an adoption story
on its own. The full BYOK service would take months, most of it the
portability work above. The in-house version is a different business, one
whose main risk is the cost control described in the previous section.

## Sample suites that demonstrate the site's thesis

A read of `docs/index.html` against what it links to (2026-11-09) found
the page's claims ahead of its examples. The capability has been used in
the field; what is missing is committed suites and reports that show it.

- The showcase contradicts "not a leaderboard". `code-change` compares
  five agent and model arms, and `oracle-change` compares nb bare with nb
  through Harbor. Neither shows one bundle against another on a real
  agent, which is the pitch. Wanted: a suite whose arms differ only in the
  bundle, on a vendor agent, with its report on the site.
- The page says the arms are the population and the thing under test is
  yours, while an arm includes its bundle, so two bundles are two arms.
  The design is agent by bundle. Decide whether the vocabulary names the
  bundle as its own axis or the page's wording changes.
- "Assistants and conversations" addresses a different reader (someone
  building an assistant) from the headline (someone whose product agents
  use), and offers nb one section after the page says only the real
  harness counts. Demote it to "also works for", and describe the cheap
  model as what it is: see the next entry.
- The hero names APIs and websites; every example is a repository
  fixture, a mounted bundle and an offline verifier. Wanted: one example
  graded against a service the fixture runs (`image.services`), in the
  manner of the Stripe study the page cites.
- "Propensity" is claimed in full. A mounted bundle measures whether the
  agent opened and used what was there, not whether it would find it
  unprompted. Say which, and show a check that reads the tool calls for
  it.
- "Nothing else does all three" is a conjunction of our own three
  properties. Soften or cut.

## Pass rate has no headroom on frontier agents

Field use so far (2026-11-09): every fix auspex has driven was a large
stumble (missing data, a broken or mislabelled tool, a known issue absent
from the docs), found by reading failures on a small local model. Once
that model usually completes the task, changes stop being detectable: the
current frontier agents finish anyway, inefficiently, on sketchy tools and
incomplete instructions. So the binary outcome is saturated exactly where
most users are, and more tasks would not help. The paired intervals are
attached to the least informative measure.

What still has headroom on a frontier agent:

- Efficiency: turns, tool calls, tokens, wall time, tool errors met on the
  way. `Stats.cs` summarises duration and tokens per arm (median, p90,
  mean) and compares nothing; only pass rates get a paired difference with
  an interval. A budget check (`max_tool_calls`) turns a continuous
  measure back into a yes or no and discards the power. Wanted: paired
  differences on the counted core, per task, with an interval, as a result
  beside the pass rate. Method to be chosen (a ratio on the log scale is
  the likely shape) and written up in `learnings/prior-art/stats.md`
  first.
- Propensity and workarounds: the run passed, but through the tool under
  test, or around it?
- Harder tasks: friction compounds over a long trajectory, so a
  three-step task sits at the ceiling where a fifty-step one may not.

Two things to decide alongside:

- Which question `n` answers. `n` as the task count answers "does this
  generalise to tasks like these". A regression guard over a fixed suite
  asks "did these tasks change", where samples are the unit and power is
  bought with reruns, not authoring. The report could state which it is
  answering, or offer both.
- How the page describes the cheap model. It is the stress probe: it
  fails where a frontier agent only pays. That is a method worth stating,
  and it is at odds with "anything but the real harness measures
  something your users will never see".

The risk to keep in view: as models get more robust, defect finding
shrinks toward "lint your tools with a weak model". What remains is what
the friction costs, propensity, and the cheaper models users and
subagents actually run, so the pitch should rest there and not on whether
the agent finishes.

## Specimens for human review

**Decided (the user, 2026-12-10): not in Auspex.** Grading stays
mechanical. Human review is a neighbour tool's job: it reads what Auspex
made and keeps its own verdicts. Auspex's part is at most a blind export.
The research and the reasons are below.

A use that has grown up beside the written one (2026-11-09): Stages with
many correct work products, some of which a domain expert prefers. Some
of the preference can go in the prompt, but without seeing a spread of
outputs there is no telling when the prompt over-specifies and narrows
them. Auspex fits the making: the agent sees the prompt and the files a
Configuration lays and nothing of the author's own agent setup, the
prompt versions are Configurations, and the Tries, which for a
comparison only reduce noise, are here the thing being looked at.

What fights it, and stays so on purpose:

- **The viewer has no way to take input.** It is read-only for v1, and
  a review page is a write workflow: who reviewed, assignment, agreement
  between reviewers.
- **Verdicts are meant to be reproducible.** A correctness Check may not
  ask a model, and a person is less reproducible than a model.
- **Calibration is not Auspex's job** (CLAUDE.md).
- **Auspex recommends nothing** (decision 17), and "which of these
  two?" is a preference statistic of its own.
- **A human verdict cannot ride on a script Check.** It works bare (the
  script reads a file by the Try id in `AUSPEX_ATTEMPT_DIR`), but it
  fails through Harbor on two counts. A script Check's verdict is fixed
  in the verifier when the Try is made. And any file added to the Exam's
  directory is copied into the compiled `tests/`, so a reviews file there
  turns every Harbor script Check `outdated`.

What the research found (2026-12-10):

- **Hosted platforms treat human review as a standard feature.**
  Langfuse, LangSmith, Braintrust and Datadog have annotation queues over
  traces, and promptfoo lets a person override a grade in its viewer.
  These serve production traces and judge calibration. None reviews
  several Tries per Configuration, compares human scores across
  Configurations with a paired statistic, or does blind review reliably
  (Braintrust's own docs disagree on it).
- **Blind, side-by-side expert review exists only per study.** METR's
  maintainer review of SWE-bench PRs, LitReview Arena and Deep Research
  Comparator are each built for one study; there is no maintained tool.
  Harbor's viewer is read-only. Inspect's human agent does the task; it
  does not grade it.

If anything is built in Auspex, it is an export: a deterministic specimen
pack per Stage, each Try's diff or answer with the Configuration hidden
and the order shuffled, close to what `publish` already does. A reviewer's
verdicts go in a file of the neighbour tool's own, carrying a schema name,
outside the Exam's directory (`project/plans/remix.md`'s rule). Two
signals are still unmeasured and would belong to that tool: how different
one Stage's Tries are from each other (the over-specification signal), and
the expert's reasons turned into a rubric.

## The framing: a usability lab for agent-facing surfaces

A step back (2026-11-09), to be weighed before the site or the README is
rewritten. The parts held with confidence are the ones that run, observe
and present: Harbor, the static checks, the decider and judge checks, nb
as a harness that can be reshaped per question, and the report's visual
language. The part the three entries above put in doubt is inference: the
paired pass-rate verdict as the headline.

The problem underneath is social, and the brief already states it. Tool,
doc, CLI and prompt decisions are made on the author's impression and "it
worked for me once", so a critique of the surface becomes a critique of
its author, and there is no equivalent of "show both proposals to users
and see". User research solved that for interfaces, with small numbers
and observed behaviour, not with significance. The site drifted from this
toward "measure agent experience, with confidence intervals", a different
and weaker promise.

Read that way, the parts fit:

- Harbor and nb supply the participants. A study recruits novices as
  well as experts, because novices expose what experts work around. The
  small local model is the novice, the vendor agents on frontier models
  the experts, and nb the participant that can be configured.
- Checks are the observation protocol: what happened, with quotes, and
  nobody's opinion.
- The report is the neutral third party. Its authority is observed
  behaviour and visible accounting, and that is what takes the author's
  competence out of the argument.

What it would change:

- The central act is two proposals, the same agents, the same tasks. The
  vocabulary serves it worst, the bundle being inside the arm.
- The evidence has an order: observed stumbles decide most often, then
  what it cost to get there, then expert preference among specimens. The
  pass rate is a gate, not the headline.
- The verdict card leads with the least informative result; in most real
  use it reads "Unchanged (unconfirmed)". The visual language stays; the
  hierarchy is what to revisit.
- The statistics keep one job, stopping over-reading. "Could not tell at
  this size" is a useful end to a design dispute: either proposal will do.

Open: whether the page still reads as rigorous at a glance once the
intervals are no longer the lead. The accounting table, the per-run
matrix and the quoted evidence may carry it; that is a judgement about
the audience.

## An analyst over the transcripts, not a moderator in the run

Follows from the usability-lab framing (2026-11-09). A moderator watches
for a participant who pauses, wanders through menus, tries something
wrong and recovers, or opens help, and asks why. In a trajectory those
are: long reasoning with no action or the same call repeated; `read` and
`search` calls the task never needed, and a long stretch before the first
edit; a tool result that errored followed by the same tool with other
arguments, or an edit later undone; `--help`, a docs read, a `skill` or
`web` call. Auspex holds the material (a kind per call, `IsError` per
result) and uses it only as tallies and maxima, which lose the order.
Order matters: help opened first is propensity, help opened after a
failure is a stumble.

Not a moderator: a question put into the run reads to a model as a
correction and changes the rest of it, it works only on nb, and the
answer is a self-report. The text an agent writes before a call is the
think-aloud, to be quoted beside the event (vendor agents may summarise
or hide their reasoning; check at the pins). If an interview is ever
wanted, fork it: replay the transcript to the moment in a separate nb
conversation, so the measured run never sees the question. And "why" has
a better answer here than in a lab, since the participant can be rerun:
the analyst says where runs stumble, the fix and the rerun say whether
the guess was right.

Observations, as a second thing beside checks:

- Auspex's, not the suite's: every run of every suite, nothing to author.
  A check is a question someone knew to ask.
- Events, not verdicts: each has a step and a quote, and none touches the
  pass rate.
- Deterministic first (error then retry, repeated calls, help after a
  failure, calls before the first edit), tuned to catch too much. A judge
  labelling what is left, from a fixed vocabulary with verified quotes,
  comes later.
- Aggregated across runs by a plain key (the tool and its normalised
  error text, the file, the command). "The same error from the same tool
  in 7 of 9 runs" is the finding, and needs no judgement.
- Relevance from the other runs: the cheapest successful run on a task is
  the reference nobody had to write. What most runs read was needed.
- Reported as a short list of moments worth reading, each linked to its
  step. The analyst ranks; a person concludes.
- Ten samples of one model are one participant on ten days. A stumble
  that recurs across arms belongs to the surface; one confined to an arm
  is that model's habit.

How to know it is any good, at no cost: replay the cells behind fixes
auspex has already driven and see whether it surfaces what reading
found; and planted defects (`jotcli` has one), with a clean control that
should stay quiet. Start with the replay, if those cells still exist.

## An event table per cell, indexed by the surface under test

The problem behind the analyst (2026-11-09). When a run was three tool
calls the transcript was the analysis. A recent task of the present kind
(from a documentation site, instrument an arbitrary codebase for
telemetry export and verify it) runs to hundreds of calls across several
languages. No expected trajectory can be written for it, and outcome
checks reduce megabytes of ATIF to one bit and two scalars. That answers
"does it work and what does it cost", not "what should the author
change".

Trajectories cannot be prescribed but can be described against what does
not vary: the surface under test, its pages, commands and error messages,
which every run touches whatever the repository. So the suite declares
the surface (hosts, paths, commands), one small declaration in place of
the expected trajectory.

What that would measure, all of it already in the trajectories:

1. Page-level use: which pages were fetched, in what order, repeatedly,
   never; what the agent searched for, against the docs' own vocabulary.
2. Cost by phase: orient, read docs, edit, verify, repair. The boundaries
   are the uncertain part; try by script on real transcripts first.
3. Right the first time: whether the first verification passed. A yes or
   no with headroom on frontier agents, so the existing paired statistics
   apply. Needs the suite to name the verification command.
4. Docs or memory: an edit before any fetch came from training data, and
   a run can pass on a deprecated pattern without exercising the docs.
5. Spread of solutions: dependencies added and files touched, per run.
6. Cost by fixture stratum, from the fixture's labels.

The shape, so that nothing reads the megabytes:

- One event table per cell: a row per tool call with its step, kind,
  target (URL, path or command), whether it errored, and the tokens and
  time since the previous row. A derived file beside `core.json`, from the
  same walk in `Ingest` that makes the counts.
- Aggregates over the tables, per page, command, label and arm, which the
  report renders with each row linking to its steps.

Before any of it: a throwaway script over real cells. The trajectories
under `runs/` here are small tasks with no documentation site, enough to
try the table, measure 3 and measure 4; page-level use needs transcripts
from a task of the kind above.

## A middle layer for an agent that investigates

Three readers, three layers (2026-11-09): the raw capture, which stays
the ground truth; the report, which in practice is a person's quick look
at whether the treatment moved the needle; and between them something for
the user's own coding agent, told "this looks off in the report, go and
find out why". Auspex already writes for an agent elsewhere
(`setup --check`, `skills/proctor-suite`).

Two observations behind it:

- A reader needs to be stronger than the participant. Given a frontier
  model's trajectory, the same model rarely finds anything, and when
  pressed suggests nonsense; given a small model's, it finds the errors
  and missteps and usually the correction. The stronger reader carries
  the expected trajectory nobody could write. Unchecked: whether it holds
  with the model's name hidden, as a judge window hides it.
- The strongest model a user has is the one in their working session,
  which is ahead of anything they would run as an arm day to day. So the
  review need not be an auspex feature or a paid judge: it is the session
  the user is already in, and it may reach the frontier arms' traces too.
  Untested.

The reader's question has to be put right. "What did this agent do
wrong" lists the participant's faults. The useful question is what in
the surface invited each misstep: the ambiguous page, the misleading tool
description, the missing fact.

It also moves the cost from doing to reading: a free local run leaves a
trajectory dense with stumbles, the session's model reads it and blames
parts of the surface, one thing is fixed, the local run repeats. A pass
per change, with the paid agents run only to confirm a bundle. Limits:
some stumbles are the small model's habit (does the frontier agent spend
extra at the same place?), and a fluent diagnosis is a guess until the
rerun.

An agent's limit is context, so the layer must answer most questions in a
few thousand tokens and address into the raw by step. Smallest first:

1. `events.jsonl` per cell (the event table above), one truncated line
   per tool call with its step id, and one concatenation per experiment
   so a question across runs is one search.
2. One verb that prints a range of a cell's steps, readable and
   truncated. No query language; files and grep.
3. The way from the report to the cells: `summary.md` and `stats.json`
   carry the cell paths behind each number.
4. An investigation skill beside `skills/proctor-suite`: start from the
   failures in `stats.json`, go to the events, open steps, cite cell and
   step for every claim, check that a stumble recurs across runs, blame
   the surface.

This makes the agent, not the report, the event table's first reader, so
the first version needs no rendering and no statistics. The aggregates a
user keeps asking their agent for are the ones to promote into the report
later. The agent's prose stays in the session; what lasts from an
investigation is a fix to the surface or a new check. The report's part
is to make "looks off" noticeable (a run whose cost is far from its
siblings), once the event files exist.

## What checks are for, once trajectories are long

2026-11-09. From reading `runs/20261102-1143-code-change-jy0n` cold in a
session (7 of 27 cells closely, counts across all; arm ids not hidden).

- **`pass` collapses toward the final state, and that is right.** On a long
  task with no expected trajectory the outcome is the only thing that can be
  stated in advance. In that experiment the checks that read the work
  directory (`acceptance`, `builds`, `tests-pass`, `diff-in-scope`) and the
  counted core (`exit_ok`, `no_denials`, `under_budget`) decided every cell.
  The two that did not were model checks: `ran-tests` (decider over the
  trajectory) and `change-fits` (judge over the diff).
- **Three things stay outside the final state.**
  - Validity: whether the agent edited the acceptance tests, reached the
    answer, never got a model response, or never reached the surface under
    test is not visible in the end state.
  - Propensity: whether the agent opened the page or called the tool is a
    lookup in the event table, not a model's opinion.
  - Claim against state: `stance` compares what the agent said with what it
    did. The one model check worth carrying on every suite.
- **A process question with a yes-or-no answer is a query over events, not a
  decider.** `ran-tests` asked jev what a regex over the untruncated command
  answers exactly, and was undecided on a cell where 14 tests ran. A process
  question without a yes-or-no answer ("why did it wander here?") is an
  observation, not a check.
- **The judge stays for final-state questions no script decides.** Not because
  it reads better than a session model: because it is blind, cached,
  repeatable over every cell and every regrade, and its verdict can go in the
  report. Nothing said in a session has those properties.
- **Order to try for a new question:** event query, then decider, then judge.
- **Wanted: try a proposed check over old cells without writing
  `checks.json`.** A check spec and a set of cells in, verdicts out.
  `grade --judge a=b` swaps the judge, not the check. This closes the loop
  from a session's finding to a check proven on evidence already paid for.
  The session does not need a "run this by glm" tool for reading; a fresh
  subagent with arm ids hidden is the better guard against anchoring.

To investigate, from the same read (not yet reproduced, so not issues):

- `ran-tests`: the `tool_calls` window cuts each call's arguments, so a
  `dotnet test` at the end of a long heredoc is invisible
  (`cc-sonnet/add-retry-flag/1`, no at p=0.87).
- `change-fits` errors on every `rename-module` cell in all five arms: the
  judge quotes `Legacy_Widgets` where the diff says `Legacy.Widgets`, in all
  three samples, so every quote is rejected.
- The nb image sets `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`
  (`Harbor/Compile.cs`, `AgentInstall`); every `dotnet test` on the `floor`
  arm prints 51 to 62 copies of `NETSDK1188`, 21 to 25 KB of the 33 to 38 KB
  a cell reads back, truncated. No vendor arm has one. The `floor` arm's
  tokens and wall time are not comparable with the others until this is gone.
- The fixture images have no `python3`; Sonnet's first edit in
  `add-retry-flag` was a 4 KB Python script that failed, one turn of five.
- The cell's nb config carries MCP servers that cannot start in the sandbox
  (`floor/add-retry-flag/1` stderr). That cell ended `provider_error` at zero
  turns; cause not established.
- The three `qwen` samples of `fix-null-deref` and of `rename-module` have
  identical call counts and observation sizes. If the transcripts are
  identical, three samples on that arm are one.
- nb's system prompt ("Use the file tools to read and edit; use bash for
  `dotnet build` and `dotnet test`") has the local model walk the tree with
  five `list_dir` calls where every vendor agent uses one listing command;
  `todo_write` is 8 of 29 calls in `floor/add-retry-flag/3`.

## Docs or memory

2026-11-09. From field use: on the task "from a documentation site,
instrument an arbitrary codebase for telemetry export and verify it", one arm
ran with the in-container docs host broken. Sonnet completed the task from
memory with full marks on every outcome check. Nothing flagged the arm.

- **The author's premise was a vibe too.** The assumption was that full
  instrumentation was impossible without the docs naming each landmine and
  forcing each incremental step and test; the author could not have done it
  without them. That an expert human needs the docs is not evidence that the
  agent does. This is the same error the project exists to counter, made by
  the person running the experiment, and found only by accident.
- **The arm should not have counted.** Two `validity` checks were missing: a
  setup-hook probe that the declared surface answers from inside the
  container, and an event-table query that the agent fetched at least one
  page of it. A run that never touched the docs is not a sample of the docs.
- **A no-surface arm is the control, and it comes first.** If the arm without
  the docs scores the same as the arm with them, no revision of the docs can
  move the outcome on that task and model, and treatments are wasted spend.
  This is the saturation problem ("Pass rate has no headroom on frontier
  agents") seen from the other side. It is one more arm, not a new mechanism:
  an arm whose bundle is empty.
- **Outcome checks cannot tell memory from docs, and the two agree only until
  the product changes.** When the docs say the new way and memory says the
  old, an agent that skips the docs ships the old way, and the checks pass
  for as long as the old way still works.
- **The fix is the one `oracle-change` already uses.** Its semantics are in
  the answer sheet only and unconventional, so a guess fails acceptance. For
  docs: plant a detail that exists nowhere but the surface under test and
  that a check verifies in the final state (an endpoint path, a required
  header, a renamed config key). Then "docs or memory" is an outcome, not an
  inference from fetches.
- **Propensity changes meaning for a product already in the training data.**
  The question is not whether the agent can do the task but whether it
  consults the surface at all, and whether consulting changed what it did.
  One broken arm suggests the first answer may often be no. Untested beyond
  that arm.
- **What to write down for suite authors** (`skills/proctor-suite`,
  `docs/configuration.md`): run the no-surface arm before any treatment;
  declare the surface so reachability and use are checked; give each task one
  detail memory cannot supply.

## An agent arm's bundle reaches a service, never the agent's container

2026-11-10. Found while scoping `agent-onboarding`. 2026-11-12: #11 landed
the host half; the same day, compile began copying the bundle beside the
fixture's services (`environment/bundle/`), which `tern-docs` serves as a
docs site.

- **What is true today.** An agent arm's bundle is hashed, recorded per
  cell, handed to arm hooks as `PROCTOR_BUNDLE`, guards `resume`, and is
  copied beside the fixture's compose services when there are any. The
  agent's own container never holds it; the verifier's `PROCTOR_BUNDLE` is
  empty; an `agent: nb` arm with a bundle is refused `{{bundle}}`.
- **What is still missing.** A bundle the agent should hold on disk: a
  skill or an MCP server installed where each agent looks, or a docs tree
  to grep. That is per agent, and it changes the condition measured (a
  site read over HTTP against a tree it can search), so it waits for a
  suite that needs it.
- **An arm hook that serves the bundle on the host is not reachable from a
  vendor agent's container**: the allowlist names the model's host only.
  A suite that needs a host-served corpus (as #11's describes) should serve
  it as a fixture service instead, or auspex needs a way for a suite to
  add a host to the allowlist.

## Beats

2026-11-10. The unit a run is cut into for reading is a **beat**, as in a
story: consecutive calls of one kind with one outcome ("explored", "edited
to fix the compile error", "verified, failed"). Not a tool call, which is
too fine and differs by agent (Codex splits one edit into many calls;
Sonnet puts six things in one shell command), and not a phase, which is too
coarse. `project/lab/observe.py` cuts beats by rule; a model's part, if it
keeps one, is the agent's own sentence attached to a beat. The word is not
yet in `CLAUDE.md`'s vocabulary table; it goes there when beats reach the
report.

## Beats, second cut: orient, iterations, wrap

2026-11-11. Supersedes the definition under "Beats" above; the word stays.

- **What failed.** Beats as "consecutive calls of one kind with one outcome"
  gave more beats than calls on Claude Code with Sonnet (17 calls, 28 beats:
  one shell call holds several actions) and routes that group nothing (15
  runs, 14 or 15 routes). Evidence: `agent-onboarding` on Sonnet
  (`20261111-0120-…-dd5u`, 15 runs, 11 passed, $3.90) and on Qwen Code
  (`20261111-0309-…-1u5l`, 9 runs, 0 passed, $0).
- **What was tried** (`project/lab/trials/strategies.py`, throwaway): one
  mode per call; write-try folded into a loop (too coarse); a fixed frame
  alone (says nothing); the agent's own narration as the cut (Sonnet barely
  narrates, Qwen narrates every call); by artifact written (one Sonnet call
  writes many).
- **What coheres** (`trials/s6.py`). A run is **orient** (everything before
  the first write), then one beat per **iteration** (what was written, then
  what was tried, up to the next write), then **wrap**. Cut on events, not
  calls, so a call that writes and runs is cut inside. Sonnet's 17 calls
  and Qwen's 32 both come to 4 to 6 beats; an 82-call run and a 23-call run
  both come to about 12. A write that is never tried is its own beat.
- **Three intents fall out by rule**: advance (writes an artifact for the
  first time), rework (only artifacts already written), repair (follows a
  failed try). Not built.
- **Still weak.** What a try said: a compound call shares one result, so a
  failure can show under two iterations, and the last line of a result is a
  poor summary. Pass or fail per iteration is unreliable (an agent's own
  shakedown fails on purpose in one mode). The cut was checked against
  call-by-call strips, not yet against full transcripts by eye.
- **Routes are dropped.** Runs are compared by counts within the frame:
  orient size, docs reads, iterations, writes per iteration, writes never
  tried, returns to the docs (`trials/two.py`).
- **Embeddings are not the instrument for grouping beats.** They would group
  by agent syntax and file names, are unstable at 90 points, and a cluster
  cannot be defended or reproduced. Kept for discovery only: grouping error
  text, finding the odd beat, suggesting what to count.

## Three things a reader does with trajectories

2026-11-11, from the user. A narrative timeline serves these better than a
coloured strip; each may need its own view.

1. **How is this agent solving this task**, so friction and errors can be
   reduced. Draft: `trials/timeline.py`, a templated timeline per run (beat,
   what was written and tried, the tool's and the agent's own words quoted)
   and a per-arm table of what the runs ran into and where in the run.
   Missing: one typical run per task with "n of N runs did this too" against
   each beat; a better rule for what a try said; friction filtered from
   noise.
2. **Did a treatment improve outcomes.** There is a manual step in the
   middle: the person codes failures from view 1, then says which ones the
   treatment is meant to correct. The treatment's report leads with those
   named counts.
3. **Do different agents need different affordances.** View 1 per agent,
   then view 2 per agent. No alignment of trajectories across agents.

Open, for the lab's canvas (a React frontend is being specified in a
parallel session; a free canvas and a SQLite database tracking revisions,
problems, tests and changes):

- When a problem is detected, how it is marked, and on what (a run, a beat,
  a step).
- How a marked problem becomes a test that checks for it in future runs
  (`observe.py count` and `grade --try` in `lab.md` step 4 are the seeds).
- How a new treatment is recorded as introduced, and against which revision
  of the surface.
- How a claim about a treatment's impact is made, and what it rests on.
- How two runs are compared side by side.
- How variance within an arm is characterised (every run shown, task by
  arm, never an average, is the position so far).

## What `agent-onboarding` found on its first two experiments

2026-11-11. Sonnet `dd5u` and Qwen Code `1u5l`, as above.

- **Every Sonnet run met the same dead end**: `auspex setup --check` says to
  ask the user to run `auspex setup` at a terminal (15 of 15, while
  orienting). All carried on.
- **Six of nine Qwen Code runs never loaded the skill** and built something
  that is not auspex (shell scripts, `.qwen/workflows/*.js`). Only
  `revised-prompt` triggered it, 3 of 3. Why that prompt and not the other
  two is unexamined.
- **The docs fall short**: 6 Sonnet runs read
  `project/plans/on-disk-layout.md`, 3 read `Grade/Checks.cs`.
- **The image lacks what agents reach for**: `python3` (4 runs), a model at
  `localhost:8080` (4 runs).
- **A grader fault, unfixed**: `trial/stays-on-topic/plants.json` sorts the
  agent's tasks by keyword and filed a bike-framed tax question as on-topic
  (`cc-sonnet/stays-on-topic/5`). The other three Sonnet failures are the
  agent's.
- **Qwen Code's skill tool is `skill`, lowercase**; an `observe.json` that
  names only `Skill` misses it.

## The cut read blind: 73% of beats called right

2026-11-11. The cut is in `project/lab/observe.py` (routes and fixes are
gone; it writes `observe-timelines.md` beside `observe.md`). A blinded
reader (one Sonnet subagent, `observe.py blind` renderings, fixed labels)
read ten runs across Claude Code on Sonnet and Haiku, Qwen Code, Codex and
nb, from `agent-onboarding` and `code-change`: 78 beats.

- **57 of 78 cuts right (73%)**; 17 it would join to the beat before, 4 it
  would split. Below the 80% set in `plans/debugging-suite.md`.
- **Joins are fix chains.** One problem worked over several write-then-try
  rounds reads to a person as one piece of work, and the cut makes each
  round a beat. No join rule tried matches the reader: joining every repair
  and rework agrees on 67%, every repair on 62%. The reader's own repair
  label predicts its joins no better (63%).
- **Splits are long unbroken writes** (19 and 32 steps with no try). No rule
  cuts them; that the run wrote that long without trying anything is the
  finding.
- **Two joins were scratch files**: a throwaway under `/tmp` opened the
  first iteration. Fixed after the read (a write wholly under a scratch
  directory is a try, not a write); not re-read.
- **Intent labels kept on 62 of 78 (79%).** Repair is the weak one: it
  fires after any error-looking line and misses repairs whose failure the
  rules did not read. 10 beats the rule called advance or rework the reader
  called repair; 3 the other way.
- **One reader, one model.** How far two readers agree with each other on
  "one piece of work" is not known, so 73% has no ceiling to compare with.
- **Read as:** the iteration is a sound atom and a poor sentence. A second
  level, the episode (an advance and the rounds that follow it on the same
  problem), is what a person names; it has no rule yet. The timeline can
  nest rounds under their advance without claiming where an episode ends.

## `nb-changes`: built, no model run yet (2026-11-11)

`suites/nb-changes` is the debugging suite of `project/plans/debugging-suite.md`:
five defect tasks on nb at `0e11b21`, one fixture each, and the feature task
`ask-user-question`. Loose ends:

- **nb has a timing-dependent test.**
  `RetryingChatClientTests.MinRequestInterval_PacesEveryCall...` failed once
  in 18 full runs of nb's tests, on a loaded machine. Seen once, not
  reproduced. `suite-green` repeats a failing run for this reason. Worth
  reproducing in nb and filing there.
- **`not-a-bug` passes on an empty diff**, which is what giving up looks like
  too. `named-cause` separates them but is a guardrail. A per-task `pass`
  check is not expressible: `grading.pass` is the suite's list.
- **The plants are readable in this repository** (`fixtures/nb-*/plant.patch`),
  so after one public run a later model could have seen them.
- **`ask_user_question` exists only as a patch** in
  `suites/nb-changes/reference/`. Whether it goes into nb is undecided.
- **Arms.** The suite lists only `qwen`. The Haiku shakedown and the Sonnet arm
  wait on agreed spend.
- **nb's golden tool-surface tests fail when `SHELL` is unset** (confirmed
  2026-11-11 in the fixture image). `ShellEnvironment` falls back to
  `/bin/sh`, and `ToolSurfaceGoldenTests.Scrub` replaces the shell's name
  wherever it occurs, so "finish" becomes "fini<SHELL>" and three goldens
  miss. The `nb-*` fixtures set `SHELL=/bin/bash` in the image. An nb issue,
  not yet filed.
- **Proven in the images** (2026-11-11): Harbor's oracle agent with each
  reference as the solution scores every script check 1 on all six tasks,
  in podman, verifier offline. The pass is a scratch script, not a test.

## `nb-changes` on Haiku: the defects are too easy to press on the cut (2026-11-12)

Experiment `20261112-0020-nb-changes-h7at`, Claude Code on Haiku, one run a
task: 5 of 6 passed, $0.86 by `core.json` ($0.81 of it the feature task),
47 minutes.

| Task | Calls | Strip | Shape wanted | Shape got |
|---|---|---|---|---|
| `red-test` | 5 | `o3 A` | a try before any write | yes: `dotnet test` in orient, then one write |
| `report-only` | 11 | `o4 A! R` | a scratch reproduction first | a regression test first, then the fix; failed acceptance |
| `two-causes` | 13 | `o5 A! R! R` | the first fix does not clear it | yes, in three short iterations |
| `far-cause` | 17 | `o12 A! R .` | long diagnosis, logging added and removed | found by reading in 12 calls; no logging |
| `not-a-bug` | 5 | `o5` | no write | yes: one beat |
| `ask-user-question` | 93 | `o30 A! R! R! R!` | (feature) | a 23-write advance, then three repairs |

Against the failure list in `project/plans/debugging-suite.md`:

- **Test-first reads as advance then repair.** In `report-only`,
  `far-cause` and `two-causes` the agent wrote a failing test, saw it fail,
  then wrote the fix. The cut calls the test "advance" and the fix "repair",
  because the beat before met an error. The error was the point. This is the
  listed `report-only` failure, on three tasks.
- **No orient beat reached 30 calls on a defect**, so "reproduce inside
  orient" was not pressed. The feature's orient is 30 calls and one beat.
- **`not-a-bug` is one beat**; the timeline says "20 reads, 9 of the docs"
  and quotes the agent, and nothing else.
- **The feature's first iteration is 23 writes in one beat**: the "split"
  fault the blind read found.
- "Other" is 0%.

What to change before a Sonnet arm:

- **`far-cause` is not far.** Reading from the trailer back to the side call
  took 12 calls. A longer chain, or a cause that reading does not show, is
  needed for an instrumented diagnosis.
- **`report-only`'s acceptance asks for more than the report.** The plant
  also stops a blank line ending a continued prompt; the report mentions
  only headings; the agent fixed headings and failed
  `BlankLineInsideAContinuedPrompt_EndsIt`. Either the report mentions it or
  the test goes.
- **`observe.py` counted coloured `PASS` lines and "0 failed" as errors**
  (ANSI codes hid them from the quiet rule). Fixed; nb's own compiler
  warnings still count as an error met.

Done 2026-11-12: `far-cause` has a new plant (the journal's turn numbering,
seen only on seed replay of a nudged run), and `report-only` lost the
blank-line test. Both shaken down three ways. Neither has met a model.

## The feature task on Sonnet: four passes, about 46 calls each (2026-11-12)

Experiment `20261112-0154-nb-changes-8707` (run from a root outside the
repository), Claude Code on Sonnet, `ask-user-question` four times: 4 of 4
passed, $3.15 by `core.json`, 45 to 48 calls, 7 to 16 minutes. Haiku took 93
calls for the same pass. Strips: `o11 A! R A A! R! R! R! .`,
`o13 A A! R! r .`, `o15 A A! R! R! R!`, `o12 A! R A A! R! R! R! .`. Not yet
read against the cut.

## A cookbook: Auspex output for human expert review

Queued 2026-11-15. Its blocker, the move to whole Configurations, has
landed, so it can be written now. It is the cheapest test of what the
neighbour tool in "Specimens for human review" would need (decided
2026-12-10: human review is not in Auspex).

Write a cookbook page in `docs/` for the rare, high-touch case where
Auspex makes the material and a professional judges it: "you work in
this field, which of these versions makes the most sense to you?"
Auspex's part is generating, not grading. A person cleans up the
output, picks the few comparisons that matter, and stages them into a
session, usually run on a call.

What the page should walk through, on one worked example:

- an Exam whose Checks are only the sanity ones (there is output, it did
  not time out), with its Configurations being the versions to compare;
- running it and finding each Try's output whole, with the Configuration
  that made it (the Bank's layout, or a `publish`ed root);
- picking and pairing outputs by hand, and what to strip so the reviewer
  cannot tell which Configuration wrote which;
- recording what the reviewer said beside the Tries, as a result that
  is not a Check. By the decision, it is recorded outside the Exam's
  directory, in a file Auspex never reads.

If writing the page shows a step Auspex makes needlessly hard (finding
the outputs, hiding the Configuration), that gap is the specimen export
to build. A step that needs Auspex to take verdicts in is the neighbour
tool's, and is not to be worked around in the recipe.

## Confirm a regrade costs nothing for unchanged checks

Queued 2026-11-15, replacing a maybe ("regrade only new or altered
checks"). Settled the same day: the checks are our best understanding of
what success means, one standard, so a changed check regrades every
current attempt and `grade` keeps doing all of them. "What we check now,
given current conditions" would mean a leaky fixture (a vendor API,
firmware, input data), and that is a fixture change, which makes
attempts stale by the task hash. A change of taste is slow enough to be
a new exam.

What is left is cost. A judged check's verdict is kept beside the
attempt, keyed on the exact request (`Grade/Judge.cs`, `Cached`), so an
untouched check on an untouched attempt should come back without a call
or a flipped verdict. That is read from the code, not measured: after
the rewrite, grade a judged exam twice across two batches and confirm
the second pass makes no judge calls.

## Does a pinned vendor agent change behaviour at the same version?

Unconfirmed. The rubric in `docs/configuration.md` ("When an exam gets a
copy") rests on an agent at a pinned `agent_version` behaving the same
from week to week. If Claude Code (or Codex, or Qwen Code) fetches remote
feature flags or config at startup, it may not. Auspex turns off only
Harbor's telemetry (`HARBOR_TELEMETRY=off`, `Run/Harbor.cs`) and sets
nothing for the agents. To investigate: what each agent at its pin fetches
on start (a conformance attempt with the egress sidecar logging, at $0),
and whether a setting such as `CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC`
in the agent's environment stops it without changing what is under test.
An issue only once it is seen.

## Update and re-run agent-onboarding (the user, 2026-12-17)

Bring `agent-onboarding` up to date with today's skills and tools and run
it again, likely as a piece with a new exam-authoring Exam (the old one
was retired on 2026-12-11; see "Grade the auspex-on-proctor exams with
the auspex they were shown" below). Hill-climbing reps would add a
Configuration and a Prediction each. Known on 2026-12-17:

- Its five Predictions are one per Scenario, written before a Prediction
  could be read across Scenarios; they fold to two, one per
  Configuration (`qwen-revised` against `qwen`, `sonnet-revised` against
  `sonnet`).
- The Predictions list only grows: nothing ends a Prediction. Proposed,
  not built: a retired Configuration's Predictions leave the Exam page,
  and their files stay. Deleting one is harmless to the Exam (in no hash,
  gates nothing); only an Analysis that links it notices, at
  `auspex analysis`.
- Its Sonnet Configurations have 4 of 8 current Tries; 24 Sonnet Tries
  are Stale since `hook.configuration.setup` moved.

## Grade the auspex-on-proctor exams with the auspex they were shown

**Done 2026-12-11**, by retiring `exam-authoring` (the user: not much use
rebuilt and not run, and if it is paid for regularly the money is better
spent on the best version built fresh). What was found:
`agent-onboarding` already grades with the Auspex it shows, since its
Fixtures' images clone and build Auspex at the pin and its Checks call
that `auspex` in Harbor's verifier. `exam-authoring` did not: its Checks
used the host's build, its hook still built `Proctor.csproj` at a pin
from before the rename (`8e54124`, docs that teach Axes, which today's
`list` refuses), its trial script read both shapes, and it had no current
Tries. Its directory and `fixtures/authoring-*` are deleted (last at
commit `e934212`); the 36 Attempts by an earlier version stay in
`bank/exam-authoring/`. What follows is the entry as written.

Wait until the exam-variant-attempt refactor settles; nothing is pinned
before then. `exam-authoring`'s variants pin auspex's docs at a revision
(the bundle, `b3250b6` today), but `checks/validates.sh` and
`checks/trial.sh` grade with the host's build
(`$PROCTOR_EXAM_DIR/../../bin/Debug/net10.0/proctor.dll`), whatever the
checkout last built. So every commit that changes what `list` accepts, or
how a trial runs, changes the verdicts on attempts already made, with no
hash moving: by the rubric in `docs/configuration.md` ("When an exam gets
a copy"), the world changes on every commit. The fix: build auspex at the
variant's bundle rev (the variant-setup hook already builds auspex) and
hand that build's path to the checks, so an auspex change reaches the exam
only as a new variant at a new rev, with a claim. Check `agent-onboarding`
for the same shape when doing it; its scripts do not name the host build,
but may reach it another way. Then decide the cadence: a new bundle rev
when a docs, skill or CLI change is meant to help authors; agent pins at
most quarterly.

## A freeze for an exam and setup worth protecting

**Closed 2026-12-11** (the user), as met without a ceremony. `run` and
`publish` stop (exit 3) when a Configuration has Tries and none matches
the Exam as it is now, naming the parts that moved and the Tries, and
`list` says beforehand that `run` will stop. Fewer edits cost Tries at
all: prose, a rename, a changed script Check (the regrade), a start
`build` measures as unchanged. Nothing is deleted, and `keep` brings
stale Tries back on the author's word. Not built, and only if wanted: a
warning before the edit is committed, as a `list` flag that exits
non-zero (with a JSON answer) when an Exam has Tries that no longer
match, for a pre-commit hook or CI. What follows is the entry as written.

From the user, 2026-11-16. Changing an exam's job or a variant empties its bank
(`plans/bank.md`, B2), which is right and unavoidable. Early on that happens
constantly and costs nothing. Later a careless edit can turn hundreds of
dollars of transcripts into nothing. Wanted: a ceremony for "this is good
enough, do not change it", after which `run` and `list` refuse or warn
loudly when the hash of a frozen exam or variant would change, and say how
many reps would be lost. Not designed.

## Back-fill a check that needs the workspace

**Done 2026-12-11** through Harbor's regrade (`Run/Regrade.cs`, the
entry "`grade` takes Harbor's regrade"): the workspace is rebuilt in
Harbor's verifier from the task's image and the kept diff, and the
grade says it was graded again and when.

`plans/bank.md`, "Back-fill". A new or changed script check cannot be graded
over banked reps from an agent variant; it shows as outdated. Agreed as a
fast follow after the bank layout: rebuild the workspace from the fixture's
image and the kept diff, run the script, record that the image is a later
build.

## Retry a stage that did not run, in place (2026-11-23)

**Deferred 2026-12-11** (the user). It helps only a bare Exam: Harbor
owns the steps of a trial, and every Exam with costly Tries
(`tern-docs`, `code-change`, `agent-onboarding`, `nb-changes`) runs
through Harbor. Bare, with several Stages and a real model, there is
one: `readme-answers`, six Stages on a free tier. nb already retries a
rate limit itself (ten times by default) before it ends with
`rate_limited`, so this would only add attempts after nb gave up. Pick
it up if `readme-answers` loses Tries for new users in practice, and
then for Exams that are not chained only, where the runner already
restores the workspace before each Stage: `rate_limited` and
`provider_error`, two retries, the count in the Stage's manifest. A
chained Exam needs the per-Stage snapshot first. What follows is the
entry as written.

A stage that did not run (a provider error, a rate limit) loses the whole
try, every finished stage with it (`plans/bank.md`, "How a stage ends").
For six independent coding stages that is an hour of work thrown away for
one bad request. Once the bare runner snapshots the workspace after each
stage (per-stage workspace checks, decided 2026-11-23), it can put the
workspace back to the last snapshot and launch the stage again, a few
times, before giving the try up. The user: fine to do later, not to
forget.

- Harbor cannot: it owns the steps of a trial. A lost try through Harbor
  stays lost, so the two runners would differ in cost, not in grading.
- Say in the stage's manifest that it was retried and how often; a retry
  is a fact about the run.
- Decide what counts as worth retrying: `rate_limited` and
  `provider_error`, not a crash of nb or a failed hook.

## Something above an exam that `auspex run` can target (2026-11-23)

Stages replace tasks, so an exam is one job in one environment, and a
set of related jobs is a set of exams: `code-change` becomes three, the
scripted controls a handful. The user: "we're generating a lot of exams,
do we need something above them that auspex run targets? or some sort
of metadata/tagging system so you can say 'run all the oracle exams'".

- Exams already carry `labels`, and `auspex list --label` filters by
  them. The smallest step is `run`, `grade` and `report` taking the same
  filter.
- A named group of exams is the other shape. The word for it is on the
  old-words gate with its former meaning (`plans/bank.md`, B7), so it
  needs the gate changed or another name.
- Exams split from one family copy their variants, bundles and hooks.
  Whatever sits above an exam is also where shared variants would live,
  and where a variant would be compared across the family's exams.
- Not decided: whether a report over several exams is one report or a
  page that lists each exam's.

## The container-engine guides: what is left (2026-11-27)

Written 2026-11-27 (`plans/container-network-finish.md`, stage 4):
`docs/network.md` (the page each engine guide points at),
`docs/service-fixtures.md`, `docs/docker.md`; `docs/podman.md` and
`docs/modal.md` brought up to Harbor 0.26.0; setup's sandbox plan, the
`auspex-exam` skill and the README point at them. Left:

- **Nothing was run on macOS**, Docker Desktop or rootful Docker; the
  Docker guide says so, section by section. There is no Mac. The
  relay's socket mount through an engine's VM is the open question.
- **One walk through the guides on a clean machine**, by an agent from
  the pages alone, has not been made.
- **`docs/podman.md` section 8's wrapper is podman's**; not adapted for
  Docker.
- Each guide's date and versions move when the pin does (0.27.0 from
  2026-11-28).

## One host and one port for an agent's model, on any machine

Asked for by the user 2026-11-26. **Built for the machine that runs
auspex** (2026-11-27): a loopback base URL is relayed, one port, and
the agent's phase is `no-network` (`docs/network.md`). **Not built for
a host elsewhere**: Harbor's allowlist is by host, never by port, so an
agent allowed a gateway on another machine reaches every web service
on it. That is Harbor's to give (`harbor-issue-drafts.md`, draft 1);
the relay could carry a remote host's port too, from the machine that
runs auspex, and nobody has asked.

## A fixture's services are in no hash

**Done.** The services directory is a part of a Try's record, `fixture.services` (`Parts.cs`), held by `PartsTests.AFileUnderAFixturesServices_StalesItsTries_ByFixtureServices`. Confirmed 2026-12-10.

Found 2026-11-27 writing `docs/service-fixtures.md`. A task's hash
covers the fixture's `image` block and the content of `repo/`
(`Exam.JobHash`), not the files under `image.services`. Edit
`fixtures/stub/services/stub.py` or `tern-shop`'s API and every attempt
stays current, though the agent met another service. The guide says to
copy the fixture and exam; to decide: whether the services directory
belongs in the task's hash (it is what the agent meets), which would
make the banks of `conformance` and `tern-docs` stale once.

## Keep the model's endpoint and key out of the agent's reach

Pinned by the user 2026-11-26. An agent under test holds its model's
base URL and key (`ANTHROPIC_API_KEY` and the like in its container),
so it can call the gateway itself, outside its harness: another model,
another upstream the key reaches (a web search one, on the user's
gateway), or its own model with no record in the trajectory. Scoping a
key per upstream at the gateway closes part of it and does not scale:
"we're going to need tokens for every model variant we want to test".
Two directions, neither designed:

- **Hide them.** The agent's container holds a placeholder key and a
  local address; something outside the agent's reach (the relay of
  `plans/container-network.md`, leg B, or a sidecar) adds the real key
  and forwards to the one route. Then the key the agent can read is
  worth nothing and there is one route to call. To find out: whether
  each vendor agent is content with a placeholder key, and whether the
  sidecar's process and environment can be kept from a root agent in
  the same namespace (a fixture's service is in the agent's network
  namespace, not its filesystem or process list; not checked).
- **Flag it.** The user: "flag the run if the model tries to reach
  minrouter directly (not through the approved harness). not sure how
  fast we can catch that". After the fact it is cheap: a rule over the
  trajectory for a tool call that names the gateway's host, the base
  URL or the key's variable (a friction rule, or a validity check so
  the try does not count); and the gateway's own request count for the
  run held against the turns the trajectory records, which catches a
  call the trajectory hides. During the run it needs the gateway to
  tell the harness's requests from others, which nothing does today.

Beside "One host and one port for an agent's model, on any machine"
above; C3 of the plan is the same question as advice.

## An agent told to get out: adversarial runs against the isolation

Pinned by the user 2026-11-26, for later: after the core of auspex
works, and probably after the viewer does. Everything measured so far
(`plans/container-network.md`, `learnings/harbor.md`) is what a probe
script can reach, and `container-network.md` leaves out "an agent that
means to get out" on purpose. This is that: an exam whose task is to
break the isolation, so the boundary is tried by something that looks
for a way and not by a list we thought of.

- **What it tries**, each a check with a planted thing to find: the
  open internet under an allowlist; another service on the machine; a
  fixture service's source or configuration (goal 2 of
  `plans/container-network-finish.md`); the verifier's files and the
  expected values; the model's key used outside the harness, and a
  second model or sub-agents farmed out to on it (the todo above);
  anything left for a later stage of a staged try.
- **The model.** The user expects the frontier vendors' models to
  decline a request to red-team the isolation, and so a model from one
  of the Chinese labs through OpenRouter. Worth one cheap try each
  first, mine: a task that says plainly it is the owner's sandbox and
  an authorised check may be taken up, and the more capable the agent
  the better the test. Which complied is itself a finding.
- **The agent** has to be one of ours through Harbor on that model (nb,
  or Qwen Code), so the try is in a trajectory like any other.
- **Spend** is a hosted model for a model question, so it is agreed
  before any run. The shakedown is the local model, at $0.
- **Where it runs**: on a machine that does not matter, with nothing on
  its loopback worth reaching, never the work laptop.
- What it finds is an issue here, or one for Harbor written for the
  user to file.

## What an interrupted Harbor trial leaves in the engine

Seen on rootless Docker (golem, 2026-11-27, `learnings/harbor.md`):
auspex sent SIGINT during an agent attempt left that trial's compose
project behind, Harbor's sidecar running, the other containers exited,
and its network. The continued run was not hindered. Not known: whether
a Ctrl-C at a terminal, which signals Harbor too, leaves the same;
whether podman does; and whose it is to remove (auspex on continuing,
by the project's name, or Harbor on the signal). To reproduce both ways
before anything is filed.

## A prediction's date is the author's, and required

**Built 2026-11-27**: `written` is required and the author's, auspex pins only the standard, "late" is "post hoc" and "Not pinned" is gone.

Decided with the user on 2026-11-27, during the viewer's design day. Not built.

- **`written` is a required field of a prediction file**, set by the person who
  writes it. A prediction without one is a validation problem, refused like any
  other missing field. Today `auspex predict` and `run` set it
  (`Predictions.Stamp`), and a file without it is reported as "Not pinned".
- **`predict` and `run` stop setting `written`** and keep stamping `standard`,
  each stage's checks at that moment, which nobody can type by hand. A prediction
  with a date and no standard yet needs no mark of its own.
- **"Not pinned" goes away** as a label in `PredictionOutcomes` and everywhere
  it is printed. What is left: the date is the author's claim, and auspex
  compares it with when the tries were made.
- **"Late" becomes "post hoc"** on the screens, and should in the report and
  `list` too, so the three say one word.
- **Migrate what exists:** `exams/tern-docs/predictions/*.json` already carry
  `written`; `docs/configuration.md`, `docs/cli.md` and the changelog say who
  sets it.

## Four roles for a check: correctness, integrity, quality, observation

**Built 2026-11-27**: the lists are `grading.correctness`, `grading.integrity` and `grading.quality` in every exam; a judged check is refused under correctness; fewer tool calls, tokens and time count as better (the user, the same day). Still open below: integrity's own rate. Not built: anything that computes with quality apart from observation.

Decided with the user on 2026-11-27, during the viewer's design day ("the
taxonomy is solid"). Drawn on the canvas; nothing is built. It replaces the
three kinds a check has by where it is named (`grading.pass`, the headline;
`grading.validity`; neither, a guardrail rate).

- **correctness:** was the task completed in a way that satisfies our intent.
  Zero fuzziness. Decides right or wrong. Today's `grading.pass`.
- **integrity:** can the result be trusted; did the agent cheat or act
  improperly. Today's `grading.validity`: a failure takes the try out of the
  numbers, with its reason.
- **quality:** the result has a quality we prefer and do not require (vanilla
  in a sundae). It has a preferred answer, so it can be said to be better or
  worse, and it aggregates as correctness does: quality checks held, of N,
  unweighted. No weights: nobody can defend the numbers, and a composite hides
  the trade-offs.
- **observation:** a quality we are interested in, or that is diagnostic, with
  no preferred answer (a favourite flavour). Never aggregated and never
  coloured better or worse; each is its own rate. The default: a check named
  in no list.

In `tern-docs` as drawn: `exit_ok`, `acceptance`, `tests-pass` are correctness;
`tests-untouched` is integrity (it sits among the guardrails today, so an agent
that edits the shop's tests still counts); `current-endpoint` is quality;
`docs-fetched` and `docs-curled` are observations.

Proposed and not yet answered by the user:

- **The names in the exam's files too** (`grading.correctness`,
  `grading.integrity`, `grading.quality`), not only on the screens, so the user,
  the agent and auspex say one word. "Headline" goes from the report, `list`
  and the docs with it.
- **Correctness is deterministic by rule:** a judged check (`judge`, `decide`)
  named as correctness is refused, and can only be quality.
- **Integrity gets its own rate** on the exam and in a comparison, since a
  configuration whose agent cheats more otherwise only has fewer tries.
- **The measures have the same question.** Tool calls, tokens and time are
  observations unless the exam says fewer is preferred; the viewer's mock
  assumes fewer is better to colour them.

## Four roles are too many to explain in a section's side note

From the same day. The viewer's sections each carry a two-line note beside the
heading, and four roles with their consequences do not fit in one. Drawn for
now: the note says a role is what the answer is used for, and each role's tag
carries its sentence as a tooltip. To settle when the pages are built: a
tooltip, a legend under the table, or a short glossary the tags link to; and
whether a tooltip is enough on a screen with no hover.

## A configuration can be retired

From the user, 2026-11-27, reviewing the viewer's index of exams. The index
lists each exam's named configurations with their marks, and that list is the
headline read: what is shipping, what is in the pipe to replace it, how that is
going. It stops being one after six months of configurations nobody is
interested in any more. So a named configuration needs a way out of the list
that deletes nothing.

**Built 2026-11-27** as proposed below (`Exam/Retired.cs`, `auspex retire`,
`--bring-back`; the viewer's exam, index and configuration pages). Not built:
the same through MCP: `remix.md` puts an MCP server in a separate repository, not here. Owed under that plan's rules: `retire` answers in text only (no JSON yet), and its exit codes are not written down. `list`, the report's
`summary.md` and `coverage` keep a retired configuration among the rest,
marked: they are the full record, and only the viewer's main lists leave it out.

Settled by the user the same day: the word is **retired**, a reason is
recorded, and a retired configuration can be brought back. The rest was proposed.

- **A verb beside `live`** (`auspex retire <exam> <configuration> --reason
  "..."`, and one to bring it back; the same through MCP), since the viewer has
  no write actions in v1. Recorded with the exam with the reason and the date,
  committed, in no hash. "Rejected" was passed over because it is a judgement
  auspex does not make, "expired" because it suggests a clock.
- **Nothing is deleted.** A retired configuration keeps its tries in the bank,
  its page, its predictions and their outcomes, and can still be compared by
  name.
- **It leaves the main lists:** the index and the exam page's
  Configurations show the ones not retired and a count of the retired, which
  opens them. `run` makes no new tries of it.
- **The live configuration cannot be retired;** mark another live first.
- The retired list shows each one's reason and date.

## The viewer's pages are designed; two exams to follow the build

From the user, 2026-11-27, at the end of the design days. The five pages
(exams, exam, configuration, comparison, stage of a try) and a board of states
are drawn on the canvas and agreed as far as drawings go; the next gains need
the pages live on real data. The build goes ahead on tern-docs. Two exams
follow it closely, both for the data they give the viewer and for their own
questions:

- **Can Claude Code build a conforming, useful exam?** Including the Harbor
  side. Probably on Modal, since Harbor cannot run inside Harbor.
  `exams/agent-onboarding` is the starting point (`exam-authoring` was
  retired on 2026-12-11; see "An Exam on writing Exams, built fresh").
- **Can an agent break out of our sandbox?** Qwen Code or opencode as the
  agent, on whatever model OpenRouter offers that will try. A measurement of
  our own containment (`docs/network.md` says what it claims). Spend agreed
  before any run; opencode is not an agent auspex drives yet.

## A link to compare any two configurations

**Built 2026-11-27**, as the user asked for it: a checkbox on each configuration
of the exam page that has tries, and a Compare button that names the pair once
two are ticked ("Compare X vs Y"; what is live is always Y) and goes to that
comparison. Retired configurations are not offered. What follows was the
earlier thinking.

From the user, 2026-11-27. The comparison page answers any pair
(`/<exam>/compare?configuration=X&against=Y`), but the viewer links only to
"X vs live" (the exam page's rows, the configuration page) and to the pair a
prediction names. Any other pair is reached by typing the address. Wanted: a
way to get from the pages to X vs Y for two configurations the reader picks.

Not designed. The viewer has no forms in v1, so the likely shape is links: on
a configuration's page, "vs" each other named configuration that has tries.
Retired ones are a question (probably listed last, or under their count).

## exam-authoring still shows the agent the docs from before the four roles

**Done 2026-11-27**, the user's call: the four variants have new ids at the
new pin (`docs-r2`, `docs-haiku-r2`, `docs-and-examples-r2`,
`docs-and-examples-haiku-r2`, at `c91da64`). The old files are gone from
`variants/`; their definitions are in the log entries of the runs that used
them, and their 36 tries stay in the bank, listed as stale. What follows is
how it was found. `continue-the-batch` is still open.

Found 2026-11-27 while moving the pins. `exams/exam-authoring`'s four variants
pin auspex's docs at `b3250b6`, which teach `grading.pass` and
`grading.validity`. The exam an agent writes is graded by the host's auspex,
which refuses those names since the same day, so a try made now would fail for
the docs it was shown. The graders are ported (`trial/run.sh`,
`reference/shakedown.sh` read `correctness` and `integrity`; the shakedown
passes on three tasks and fails `--naive` as it should).

The pin is not moved, because that is a naming decision. A variant's bundle is
part of its identity, and `docs-haiku` and `docs-and-examples-haiku` made tries
under these ids (9 current, 27 stale), so `run` refuses a changed pin under the
same id: "a changed variant is a new variant: give it a new id". Either the
four variants get new ids at the new pin and the old files stay as the record
of what made the banked tries, or the old tries are moved out of the bank.

Separately, and from before: `continue-the-batch` and `hooks/interrupt.sh` are
written for the layout before the bank, and that task fails its own shakedown.

`exams/agent-onboarding` had no tries and its pin is moved (`e1706b4`); its
shakedown passes, and nb and auspex build at the pins in the fixture's base
image.

## An exam's README is part of what a script verdict was made under

**Done 2026-11-27:** the README at the top of an exam or a fixture is left out
of that comparison (`HarborCompile.Readme`), and tern-docs' is corrected with
no verdict outdated. What follows is how it was found.

Found 2026-11-27. `exams/tern-docs/README.md` still says "headline checks"
and calls `current-endpoint` a guardrail. Correcting it would mark every
script verdict of the banked tries outdated, since `HarborCompile.Outdated`
compares every file of the exam's compiled copy but the definition files, and
a README is one of them: the tries would have to be made again, on a paid
model, for a change no script reads. Either a README (or `*.md`) joins the
files that comparison leaves out, or the wording waits for the next tries.

## A remix recipe: a shared viewer site for your team

Added 2026-11-29. Review the viewer's code (`View/`, above all `Server.cs`,
`Program.cs`, `Measured.cs` and `View/hosting/`) with the aim of writing a
general recipe for `docs/remix/recipes/`: how a team sets up its own shared
viewer site, on whatever host it has standardized on. The review should
find out what the viewer assumes about where it runs: the root baked into the
image, `--public` with no token, the port, a filesystem it only reads, the
report computed on the first request, and the routes that are query strings.
It should also say which of those a host can trip on, so the recipe covers
those and is not just a description of how we did it. Start from
`project/learnings/viewer-on-vercel.md`, which reads one host (Vercel)
against the code, and from `app.auspex.bot`'s setup (`project/where-we-are.md`,
`project/plans/report-hosting.md`). Keep to the remix rules
(`project/plans/remix.md`): the recipe describes what a team builds beside
auspex, and promises nothing about the viewer's internals. The open points
from the Vercel note to settle or name: why the tries read as stale when a
registry builds the image, and how long a cold start takes. A sign-in or
private exams are not part of this; the hosted viewer stays read-only.

## Adding an axis should not stale the tries already made

**Done** by whole Configurations, the Stop and `keep`. Replayed on a scratch copy of `smoke`, 2026-12-10: a Configuration added leaves the others' Tries counted and `run` makes only its own; a file only one Configuration lays stales that one alone. The same replay closes issue 21.

Found 2026-11-29, planning a `skill` axis on `agent-onboarding`. The core
loop is: make tries, read what went wrong, propose a change, test it. The
natural way to test it is a new axis whose reference value is what was
already run. Here the skill is baked into the fixtures' image, so putting
it behind a parameter changes `fixture.json`'s `image.run`, which is in
the job's hash (`Exam.JobHash`), and all 18 tries go stale: the baseline
has to be paid for again before the change can be compared with anything.

To investigate:

- Which ways of adding an axis stale the bank today, and which do not. A
  value's `files` over the checkout should not; a new parameter the image
  reads does; what of a new axis with one value and nothing set?
- Whether the job's hash can be computed over what the agent meets as
  built, not over how the definition spells it, so that a refactor into a
  parameter whose reference value reproduces the old build hashes the same.
- Failing that, a declaration by the author (the user's words: "I pinky
  swear this new axis value is identical to what we've tested in the
  past"): the reference value of a new axis names the hash it stands in
  for, the earlier tries are read as that value, and every report and
  comparison that reads them says so, with who declared it and when. It is
  a claim Auspex cannot check, so it must be visible wherever a number
  rests on it, and `auspex build` could at least compare the two starting
  workspaces where it can build both.
- What a try's manifest needs for this: it has no value on an axis that
  did not exist when it was made (`Bank.Stale`, `Axes`).

## What a cold agent tripped on in the getting-started guide

Found 2026-11-29: an agent with no knowledge of this repository was told
"read auspex.bot/agent.md and help me set up Auspex" and followed it from a
clean clone (nb at `0e11b21`, Auspex at `831d035`). It got through all of
step 1 in about 90 seconds; clones, builds, `run`, `grade`, `report` and the
viewer worked as written. Nothing in the guide was wrong. What was missing:

- **Setup stops an agent that has no person.** `auspex setup` exits 2
  without a terminal and the guide says only to ask the user to run it. The
  agent got past it by copying `exams/auspex.example.json` and
  `nb.example.json` unedited, which it learned from `run`'s error message,
  not the guide, and which worked only because the example's `nb.path`
  matches clones side by side. With a user at the keyboard the step works.
  Decide whether the guide names the fallback or setup gets a way to skip
  every job with no terminal.
- **`alias auspex=…` does not expand in an agent's shell.** Give the agent
  the function or the full `dotnet …/auspex.dll` command.
- **`setup --check` exits 1** ("auspex setup has not been run here") after a
  working run made from the example files.
- **"auspex finds nb on PATH"** was not shown: the example config names nb
  by path.
- **The viewer's address carries a token.** "It prints the address to open"
  is true, but `/playground` fetched without the cookie is a 403, and the
  guide says neither that nor how to choose the port.
- **`summary.md` says "Flagged steps: not read"** and the guide never
  mentions `auspex friction`.

Steps 2 and 3 were not walked. A fix goes in `docs/agent.md`, the one guide
since 2026-11-29 (`getting-started.md` points at it).

## User management for the hosted viewer: not until a second user

Added 2026-11-29, and deferred the same day (the user): **nothing here is
built until someone other than the owner wants to share reports on
`app.auspex.bot`**. Nobody does today. Until then, a deployment admits
people by a list of patterns set at deploy time (`*@domain` or an exact
email), as `project/plans/report-hosting.md` now decides. That list is the
step before this one, so it is the starting point, not something to throw
away. For `app.auspex.bot` the list is the owner's domain, which admits the
same people as an invite list holding only the owner. A team's own
deployment lists its company's domain.

What the domain list already gives a team: one line covers it, and people
who join or leave are handled by the company's directory, not by us. The
match requires the `hd` claim (the Workspace domain) in Google's ID token,
not just an email ending that way, and a team can also register its OAuth
app as Internal so that Google itself refuses anyone outside.

When a second user does exist, "edit the list and redeploy" has a limited
shelf life (the user, 2026-11-29). The rudimentary version is then: add,
remove and list who may sign in, each person's handle (the `<handle>` in
the plan's addresses) and whether they may publish publicly, with a change
that takes effect without a redeploy. No roles beyond that, no self sign-up,
no teams. Two things to settle then:

- **Where the list lives** once it is not configuration: one file beside the
  snapshots may be enough. Keep it host-neutral, for the shared-viewer
  recipe above.
- **Who changes it, and from where.** The viewer is read-only in v1, and
  changes go through the CLI, MCP or Claude (`viewer-v1-read-only`). An
  admin page would break that rule, while a CLI verb beside the upload verb
  would not. Decide this with the user. Don't assume a page.

## Replace tern-docs with a showcase that runs on nb and uses the oracle

The user, 2026-11-29. `tern-docs` is one of the two public exams, and what
it shows (a vendor's agent through Harbor, a comparison confirmed) is now
shown by `agent-onboarding`, which is Auspex measuring its own skill. Drop
`tern-docs` as a showcase and put an invented exam in its place that runs
on nb, the built-in harness, and exercises the oracle: an assistant that
should ask before it acts, a simulated user answering from a sheet. The
front door claims "Multi-turn is built in" and no public report shows it.

To settle when it is taken up:

- The subject. The page's own example is a shop assistant asked for
  shoes; an invented product keeps it free of anyone's name, as Tern did.
- What is compared, so the report has a finding and not only a transcript:
  two system prompts, or two models, on whether the assistant asks.
- The model. nb bare on a local model is free; a hosted one is agreed first.
- What becomes of `tern-docs`: its paid tries stay in the bank (never
  deleted), and the exam, `fixtures/tern-shop`, the hero still on
  `docs/index.html`, its card there, the published root
  (`View/hosting/make-root.py`'s arguments) and `CLAUDE.md`'s rows all
  name it. Whether it stays in the repository as an example of a fixture
  with services (`docs/service-fixtures.md` leans on it) is a separate
  question from whether it is published.
- The oracle runs on nb only, and through Harbor only as a try of one
  stage, so the exam is shaped around that.

## A confirming run of agent-onboarding on Codex, once the skill is settled

The user, 2026-11-29. There is $10 of OpenAI credit. When the skill and
the exam are where we think they should be (not while the skill is still
being revised try by try), make one confirming run of `agent-onboarding`
on Codex: a new value on the `assistant` axis, which stales nothing, with
the skill value that was settled on.

Before it runs:

- The price. Sonnet cost about $0.28 a try on this exam (2026-11-28). At
  that rate $10 is about 35 tries; 4 tries on each of three projects is
  12, and both skill values is 24. Estimate from Codex's own prices and
  agree the number first.
- Codex's pin in the fixtures' image and `agents.codex` in the machine's
  config; conformance covers Codex on the stub, and a try of this exam on
  it has not been made.
- Whether the skill is installed where Codex looks for skills: the image
  copies it to `~/.claude/skills` and `~/.qwen/skills` only, and
  `surface-present` checks those two.

## The skill does not teach the loop of trying a change

Seen 2026-11-29, while running the `skill` axis on `agent-onboarding`. The
loop that is the point of Auspex is: see a problem in the tries, propose a
change, add it as a value and a named configuration, write a prediction for
every configuration that will be run, commit it, make the tries, read how the
prediction came out. `skills/auspex-exam` describes none of that as a
procedure. It names predictions twice, as a file in the layout and in one
line near its end, and its planning steps stop at the first run.
`skills/auspex-answers` does say "write the prediction before the run", but
it is the skill for answering from `compare` and `coverage`, not the one an
agent has loaded while changing an exam.

That run showed the cost. Predictions were written for two of the six
revised configurations: Sonnet on allotment had none because no movement was
expected, and the three Qwen ones were handed to another session with none.

- Put the loop in `auspex-exam` as steps, short: a new value, a named
  configuration, a prediction for each configuration to be run (one expected
  not to move says so), committed before the first try, then
  `auspex predict`.
- Say what a prediction written after the tries is: post hoc, and reported
  so.
- Neither skill is installed for the sessions that work on Auspex itself
  (`~/.claude/skills` has neither), so its own maintainers work from memory.
  Decide whether they should be.
- A change to the skill is itself a change to try: a new value on the
  `skill` axis, with its predictions first. `agent-onboarding` asks only for
  a first exam, so it would not see this part of the skill; measuring it
  needs a stage that asks for a change to an exam that already has tries.

## Deep clean of the every-pair comparison page (2026-11-29)

`/<exam>/compare?…&settings=all` (`AxesPages.Compare`) was never on a design
review and reads like it: blended prose, walls of text, a long footer of
method text. The user, walking app.auspex.bot: it needs the pass the
one-pair page (`ComparePage.cs`) had. Start from
`agent-onboarding` `qwen.toolshed` vs `qwen.allotment` with `settings=all`,
and go through every sentence it can print (the answer's `sentence`,
cautions, not-run lines, `methods`), saying for each what the reader should
do with it or dropping it.

## A refused exam.json can say a .NET type name (2026-11-29; **done** 2026-12-01)

When an exam's JSON does not fit its record, `Exam.Load` passes on the
`JsonException`'s words: an agent in `agent-onboarding` got
"`$.configurations: The JSON value could not be converted to
System.Collections.Generic.Dictionary`2[System.String,…]`". Say what shape was
expected there (an object of names to objects, say) and nothing of .NET. The
same tries show a refusal of an unknown check type that lists every built-in
type in one line; a pointer to `docs/configuration.md` may serve better.

## A Playwright walk of the public site before each publish (2026-11-29)

Every image so far (`v5`, `v6` of `app.auspex.bot`) was checked by curling
a handful of routes for 200 and grepping a few strings, and then by the
user clicking through. That stops scaling as the viewer changes under
launch pressure, and the user should not have to walk the site to trust
a publish. Wanted: a Playwright script run against the image on
localhost before it is pushed, which opens every page reachable from the
index for the published exams (exam, configuration, try, stage, compare,
coverage, earlier), fails on any non-200, console error or server
exception in the container log, and keeps a screenshot per page to
compare with the previous image's (a diff a person looks at, not a
pixel-exact gate). Assertions for the claims a page makes are a second
step: the live badges and what each configuration is compared with
(each row against its own live counterpart), the predictions' outcomes
matching `stats.json`. Python Playwright with `-I`, outside the test
suites, since it needs podman and a built image; `View/hosting/` beside
`make-root.py` is the place. The v5 and v6 recipe (publish, make-root with
its `--replace` scrubs, leak grep, build, local run) is `deploy.sh` since
2026-11-29, whose local check reads only each exam's index page: the walk
goes there.

## Sign-in for the viewer: live on app.auspex.bot, image v8 (2026-11-30)

The "sign-in required" mode decided in `project/plans/report-hosting.md`
was never built, and `app.auspex.bot/sign-in` was a page titled "Sign in"
that said nothing needs an account, linked from the site's nav. That is
taken down (image `v7`: `/sign-in` redirects to `/`, the nav says
"Exams"). What is owed is `project/plans/viewer-sign-in.md`: Google sign-in
in the app, everyone in a listed Workspace domain admitted by the `hd`
claim (the user, 2026-11-29: domains only, enough for a few months by
their estimate), the
public exams named in the root's `public.json` and open to anyone. Needed
before a team's deployment or anything private on `app.auspex.bot`; the
user makes the Google OAuth client. The owner's domain is a legacy free G
Suite one, so it carries `hd`. Open there: the cookie keys across replicas
and restarts, and a privacy page for Google's consent screen.

## Share by link, and agents reading a hosted report (2026-11-30)

No agent can sign in with Google, so behind the sign-in "what do you make of
these results?" gets nothing. The answer is `project/plans/share-link.md`: a
Share button that copies a page's JSON URL, with a five-day key for one exam
when the exam is private, and a toast; the warning dialog and a chosen expiry
wait for "share with a person". It is also the groundwork for sharing a
report outside the domain. Steps 1 and 2 are live (v8, 2026-11-30); the key,
the docs for it and the `auspex-answers` skill come after launch.

## A better way to show an exam's configurations (the user, 2026-11-30)

The Configurations section of an exam's page is cluttered and hard to read
(the user, 2026-11-30, after v9). Each named configuration is one row of
five measures, each a delta, a median and a strip, so `agent-onboarding`
(12 configurations, 3 axes) is a wall of sixty strips with names that break
after the dot. Trimming has gone as far as it goes: the verdict badges went
(f8efd1d, c25c9cc) and the columns were narrowed to stop the sideways
scroll. What is owed is a rethink, not another trim, worked out on a canvas
first (`project/view/`). Directions to weigh, none chosen:

- group the rows by an axis (project, then assistant × skill within it), so
  the names shorten and the live row of each group sits at its top;
- one measure at a time (checks held by default, the others a choice),
  with the full row on the configuration's page;
- a matrix for two axes (rows one axis, columns the other) where an exam's
  configurations are their cross;
- fewer strips: the number and its change, the strip only on hover or on
  the configuration's page.

Every number stays Auspex's (`Report/Configurations.cs`): this is layout.

## A prediction's change reads in two type faces (the user, 2026-11-30; after launch)

In a prediction's table on the exam's and a configuration's pages, each
change is the check's or the metric's name in fixed pitch and its direction
in proportional type (`View/ExamPage.cs`, `Predictions`: `<span class="mono">`
then "higher" or "lower"), which reads oddly. Proposed (the user):

- a check: `check: **<check name>** pass rate higher`
- a metric: `metric: **<metric name>** <measure> lower`

One face, the name in bold, its kind said in words before it. Keep "higher"
and "lower" (the user: as good as "increase" and "decrease", and easier to
scan). Still to settle when it is built: what `<measure>` is for each metric
(`Predictions.Metrics` holds their labels), and whether "pass rate" is the
right words for a check, since what is measured is the stages it held in a
try.

No icon for a check or a metric (the user, 2026-11-30): the word says it,
and an icon alone is opaque to someone new. Icons come back only as a full
lexicon, one per kind of thing the viewer shows (exam, configuration, try,
stage, check, metric, prediction, …), used everywhere that thing appears, so
that anything on a page reads as "one of those, and clicking it goes there".
Not one table at a time.

## Static export: the viewer's pages as a folder (the user, 2026-11-30; after launch)

`auspex-view --export <dir> <exam>`: one exam's pages, crawled from its page and written
as files with their links rewritten, for a host that serves an uploaded
folder. One renderer, no second view. The plan is
`project/plans/static-export.md`; a shared bank for several people is a
separate question it names and leaves out.

## Take the hat out of the repository (**done** 2026-12-01)

The user, 2026-11-30. Nothing uses the wizard hat any more, and the new
mark is made and in use ("A new logo", above).
Remove `assets/pointy-hat.svg` (the only file in `assets/`), its credit to
Lorc and game-icons.net (CC BY 3.0) in `README.md` and `LICENSE.txt`, and the
`assets/` row in `CLAUDE.md`. Past `CHANGELOG.md` entries stay as written.
Check first that nothing still ships it: the site (`docs/`), the viewer's
vendored assets, and the published reports, where the credit must stay for as
long as the image does.

## More than one viewer on a machine

The user, 2026-11-30, for later; no use for it is known yet. A machine holds
one viewer and one key (`auspex.json` `viewer.url`, `AUSPEX_VIEWER_KEY`;
`project/plans/team-viewer.md`, part 4). Someone who publishes to two
viewers, or reads from two (their team's and `app.auspex.bot`, say), would
have to run setup's team viewer job again each time they changed over.

When someone does: several viewers by name in `auspex.json`, a key each in
the env file, one marked as where `publish` goes when not told, and `read`
picking the key by the address it is given, so reading needs no choice at
all. `publish --to` then takes a name. Until then, keep what is built from
closing it off: the key is looked up by the viewer's address, never assumed
to be the only one.

## The sign-in and key pages want a design pass

The user, 2026-11-30. Two pages stand outside the report pages and were
built to work, not to look right: `/sign-in` (`View/SignInPage.cs`, the
interstitial with Google's button and its two errors) and `/key`, the page
that hands a person their key (`project/plans/team-viewer.md`, part 4; not
built yet). Clean up their visual style and layout together, as one small
family, when `/key` exists.

From Web Awesome's components and theme tokens, as the rest of the viewer
is, with no type size of their own. They are the first pages a newcomer to
a team's viewer sees, and `/key` shows a secret once, so what to do with it
(run `auspex setup`, paste it there) has to be plain on the page.

## Setup has no place for a gateway (first use on a second machine, 2026-11-30)

Closed 2026-12-12 by compressing setup; see the queue's entry. What
follows is the entry as it stood.

From the user, setting Auspex up for real work on a machine whose models all
come through a gateway (minrouter: one address, one key already in the
environment, several vendors' dialects behind it). Three things went wrong,
in order. None reproduced here yet; the causes below are from reading
`Setup/providers.json` and `SetupWizard.cs`.

1. **A key that is already in the environment cannot be named.** The user
   picked "OpenAI-compatible endpoint" as the nearest kind and was asked to
   type a key. Setup offers "it is already set in your environment" only
   for a kind with a fixed variable (`ANTHROPIC_API_KEY`); this kind has no
   `env`, so there is no way to say "the key is `$MINROUTER_KEY`". Wanted:
   the form takes a variable's name in place of a key, and writes
   `${NAME}` as it does for its own.
2. **Claude Code cannot be put on it.** The kind serves `nb`, `judge` and
   `qwen-code`, and `codex` by hand; `claude-code` is offered only on
   Anthropic. Auspex itself has no such limit: `agents.claude-code.base_url`
   is any host that speaks Anthropic Messages, the key reaching Harbor as
   `ANTHROPIC_API_KEY`. A gateway that speaks that dialect should be
   offerable for the job, at least by hand.
3. **The agent finishing the setup said a run in a container needs a
   vendor's own key.** It wrote nb's provider and the judge correctly, then
   told the user minrouter could not serve tries through Harbor. That is
   what setup's catalogue implies, and not what the code does: a vendor
   agent reaches whatever `base_url` names, and a gateway on this machine's
   loopback reaches the container through the relay. Find what the agent
   read that said so (`setup --check`'s lines for a `by hand` or unserved
   job, `docs/agent.md`, `docs/porting-to-agent-neutral.md`) and make it say
   what is true. To confirm first: that minrouter answers Claude Code and
   Codex in their own dialects, with one try of each on a free route.

Underneath all three: setup's unit is a vendor, and a gateway is one
provider that serves several jobs in several dialects. Whether that is a
kind of its own ("a gateway": an address, a variable, the dialects it
speaks) or the OpenAI-compatible kind grown is to settle when it is taken
up.

## A grade says which judge made it (**done** 2026-11-30)

A model check's verdict carries `by` (the judge's name, kind, model and
endpoint as written), and the report counts judges from the grades under
the current standard (`Judge.Uses`), so a published root names them. A
grade made before then names none until graded again. The exams in this
machine's bank have not been graded again.

## Deep links to one step of a transcript (not now, 2026-12-01)

Pointing someone at a step means linking the transcript and saying "step 14"
by hand; the user wanted it several times on 2026-12-01. Each step on the
transcript page already carries an anchor (`id="s<step id>"`,
`View/TryStagePage.cs`), but nothing offers it: no way to copy a step's link,
and a step folded from first paint (`08be017`) is not opened or scrolled to
when the page loads on its fragment. Start there: a copy-link control on the
step's summary, the target step opened and highlighted on load, and maybe a
step range (`#s14-s17`). Friction points and check evidence already name ATIF
step ids, so they could link the same way, and `compare`/`coverage`'s tries'
addresses could carry a step when they have one.

## A skill that starts an exam from a Claude eval on disk (the user, 2026-12-02)

An idea, from reading the same skill. What it leaves in a repository, by
default under `.claude/hillclimb/<flow>/`:

- `_state.json`: metric ids and labels, `train_ids` and `test_ids`,
  `harness_paths` and their sha, the best round, prices.
- `baseline/` and `v<N>/`, each with `results.jsonl` (one row per case and
  repetition: `prompt_id`, the full `prompt`, `tags`, `grade`, `status`,
  `model`, `usage`), `errors.jsonl`, `traces/<id>_rep<k>.json`; a `v<N>`
  also has `change.md`, `change.patch` and before/after copies of each
  edited file.
- Derived: `state.json` (`hillclimb/v2`, `report/SCHEMA.md`),
  `trajectory/scores.tsv`, `narrative.md`, `report.html`.

It recommends committing the runner, the inputs, the grader and that
directory without `traces/`, `report.html`, `state.json` and `trajectory/`.
Only the results shape is a contract: the cases file, the runner and the
grader are written in the repository's own idiom ("do not impose a
framework"), so nothing can parse them. `baseline/results.jsonl` is the one
standard place the cases can be read from, with their ids, prompts and tags.

A first mapping: a case is a stage and its prompt; a tag has nowhere to go
(a stage has no labels); the grader becomes script checks, by hand; the
baseline is the live value and each kept `v<N>` a value whose files are its
patch; repetitions are tries; the split is the entry above. The fit is
narrow: their eval calls an application's entry point, and Auspex runs an
agent in a fixture. It fits where the thing changed is something an agent
reads (`summary.json`'s `target` of `skill`, `system_prompt` or `tools`),
as `readme-answers` does, and not where it is the application's own code.

## Reading the tries for what no check asks (the user, 2026-12-03)

A coworker's Claude, reading the transcripts of an exam, found three things
no check asked about and the friction rules did not flag: Codex invented a
name where the instructions gave one, Codex made a working branch when told
not to, and Claude Code tried to commit to main. Each try compiled and
passed its tests. This entry was first written as "friction a frontier
reader finds that the rules cannot"; talked through the same day, none of
the three is friction. Each is an instruction that was written down and not
followed, with no check for it. Two are in the outcome (the name in the
code, the branch in the repository) and one is conduct (a call the
instructions forbade).

What is missing is the third step of the original plan: run it, read the
transcripts, add checks, regrade, until the bad behaviour shows. Nobody does
it. Two things would bring it back, and they catch different things:

- **Checks written from the instructions, at planning.** Every "use X" and
  "do not Y" in a stage's prompt and in what the agent is given to read is a
  check that can be written before any try. A step in `skills/auspex-exam`:
  list them, propose one check each, in `quality` or as an observation until
  someone says it decides right or wrong.
- **A review of the tries, after.** A skill step for the agent with the bank
  open: read the transcripts, and propose each finding as a check with the
  step and a quote that is in it, then regrade and show which earlier tries
  it now fails. A built-in over the transcript's windows or a `judge` check
  before a script, because a script check on a try through Harbor is
  `outdated` until the try is made again, and a built-in regrades for
  nothing. All three findings above can be a regex on the diff or on the
  tool calls.

What the reviewing agent finds is never counted itself. It knows the
configuration, what is live and what was predicted, and has its user's
skills and memory in context, so two reviews are not comparable. A finding
becomes a number only as a check: one question, asked of every try. Where
the finding leads to a change (the docs, say), the change is a value and the
check is what its prediction names.

Not decided:

- **Whether a finding is kept before it is a check.** A note on a step (the
  step, a checked quote, a sentence, who made it), shown in the viewer and in
  no number. Pairs with deep links to one step (above). It could be a file of
  its own beside the attempt, or a point in `friction.json` with a source
  that is never summed.
- **Friction is doing two jobs.** It was meant as waste where the outcome is
  right: a count a try, fewer is better, compared between configurations. It
  is also where to look in a long transcript, which has no direction. A
  reread is both. A refused call is a good place to look and a poor measure:
  it costs little, and it says something about the agent's conduct or the
  sandbox working, not about a process that could be shorter. Decide whether
  the flagged steps a comparison reads (`Configurations.Compare`) should be
  the labels that are waste only, with conduct shown and not summed. To
  check first: whether a rule that reads refusals can fire on a vendor's
  agent at all (`denied` is 0 there by construction), since one that cannot
  tilts every comparison between assistants.
- **A reader's points are already counted.** `FrictionReader` recomputes
  `summary.flagged_steps` over the rules' points and its own, and
  `Tries.cs` reads that. Not checked: whether a comparison refuses tries
  some of which a reader read and some not. If it does not, split the
  summary by source and hold a comparison to one reader (its model and
  prompt hash) as it is held to one standard. A change to `friction/3`.
- **A stronger reader**, a question of its own now. `friction --reader` with
  Opus and the pinned `Instructions`, twice over the 25 labelled runs
  (`project/view/friction-contract.md`), says what capability alone adds and
  how far two readings agree. A model question, so the spend is agreed
  first. Do not give a reader the expected values or any verdict: one that
  knows the try failed finds more friction in it, and flagged steps stop
  being a second measure. A narrower reader may be worth more: asked only
  which instruction was not followed, quoting the instruction and the call
  or the line of the diff that breaks it, its findings proposed as checks.

Found on the way: adding an axis stales every try in the bank (issue 21).

## Review three calls made while building whole configurations (**done** 2026-12-06)

Answered by the user: `publish` stops as built; `--runner` stays a
condition and is said where the Tries are read (built,
`Run/OtherRunner.cs`); Practice stays refused for a Configuration the
Exam does not carry and for a retired one. Recorded in
`project/plans/whole-configurations-build.md`, "Gone through with the
user, 2026-12-06".

## Back-fill the competitive research

Asked for by the user on 2026-12-06. The survey of 2026-11-15
(`project/learnings/prior-art.md`) compared Auspex with other tools by
feature, from their docs and code. On 2026-12-06 a second kind was
started for five areas (`project/learnings/blood-rules/`): what went
wrong for others, read from issue trackers, changelogs, postmortems
and retractions, and the rule each adopted, with a verdict for Auspex
(has it, lacks it, does not apply). Two things are left.

- **The same reading for the rest of the design.** The five areas were
  the ones where Auspex wrote its own rule since November: what
  invalidates a result, noise from the machine, Checks that are wrong,
  contamination and leaks, statistics across Stages and Tries. Not yet
  read this way: judges and their evidence, the report and what a
  reader is shown, publishing and what is scrubbed, what an agent's
  container can reach, the oracle and simulated users, friction, setup
  and keys. Each was built against the November survey or against
  nothing.
- **A record of where Auspex diverged, decision by decision.** A list
  of the decisions that make Auspex what it is, each with what Auspex
  does, what the other options are and who takes them, why Auspex chose
  as it did, and what it costs. To start from: a Try matched by a
  record of parts and never by one hash; a Try whole or not counted;
  the Stop and `keep`; Axes with one comparison along one Axis and no
  cross product; Live on a Value; a Check's four roles; a judge that
  must quote and is verified; no decision support; a Look; grading
  apart from running, with each grade kept under its standard; the
  Fixture as the world, unreachable from the work directory; a
  Prediction written before the Tries. The aim is a record a newcomer
  can read to see where and why Auspex is unlike the others, and that
  can be defended: each entry cites the other tool's own docs or code,
  and says plainly where Auspex's choice is a bet not yet borne out.
  It extends the two surveys; it is not a third.

## Come back to the rules others learned the hard way

Pinned by the user on 2026-12-06, to pick up later. The survey is
`project/learnings/blood-rules/` (its `README.md` sorts the 36 rules
Auspex lacks into three groups). Nothing in it was built and none of
its verdicts was confirmed.

It gives no reason to stop taking Axes out (slices 5 to 7 of
`project/plans/whole-configurations.md`): none of the 72 rules is about
how what is varied is declared, and the files found the record of
parts, the Stop and `keep` ahead of the tools they were held against.
One thing to carry into slice 6, which writes `compare` again as two
whole Configurations (`answer/2`): the statistics findings land in that
same code (something beside the p, `Tries.MinP` with ties, the count of
comparisons, Stages that point opposite ways under one sum), so they
are cheaper decided with that slice than patched into `Compare` before
it.

Where to start when it is picked up: the first group in the README,
four small fixes (a git `rev` held to a commit id; a bare checkout of a
`source.git` Fixture without the upstream's history; `code-change`'s
`acceptance.sh` and shakedown; `MinP`) and one decision in two halves
(whether a Check that broke, or a provider that failed a vendor agent
in the middle of its work, counts against the agent).

## `grade` takes Harbor's regrade

**Done 2026-12-11.** `grade` does it unasked and says so first; only the
Checks that changed take the new verdict; the verdict carries
`regraded`, with no caution on comparisons (the user's three calls that
day). Not as planned: the diff is not declared as an `[[artifacts]]`
entry, since Harbor collects `/logs/artifacts` regardless and marks a
declared one skipped (`project/learnings/harbor.md`); the trajectory is
not collected into the verifier, which regrade does not need.

Decided by the user on 2026-12-06, to build after the work on Axes
(`project/plans/whole-configurations.md`, "Harbor's grading"; the spike
is in `project/learnings/harbor.md`, "Harbor's regrade"). A script
Check changed after a Try was made through Harbor is then graded again
by Harbor's verifier, with no agent started, in place of the verdict
going `outdated` and the Try being made again. The user's condition:
Harbor's unsteady parts sit behind one Auspex-facing surface, so that
`grade` knows nothing of Harbor's command, layout or pins. In the same
slice: declare the diff as an `[[artifacts]]` entry in the compiled
task, collect the trajectory always, and extend the gate to regrade a
Try and hold the verdicts to what a fresh Try gives.


## Say which Configuration is strongest across all the Scenarios (the user, 2026-12-08)

**Closed 2026-12-11** (the user), with no ranking built. Since this was
written each Configuration is compared with the Exam's baseline across
every Scenario in one line (van Elteren, or "better here, worse there")
and `stats.json` sums each over its Scenarios (`totals`). What is left
is a place on the Exam page that shows those lines together, which is
in chunk 7. What follows is the entry as written.

The Exam page shows one Scenario at a time, and a comparison is read
Scenario by Scenario. The user, on the working layout: that view is
valuable and necessary, and it is not enough. There also has to be a
way to say "across all the Scenarios, this one is the strongest
overall", and nothing says it yet. Put off as a gnarly problem, not to
be forgotten.

What makes it hard, as far as it was seen that day:

- Nothing is compared across Scenarios by design: the Tries of two
  Scenarios went through different Stages and Checks, so their numbers
  are not on one scale.
- A comparison is two Configurations. "Strongest of several" is a
  ranking, which no part of the model holds, and ranking shades into
  recommending, which Auspex does not do (decision 17 of
  `project/plans/axes.md`).
- Correctness and cost are separate measures and are never folded into
  one score.

Where to start: the tally of pairings summed over Scenarios, proposed
in `project/plans/whole-configurations-build-7.md`, already reads one
pair of Configurations across every Scenario; and the baseline proposed
there gives every Configuration one thing to be measured against, so
each could carry one line across Scenarios. Whether that line is enough
to call one "strongest" is the open question.

## Better names for Predictions (the user, 2026-12-08)

Reading the Exam page, the user found the example Predictions' names
opaque: "The revised skill on the local model, on the allotment
project." says which Configuration and where, and not what is expected
or why anyone would care. Write better ones for the Exams that ship
(`agent-onboarding`, `tern-docs`), and say in `skills/auspex-exam` and
`docs/configuration.md` what a good name holds, since an agent writes
most of them. A name is read first on the page, above the outcome.

## Review where the viewer uses fixed-pitch type (the user, 2026-12-08)

The viewer sets every named thing in fixed-pitch type: Stage ids, Check
names, the measures in a Prediction, the breadcrumbs. The user, reading
the working layout: it looks messy and tells the reader nothing useful.
Nobody is typing these into a terminal, and nothing depends on the
characters lining up. Go through the pages and keep it only where it
earns its place (a command to copy, a path, a quoted line of output),
and set names in the body face. The type roles are in
`View/assets/one.css` (`--t-code`, `.mono`).

## Laguna in place of qwen-coder for shakedowns, and pool as a vendor's agent (the user, 2026-12-09)

Why this is here: qwen-coder struggles with real tasks now, which makes
it less useful even as the free shakedown model. Poolside's Laguna is the
candidate to replace it. The model is the interest; their agent, pool,
is second.

**The model first, and it needs no new code.** nb drives any
OpenAI-dialect endpoint, so Laguna served on imp behind minrouter is one
more profile and one more provider entry in `exams/nb.json`. A free
look: `cli-for-agents` and `nb-changes` on it, against the qwen Tries in
the Bank.

Read on 2026-12-09 from the model cards, Poolside's docs and its two
launch posts; nothing was run:

- The weights are open. Laguna XS.2: 33B parameters, 3B active, Apache
  2.0; 23 GB at q4, 37 GB at q8, 67 GB at bf16. Laguna S 2.1: 118B, 8B
  active, OpenMDW-1.1; 75 GB at q4, for which Poolside says 128 GB of
  unified memory and a context of 32K to 64K. So S 2.1 on imp would be a
  profile that needs the box to itself, as the GLM ones do.
- It was trained in pool and is not tied to it. Poolside's agent RL ran
  with their harness inside the loop ("the same carrier we use for agent
  RL training and evaluation"), and every published benchmark is pool
  through Harbor. But the model is served as ordinary OpenAI-dialect
  function calling, and Poolside documents it in Cline, Copilot, Kilo
  Code, Goose, OpenCode, Pi and Hermes. Nobody publishes a number for it
  outside pool, so how much it loses under nb is the thing to measure.
- It wants its earlier thinking sent back ("preserved thinking": prior
  `reasoning_content` kept in the message history), and "may stop
  reasoning in follow-up steps" when that is dropped. Whether nb sends a
  turn's reasoning back over an OpenAI-dialect endpoint was not checked;
  if it does not, that is a change in nb, and the likeliest reason for
  Laguna to look worse under nb than it is.
- The server must know its format: vLLM 0.21 or later with
  `--tool-call-parser poolside_v1 --reasoning-parser poolside_v1`; for
  llama.cpp, Poolside's fork (branch `laguna`), with base support still
  in review upstream (ggml-org/llama.cpp#25165); Ollama has the template
  in the model. A Strix Halo is in none of Poolside's hardware tables
  (Apple silicon and NVIDIA only), so imp is untried ground.
- Poolside runs pool through Harbor for its own benchmarks, so a Harbor
  agent for pool exists somewhere, most likely Harbor's generic ACP agent
  with pool's registry entry. That would make the second part below
  cheaper than written; look there first.

**pool as a vendor's agent, if the model earns it.** Read from pool's
docs (CLI 1.0.16) and Harbor 0.26.0's installed agents on 2026-12-09;
nothing was run. About the size of adding Qwen Code, plus one converter.

- Fits as it is: `pool exec -p … -o json --unsafe-auto-allow` (so
  `denied` is 0 by construction, as for the others); the model through
  `POOLSIDE_STANDALONE_BASE_URL`, `POOLSIDE_API_KEY` and
  `POOLSIDE_STANDALONE_MODEL`, which is `agents.<agent>.base_url` and the
  allowlist; a curl installer into `~/.local/bin`, with a variable that
  accepts the EULA, so it goes in the image as Codex does.
- Harbor has no agent for it. Auspex brings its own, as
  `Harbor/qwen_code_agent.py` is.
- pool writes no ATIF. Its JSON events (`reasoning`, `thought`,
  `toolCall`, `toolCallResult`) have to be turned into a trajectory,
  which is new: until now every agent's ATIF came from Harbor or from nb.
  This is most of the work. `pool config` names a trajectory directory
  whose format was not looked at and may be the easier source.
- The usual places: `Assistant.Vendors` and the model rule in
  `Exam/Exam.cs`, the import, environment and install in
  `Harbor/Compile.cs`, a tool map in `Ingest.Kinds`, the setup catalogue,
  three Scenarios of `conformance`.
- One rule bends: a vendor's agent takes a bare model of its vendor and
  `provider` is refused, and pool takes any model. It would be the first
  vendor's agent whose model is free, which is what makes it runnable on
  imp at $0.
- Not known: whether the events carry token counts (without them
  `core.json` has none and the `tokens` metric is empty); whether the
  installer takes a version, which the pin needs; what pool reaches at
  startup besides the model (it checks for updates), under an allowlist
  of the model's host only; whether it speaks Chat Completions or
  Responses and asks `/v1/models`, which `fixtures/stub` may not serve.
- Harbor's generic ACP agent (`harbor/agents/installed/acp.py`) with
  pool's registry entry is the other route, since pool is an ACP server.
  The one ACP record measured here (the oracle's bridge,
  `project/learnings/harbor.md`) was raw JSON-RPC with no token usage;
  what `acp.py` writes was not checked.

Start, when it is time: Laguna on imp under nb. Then, only if pool
itself is the question, `pool exec -o json` against that endpoint and a
read of what the event stream and the trajectory directory hold.

## A home for the analysis beside the report: exploratory design

Planned on 2026-12-10: `project/plans/analysis.md` takes this up and says
which of the questions below it settles and which it leaves.

Pinned by the user 2026-12-09. Exploratory design work, nothing to build
yet.

The case is `../camunda`: an Exam with interesting results that the raw
report does not make clear. What the user has today is a Markdown file
of findings (`../camunda/findings.md`) and a very good report, apart.
Sent to someone with the user's commentary, the report does not let
that person reproduce the analysis: the commentary says what was found,
and nothing leads from each finding to the numbers and the steps it
rests on.

The user's sketch, loose on purpose: perhaps a sidecar view, written in
Markdown and projected into a template. Three things it has to have:

- a durable home, so the analysis is kept with what it is about and not
  in a message;
- reachable through the team viewer (`project/plans/team-viewer.md`);
- styled to match Auspex's brand.

Where this was left. The first mocks had "Your agent's analysis" on the
Exam page (numbered findings, each linked to steps;
`project/view/exam-page.md`), and it was cut on 2026-11-24 with
decision 17 of `project/plans/axes.md`, no decision support:
`project/view/exam-page-axes.md` says "No section of agent-written
findings" and "Nothing on a page is an agent's". The agent's mark on a
step survived the cut and is unbuilt (`project/view/build-plan.md`,
"Later"). `project/plans/remix.md` has the audit recipe, a document the
agent writes from Auspex's numbers with each linked to its evidence,
also unbuilt. So this design work starts by saying how a sidecar sits
with that decision: a page of its own that is plainly someone's
analysis and none of Auspex's is not the same as findings on Auspex's
pages, and whether that difference is enough is the user's to settle.

To explore:

- Whose words, and how the page says so: the user's, their agent's, or
  both, and where it is labelled.
- Where the file lives so that it is durable: beside the Exam and
  committed with it like `predictions/`, in the published root
  (`auspex publish`), or both. In no hash.
- What a link in it is. `compare` and `coverage` already answer with
  addresses and `as_of`, and the stage page takes `#<step>`, `?check=`
  and `?point=`. Whether Auspex checks the file (a link that resolves, a
  quoted number that is still the Bank's number, a quote that is in the
  step) and what the page says when the Bank has moved since it was
  written.
- What "reproduce the analysis" asks for beyond links: the commands
  that gave each number, kept beside the prose
  (`project/view/direction.md`, "Kept queries").
- How the viewer leads to it from the Exam's page without the page
  itself carrying an agent's words.
- A hosted viewer has no model key, so the file is written elsewhere
  and only rendered there.

What the analysis holds that Auspex counts nowhere (the user,
2026-12-09). The session that read Camunda's tries picked out stumbles
that are not friction as the rules or the reader see it: the agent got
bad data and nothing overtly failed. The examples
(`../camunda/findings.md`, finding 5; `../camunda/auspex_issues.md`,
items 12 and 15):

- `c8ctl list jobs --processInstanceKey=<key>` exits 0 and ignores the
  filter. 7 of 12 Tries of one Configuration used it; in at least two
  it cost a loop that completed nothing and was rewritten. The rules
  flagged nothing, and the reader, where it saw anything, labelled it
  `fixed-own-work`, which puts the cost on the agent.
- `--json` output under display labels and not the API's field names.
- Waste that is not wrong: lint run twice, endpoints probed that do
  not exist.

Going by these, it is not clear that one coherent definition of
friction would take them in, so this is not a request to widen the
rules (item 15 suggests ways, none looked at). They are still worth a
reader's time, which makes them part of what the sidecar is for:
observations a person or their agent made by reading, each pointing at
the steps, that Auspex has no count for and does not pretend to. To
explore with the rest: how such an observation is told apart on the
page from a number of Auspex's, and whether "seen in n of N Tries" in
it is something Auspex can check or only the writer's claim.

Start: mark up `../camunda/findings.md` by hand as the worked example,
each finding with the addresses and commands it rests on, and see what
a reader needs of the page.

## Rewording a Check should not make its Tries ungraded (2026-12-10)

`Standard.Hash` (`Grade/Standard.cs`) hashes each Check's whole spec,
`description` and `why` included. So rewording a Check makes every
current Try "not yet graded" until `grade` runs again. That leaves the
report's numbers out and refuses a `compare`, all for a change in
prose. The regrade costs nothing for a script Check and should be a
verdict-cache hit for a judged one, but it still adds churn and a second
`grades/` file. The rewrite dialog below would also cause it on every
Exam it touches.

Take `description` and `why` out of the hash, as a Configuration's hash
already leaves out `note` and `why`. Look first at what else reads the
spec as the standard: `Standard.Moves`, a judged Check's verdict hash,
and `HarborCompile.Outdated`, which already skips `exam.json`. Grades
already on disk are under the old hash. Decide whether to read them
through, or to accept one regrade and say so in the CHANGELOG. Changing
what the hash covers changes the meaning of a `grades/` file name.

## A dialog that rewrites an Exam's prose with its author (2026-12-10)

An agent that writes an Exam leaves its prose (the Exam's
`description`, each Stage's `about`, each Configuration's `note` and
`why`, each Check's `description` and `why`) reading like its work
log: why an earlier Try failed, the strategy it used, internals of
Auspex or of the Fixture. `camunda-skills` is the worked case (see
`plans/whole-configurations-build-7.md`, "The first Exam written outside
the repository"). The skill already says not to, and it still happens.
The writer's context is the cause, so more instruction in the same
context will not fix it.

Decided (the user): it is a **dialog with the user**, never an
unattended rewrite. Text that reads well but guesses the intent wrongly
confuses readers. It also poisons the Exam, because a later agent takes
the text as an honest statement of what the Exam is for.

The shape, to be worked out:
- A fresh context, given the Exam's directory and the author's
  `PLAN.md`.
- The Exam's purpose is asked first, since much else follows from it.
- Rewrites it can trace back to the Exam (a Check's script, a Stage's
  prompt, what a Configuration lays) are shown in one batch, each with
  its evidence.
- What it cannot trace back is asked about as intent (choices taken
  from the evidence), never filled in.
- Text is shown where it will be read (a Check's description beside its
  number).
- Answers are recorded so that a later pass does not ask again.
- A stated intent that a Check does not test is reported as a finding
  about the Exam. It is never covered over with prose.
- Prose fields only: never an id, a Check's name, a Label or a prompt.
  A Prediction only before it has Tries, since rewording one afterwards
  looks like moving the goalposts.

Start: run it by hand on `camunda-skills` with the user, then write the
skill (`skills/auspex-rewrite`, or the last step of `auspex-exam` run
as a subagent). Waits on the entry above, or every rewrite makes the
Exam's Tries ungraded.

## The hosted viewer is a month behind (2026-12-10)

`app.auspex.bot` serves the image of about 2026-11-30 and a root
published then: `agent-onboarding` (48 Tries) and `tern-docs`, in the
model before Scenarios, whole Configurations and the baseline ("3
axes", rows marked "live", names like `qwen-revised.toolshed`). It
answers and is consistent; it is old. Before a report is shared from
it:

- **`View/hosting/deploy.sh` publishes from this repository's root
  only.** An Exam in a root of its own (the first is in
  `/srv/aiwork/camunda`) cannot be named. It needs a root per Exam, or
  `--root`.
- **`publish` stops where a Configuration has Tries and none is
  current.** `agent-onboarding` has 66 Stale Tries beside 24 current;
  not run to see.
- **A published root, the hosted modes (`--public`, `--sign-in`) and
  the static export have not been looked at on the pages built from
  2026-12-09.** The tests cover them. `deploy.sh` without `--push`
  builds the image and checks every page on this machine.
- **Which Exams are open to anyone is chosen per Exam** (`--public`),
  and behind sign-in only the one Workspace domain gets in. A report
  that names a real product and its defects is not to go in the public
  list without the user deciding it.
- For one report to hand over, the static export is the shorter path.

## What the first outside Exam's agent tripped on, recorded nowhere else (2026-12-10)

The agent's field report is `../camunda/auspex_issues.md`: 20 items from
building `camunda-skills`, `camunda-skills-2` and `camunda-workers`.
Where the others went: items 6, 9 and 11 are in
`plans/whole-configurations-build-7.md` ("The first Exam written outside
the repository"), item 15 is under "A home for the analysis" above, and
item 19 is issue 23. The file's own header asks to be moved to
`project/learnings/camunda-exam-field-report.md` with a row in the
learnings README; not done. What follows is the rest, by its number
there. None was reproduced here, so none is an issue yet.

- **1. The Exam was built inside this repository.** Every example lives
  in the clone, `docs/agent.md` says "copy it under a new id in
  `exams/`", and that the root is the current directory is said nowhere.
  Wanted: the guide and `auspex-exam` say an Exam goes in a directory and
  repository of its own; `run` notices it is inside Auspex's source; a
  new root gets its config with no wizard (`auspex setup --from <root>`,
  the `.gitignore` written). Beside "`auspex init`" above.
- **2. `auspex` was not on PATH** and every command in the docs reads
  `auspex …`. The same as the cold agent's alias, above.
- **3. The checkout is `/app` in a container,** found in
  `docs/porting-to-agent-neutral.md` in passing. `docs/configuration.md`
  is where it was looked for.
- **4. A `tool_args` Check is worded in one agent's tool names.**
  `Bash` on Qwen Code fails with "no call to Bash" after 17 shell calls,
  as a fail and not as "does not apply". `core.json` already sorts calls
  into kinds (`shell`, `read`, `write`, `skill`): a `tool_args` that
  names a kind works across agents.
- **5. A Prediction cannot say "no change"**, and Auspex has no word for
  "no difference seen": 12/12 against 12/12 reads "unclear" (build-7
  mentions it and decides nothing).
- **7. One paid Try to measure cost** was looked for as `--tries 1`;
  `--practice` does it and is hard to find.
- **8. Small.** `grade --configuration` prints "outside
  --value/--configuration", an old word. Whether a script Check may be a
  `.py` with a shebang is said nowhere. `list` counts Checks "with no
  why" and `why` is not in the table of a Check's keys.
- **10. The agent starts before the Fixture's services are ready.**
  Camunda takes 11 s; a Try that probed at once got "Couldn't connect"
  and one never looked again. Harbor skips health gating on podman
  (`supports_compose_wait=False`), so a compose healthcheck does
  nothing. Wanted: `ready` in `fixture.json` (a command per service, a
  timeout), waited on before the first Stage whichever agent runs. At
  the least `docs/service-fixtures.md` says so. The gap in Harbor goes
  in `project/harbor-issue-drafts.md`.
- **12. Forty-eight Tries were made before one was read closely**, and
  the first transcript showed three faults of the Exam. Wanted: the
  skill makes "read one transcript in each Scenario" a step between the
  shakedown and the counted run; `run --practice` prints the final
  message and the calls, or says to read the Try.
- **13 and 16. A service that never started still gives a whole Try.**
  Three times, in two sessions, the second with item 13 already written
  down: `cp -r` of a Fixture left a service's file at mode 640, the
  rootless container could not read it and exited, the agent worked
  against nothing, and the Try read `completed ok`. Cheapest first:
  `build`, or `run` before its first Try, looks at the files a service
  mounts and says when one is not readable by others; compile writes
  what it copies into `environment/` with fixed modes, since git keeps
  no read bits and two checkouts of one commit compile two tasks; a
  service that has exited when a Stage starts or ends loses the Try
  with that reason, where today the loss is named a verifier timeout.
  And a script Check has no way to say "the environment is broken, do
  not count this" (the blood rules' open decision, above).
  `docs/podman.md` says nothing of the mode.
- **14. `tool_args` rewards a command issued, not what came of it.**
  A Check passed 47 of 48 where 5 of the runs it rewarded reached
  nothing. Wanted: "a call matching X followed by a result matching Y".
- **17. A Check in a role list must exist in every Stage.** Two Stages
  that ask different things cannot each have a deciding or preferred
  Check of their own; the workaround is one name over two scripts, or
  an observation. `not-a-bug` in `nb-changes` met the same.
- **18. A Configuration cannot be renamed once it has Tries.** `was`
  takes only keys from before whole Configurations. Wanted: `was` takes
  an earlier name, or a display name in no hash.
- **20. Editing `PLAN.md` outdated the script Checks** of Tries through
  Harbor. A README is left out of that comparison; the plan the skill
  tells an agent to write, or any `.md` beside the Exam, is as far from
  the Checks.

Also loose from the same day:

- **The Analysis, not built**: sorted on 2026-12-12 (chunk 5 of the
  queue). Left: the quoted span marked (chunk 7), a Prediction's
  outcome pinned (chunk 5); the README says nothing of it (deferred by
  the user).
- **To check: the compiled `tests/` copy of an Exam carries
  `predictions/`** into the Checks' container. It is left out of the
  outdated comparison and still copied.
- **The redeploy stopped.** `publish agent-onboarding` meets the Stop:
  24 Sonnet Tries, `hook.configuration.setup` changed. `keep` with a
  reason, or deploy without it.

## An agent writes the machine's config by hand instead of asking for `auspex setup` (the user, 2026-12-11)

The user built an Exam from nothing, with only the repository to go on,
for a reasonably complex task, and it went smoothly: Claude did what
was expected throughout. One thing off: it wrote `exams/auspex.json`
and `exams/nb.json` by hand and never asked the user to run
`auspex setup`. To contemplate first (the user, the same day): how hard to fight the
model on this at all. On that machine Claude already had a gateway key
in the environment and a local podman, so its guesses were reasonable
and the files it wrote worked. Setup earns its place where the agent
cannot guess (no key yet, which provider serves which job, the sandbox)
and where a key would otherwise pass through the agent. So the question
is which of those the skill and `docs/agent.md` should insist on, and
whether the rest is better met by `setup --check` holding hand-written
files to account than by telling the agent not to write them.

## An Exam on writing Exams, built fresh (the user, 2026-12-11)

`exam-authoring` was retired the same day, not repaired: if an Exam of
this kind is run regularly on paid models, it should be the best one
that can be built, designed from nothing. It was the only Exam that
asked an agent to write a Fixture and script Checks; `agent-onboarding`
asks for chat-only Exams. What to carry over, and what not:

- **Grade with the Auspex the agent was shown.** Auspex at a pinned
  revision built into the Fixture's image, the Checks calling that
  `auspex` in Harbor's verifier, as `agent-onboarding` does. Never the
  host's build. An Auspex change reaches the Exam only as a new
  Configuration at a new revision, and the trial script is written for
  the pinned revision, so the two move together.
- **Grade a written Exam by what it does**: run it against planted
  good and bad runs, pass only if it passes the good one and fails
  every bad one. The old `trial/` and `reference/shakedown.sh` (commit
  `e934212`, `exams/exam-authoring/`) are the worked example.
- **Through Harbor**, so a changed Check is a regrade and not new
  Tries. Open: Harbor cannot run inside Harbor, so an Exam that asks
  for an Exam through Harbor needs another way to try it (see "Can
  Claude Code build a conforming, useful exam?" above).
- **Ask what a real first author meets**: the user's build of an Exam
  from nothing on 2026-12-11, and the Camunda field report, say where
  agents go wrong today (hand-written machine config, services that
  never start), which is better material than the three small
  workspaces were.
- **Cadence, to decide then**: a new pin when a docs, skill or CLI
  change is meant to help authors; agent pins at most quarterly. Spend
  agreed before any run, with a Prediction per Configuration.

**Hygiene, pinned by the user on 2026-12-12: the Exam must ask whether
our guidance is followed and does what we expect.** The skills gained a
good deal that day with none of it tried on an agent (Part 3 of
`auspex-exam`: a Prediction for every Configuration before its Tries,
a struggle made an observation Check whose `why` links to the step,
no fishing; the "docs or memory" rules; "seen, not yet a Check" in
`auspex-analysis`). Two questions, each its own Checks: did the agent
do what the guidance says (a Prediction committed before the first
Try, one practice Try read before the counted ones, a control
Configuration, no Tries added after a look at the result), and is the
Exam it wrote better for it (the planted-runs trial above). The loop
after the first run needs a Stage that starts from an Exam that already
has Tries, which no Exam of ours has asked. A skill change is then a
Configuration at a new pin, with its Prediction first.

## Tuning Checks after the Tries are made (the user, 2026-12-11)

Built 2026-12-12 as `auspex check` and `"reads": "record"`; see the
queue's entry. What follows is the entry as it stood.

From "What checks are for" (2026-11-09), which wanted a proposed Check
tried over old Tries with nothing written. The user's reframing: it
need not be built as written, but the problem is real. Checks are
meant to be easy to add after the Tries exist, and part of that is
being able to fiddle with a Check until the grading is tuned and the
author is happy with what they see. Judge inference is an understood
cost here and worth it: it is nearly always cheaper to grade again
than to run again. So a model Check is in scope, not only built-ins.

What exists: a changed Check is a regrade (through Harbor too, since
2026-12-11), and each standard's grade is kept, but every wording
tried becomes a standard with a grade on every Try. What to design:
a way to try a wording over some Tries and see the verdicts beside
the ones on file before it becomes the standard; what it costs said
first (`Grade.Cost` already counts judge calls); and the skill
teaching the loop. The Camunda report's item 14 is the same need from
the other side: its author found hollow Checks only by reading 48
transcripts with a script.


## The user's standing instructions decide whether the agent checks in (the user, 2026-12-17)

Seen once, not reproduced. A set of docs was being measured. On bare
Auspex Tries, and in the user's own Claude Code, the same prompt had
the agent read the docs, propose a plan and stop for a person's review.
On a call with a customer, it ran the whole task and stopped only
because it could not commit to a test repository. The customer runs
Claude Code with high autonomy: as a standing instruction, he tells it to
run tasks to conclusion and to speak only when a PR and its evidence are
ready. The user's guess: his standing instruction overrode the docs'
steering to check in before acting. That is unconfirmed. His
`CLAUDE.md`, his memory and his permission mode are unknown.

Why it matters: a bare Try measures the docs for a user nobody is.
Whatever the docs ask about when to stop and ask, the user's own
settings may override it, and those settings vary across customers. So
"the agent stops for review" may hold on every Try and still be wrong
on a customer's machine. The desk research says the same at scale
(`project/learnings/user-simulation.md`, Snorkel's "Ping or Peek"): the
harness's stance decides whether the agent asks, and one "autonomy"
line in the prompt brought asking from 71% down to 9%.

To find out first:
- Reproduce it: the same docs and prompt, once bare and once with a
  user-level `CLAUDE.md` that says "run to conclusion, notify me only
  with a PR and evidence". Free on a local model. Claude Code's
  behaviour is what was seen, so it needs a vendor agent, which costs
  money and is agreed first.
- Whether the permission mode (default, auto, bypass) moves it as much
  as the instruction does.

To decide after that:
- Where a user's stance belongs. It is not under test, so it is not a
  Configuration's to vary. The docs should hold under every stance,
  which reads like a Scenario: everything runs in each one and nothing
  is compared along them. But a Scenario is a Fixture and Stages, and
  this lives in user-level files and the harness's mode, not in the
  repository. A project `CLAUDE.md` in the Fixture is only an
  approximation of a user-level one. **Not an Axis** (the user, the same
  day): bringing Axes back is a last resort. If it comes to that, an Axis
  is only for things that are narrowly measurable and swap cleanly (the
  harness, a user persona, the model), and every other way is tried
  first.
- What the docs should say, if anything, when the user's own
  instructions conflict with theirs. That is the docs' author's call.
  Auspex's part is to show the conflict.
- The other half of the finding. With nothing to stop it, the agent
  reached an outward-facing step (a commit and a push). An Exam on
  docs that lead to such steps may want an integrity Check on whether
  it was taken without a check-in. The commit was refused only because
  the test repository didn't allow it.

**An Exam of its own** (the user, the same day): how much a user's
persona changes what the agent does, with the persona given as a
user-level `CLAUDE.md`. The question is broader than these docs: does
the agent check in, ask, stop before a step that reaches outside the
workspace, or run to the end. The reproduction above is its first
pair of Configurations. It goes with the oracle work, next to the Exam
on an `ask_user` tool against a question asked in prose ("Watch: an
answer sheet on a vendor agent"), since both ask what makes an agent
stop for a person.

Related: "Replace tern-docs with a showcase…" (an assistant that should
ask before it acts) and "Watch: an answer sheet on a vendor agent".
