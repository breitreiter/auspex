# Commands

Every command reads and writes files under the repository that holds your
exams: `exams/` and `fixtures/` (yours, in git), `bank/` (every try made,
gitignored), `log/` and `exams-seen/` (what each `auspex run` did and the
exam as it stood, gitignored) and `reports/` (derived, written by
`auspex report`). The words are in
[`configuration.md`](configuration.md#layout-and-vocabulary).

## Every command

```bash
auspex setup                 # ask for each variable this machine's config names and nothing sets (a key unseen), keep it in your env file, try it; writes a first config where there is none
auspex setup <NAME>          # ask for that one again, to replace a key
auspex setup --check         # what the config names, what is set and where each key is used, in plain lines for you or your coding agent; --probe tries every key and lists the models it reaches
auspex list [exam]           # validate; the exam's scenarios, its configurations with what each says and the labels they carry, and each one's current tries against those wanted
auspex list --label kind=bugfix   # only the exams carrying that label
auspex list <exam> --json    # the same as JSON (list/2), for an agent
auspex run <exam>            # make the tries the exam lacks: of every configuration not retired, in every scenario
auspex run <exam> --configuration <name>   # only that configuration
auspex run <exam> --label change=terse   # only the configurations carrying that label
auspex run <exam> --start-over   # make the tries though every earlier one no longer matches ("When no try matches")
auspex run <exam> --jobs 8   # make 8 tries of a configuration at once, for nb run bare; its hooks stay around all of them, tries through Harbor go one at a time
auspex keep <exam> --part <part> --reason "..."   # a part that moved is the same thing: the tries stale by it count again, on your word (exams/<exam>/kept.json; commit it); --json answers as keep/1
auspex run <exam> --practice # a practice try of each configuration asked for, to read: graded, never counted ("Practice before measuring")
auspex run <exam> --config exams/auspex.other.json   # another machine file in place of exams/auspex.json; also list, grade
auspex build <exam>          # nothing run, no model: what each configuration changes in the starting workspace against the one it was made from (kept in exams/<exam>/built.json; commit it); where tries no longer match and the workspace they began from is the one built now, kept as the same thing by measurement
auspex build <exam> --configuration <name>   # one configuration's change, with its text
auspex grade <exam>          # the checks over every stage of every current try -> checks.json; model verdicts cached in verdicts/
auspex grade <exam> --rejudge   # call the judges again instead of reusing the verdict files
auspex grade <exam> --judge glm=k2   # compare k2 against glm on the checks glm grades; checks.json is untouched
auspex grade <exam> --configuration <name>   # only those tries (also --label); the rest keep their grades, so a paid judge pass can be staged
auspex tries <exam>          # every try in the bank, one line each, with what became of it ("Reading the Tries", below); --json answers as tries/1
auspex read <exam> <try>     # a try's stages as pages to read: steps, what it wrote, checks not passed, the answer ("Reading the Tries"); <try>/<stage> for one stage
auspex read <exam> <try>/<stage> --step 7   # one step whole, nothing cut
auspex read <exam> --only answer   # one part of every try: steps, wrote, checks or answer; --json answers as read/1, nothing cut
auspex grep <exam> '<regex>' # one question of every try, over the whole record: each hit with its step, and the tries with none ("Reading the Tries"); --json answers as grep/1
auspex grep <exam> '<regex>' --kind shell --in command   # only the commands of shell calls; --in command,result,said,answer,wrote; --try <id> (repeatable)
auspex check <exam> <check>  # ask one check, as exam.json has it now, of the tries already made; nothing is graded ("Trying a Check", below); --json answers as check/1
auspex check <exam> <check> --linked   # only the tries its why links to; --try <id> (repeatable) names them yourself
auspex report <exam>         # reports/<exam>/explore/{results.jsonl,stats.json,summary.md}, stamped with what they were built from
auspex compare <exam> <configuration>   # JSON (answer/6): that configuration against the exam's baseline
auspex compare <exam> <one> <other>     # JSON: one configuration against another
auspex compare <exam> --label change=terse   # JSON: each configuration so labelled against the baseline, as a list of answers
auspex coverage <exam>       # JSON: every configuration in every scenario, with the tries it has
auspex predict <exam> [name] # pin a prediction: record the checks it was made under
auspex analysis <exam>       # check the exam's Analysis (exams/<exam>/analysis.md): every link and quote held to the exam and its bank; writes nothing; --json answers as analysis-check/1
auspex analysis <exam> --stamp --by "<harness>, <model>"   # the same, and with nothing to fix write analysis.json: the byline and what each cited comparison read
auspex publish <exam> --dir <directory>   # the exam as a viewer reads it, as a root of its own with this machine taken out of the records; --json answers as publish/1
auspex retire <exam> <configuration> --reason "..."   # retire a configuration (exams/<exam>/retired.json; commit it). Nothing is deleted; run makes no new tries of it
auspex retire <exam> <configuration> --bring-back     # undo that
auspex retire <exam>         # which configurations are retired, since when and why; --json on any form answers as JSON (retire/1)
auspex --version
```

`run` keeps the exam as it is on disk under a ref of its own, and marks
the tries made while files of it are not committed ("Committed, or said
not to be", below). `--uncommitted` is accepted and does nothing.

`--configuration <name>` and `--label <key[=glob]>` narrow `run`,
`build`, `grade`, `report` and `keep` to that Configuration,
or to every Configuration carrying the label. `--configuration` can be
given more than once, for each one named; `compare` takes one. In an Exam with Scenarios
a Configuration is run, graded and read in every one; `--scenario <id>`
narrows those verbs to one, and holds a `compare` to it. A Try is then
said as `terse in fetchcli`, addressed as `<name>@<scenario>/<n>`, and
every file and answer names `configuration` and `scenario` apart.
`compare` and `coverage` also take `--as-of <time>`, the answer as it
stood then. `--value` and `--within`, which went with axes, are refused
with what stands in their place.

## What an exam's tries are

An exam says how many tries it wants of each configuration, in each
Scenario (`tries` in `exam.json`). Its tries are its bank: every try under `bank/<exam>/`,
whenever it was made. One made last week counts as one made today. A try
is **current** while what it met is what it would meet today, and
**stale** once any of it moved. What it met is written down when it is
made, part by part, in `met.json` in the try's directory (`met/1`):

| part | what it is |
|---|---|
| `who` | the agent, its version, nb's harness, the provider and model, bare or through Harbor |
| `sets` | every text parameter, with what it resolves to (a default counts; a secret by the variable that holds it) |
| `lays` | the configuration's files laid over the checkout, in the order of its chain, and each tree parameter, by content |
| `fixture.source`, `fixture.built`, `fixture.services` | the try's fixture: its source by content, how its image is described, and its services directory |
| `program` | the program template (not for a vendor's agent, which never sees it) |
| `hook.configuration.setup`, `…teardown`, `hook.try.setup`, `…teardown` | each hook script |
| `chained`, `limits`, `oracle`, `nb.runner`, `nb.mounts` | how the stages run: chained or not, the limits through Harbor, the oracle where a stage has a sheet, the exam's runner and its mounts on a bare run |
| `stages` | the stages the try was asked, in order, each by its id, prompt and answer sheet |

A stale try is left out with the part that moved, counted in tries:

```
  4 tries no longer match, left out: fixture.source of tern-shop changed (3f9a1c20 then, 81bb02e7 now)
```

**Stages** are held to one rule: a try is whole or it is not counted.
On a chained exam the stage list in order is one part, and any change
to it stales the tries. Otherwise each stage stands by itself:

- **A stage taken out** stales nothing. Its attempts are **orphaned**: kept,
  read by nothing, and current again if the stage comes back word for
  word, id included. The stages in another order stale nothing either.
- **A stage added, or changed,** stales the tries of the configurations
  it applies in, and the line says which stage they lack. A stage is
  its id, its prompt and its answer sheet, so a stage renamed is
  another stage; its `about`, `expect` and checks are not part
  of it. `run --start-over` makes whole tries in their place. Nothing
  gives an earlier try the stage it lacks yet; the tries are kept so
  that something can.

```
  4 tries no longer match, left out: lacks stage error-handling
  4 attempts are orphaned, of a stage no longer asked there: warm-up (4). Kept, read by nothing, and current again if the stage comes back as it was
```

**Bringing a stage back.** A stage that was taken out, renamed or
reworded comes back with its attempts when its id, its prompt and its
answer sheet are again exactly what the tries met, and nothing else
has to be said. `auspex list <exam>` names the stage (the orphaned
line above, or "lacks stage …"). What the stage was is kept with every
run that made tries of it, in three places; take the first that
exists. The run's snapshot holds the whole exam directory, answer
sheets included: `log/<id>/entry.json` names it under `snapshot.ref`,
and `git show <ref>:exams/<exam>/exam.json` prints the definition (a
sheet is at the path the stage's `oracle` names, under the same ref).
`exams-seen/sha256-<hash>.json` holds `exam.json` alone as it stood,
under the entry's `exam_hash`, and is there outside a repository too.
And the exam's own git history has it when the exam was committed.
Copy the stage's `id` and `prompt` back character for character, and
the sheet's file byte for byte; `about`, `expect` and the stage's checks
may differ. Then `auspex list <exam>` shows the
attempts as current, with no orphaned line and nothing lacking. If it
still says a stage is lacking, the text is not the same: a trailing
newline in a prompt counts. To keep a reworded stage's attempts
without putting the old words back, that is `auspex keep <exam>
--part stages --reason "..."`, the author's word and not an agent's.

The checks, their scripts and the expected values are no part of it:
they are the standard, and a change there is a regrade. Nor is what a
reader sees (`about`, `note`, `labels`) or what the run was made under
(versions, `--runner`, `auspex.json`), which the log entry keeps. A Try
made with `--runner` on the command line (`--runner none` runs nb on the
host, a shakedown) is therefore counted with the Tries made the way the
Exam names, and said to be wherever it is read: `list`, the report and
every comparison carry "Try 2 of terse was made with no runner, not in
the one the exam names (`--runner`): it is counted with the rest." Two
things are not covered: a file a hook reads that is not the hook, and
what an image step or a service does with what it is handed.

**Where a try started** is measured, not met, so it is no part of the
record: a try is never stale for it. Bare, a try's start is the git tree
of its workspace after the configuration's files were laid and the setup hook
ran; through Harbor, the content of the compiled `environment/` its
image is built from (what the build is handed, not the image). Each
stage's manifest records it (`start_tree`), and so does `met.json`
(`start`). The files of each start are kept once, in
`bank/<exam>/starts/` (`start/1`: each path with its sha256). When one
configuration's current tries began from more than one workspace,
`list` and `grade` say so, the report has a section ("Started
differently", `stats.json` `started_differently`), and every comparison
that reads those tries carries it as a caution:

```
  sonnet: its 4 tries started from 2 workspaces (1 path differs: vendor/lock.json)
```

**Where the model calls went** is recorded too, and is no part of the
record either: each stage's manifest has `endpoint`, the agent's
`base_url` from `auspex.json` or, for nb, its provider's `Endpoint` in
nb's config, as the file writes it, with every `${VAR}` left unresolved, so
no host or key a variable holds is written down. A Try whose provider
has no endpoint (Mock) records none. The report gives each
Configuration's endpoints, with how many Tries reached each
(`stats.json` `endpoints`, and `summary.md` beside what the
Configuration says), so a model named on one route and served on
another shows on the page. A changed endpoint stales nothing.

In each setting of a comparison where each side began from one start,
`compare` gives the paths that differ between the two (`start_differs`:
`added`, `changed`, `removed`, fifty of each at most), or says in
`start_not_compared` why it cannot: a side with several starts, one not
recorded, or one side bare and the other through Harbor.

A try made before records were kept is given one by the next `run` or
`grade`, if it still matches by the hashes it was made under. Its
fixture's source is read off its manifests, and how its stages ran off
the exam as it stood. A part that cannot be checked is taken as it is
today, and the record says which (`adopted.taken`). `run` first says where each configuration stands, and what it
is about to make. Before that it looks at git: while a file of the exam's
directory or of a fixture's is not committed, it stops and lists them
(see "Committed, or said not to be" below).

```
$ auspex run tern-docs
tern-docs: one job of 6 stages, 4 attempts wanted
  docs=as-shipped,assistant=sonnet   4 of 4 attempts
  docs=restructure,assistant=sonnet  2 of 4 attempts   making 2
  docs=none,assistant=sonnet         4 of 4 attempts
run 20261118-0912-tern-docs-k20g: 2 attempts to make
  docs=restructure,assistant=sonnet/3/quote-at-checkout  completed  ok
  ...
  docs=restructure,assistant=sonnet/3  whole  412.6s
2 attempts made: 2 whole
```

Run it again with nothing missing and it ends `nothing to make`.

A try is every stage that applies in its configuration, once, in one
workspace. It is kept under an id of its own,
`bank/<exam>/tries/<try id>/stages/<i>-<stage>/` (directly under
`bank/<exam>/` for a try made before 2026-12-06, which is read where it
is), and its manifests say which
configuration it ran as; its number (`/3/` above) is its place among
that configuration's tries. A try comes out one of three ways:

- **whole**: every stage completed, whatever the agent did in it.
- **broke** (a chained exam only): a stage was stopped by a limit, so
  the stages after it were not reached. It still counts.
- **lost**: a stage did not run (a hook failed, nb or Harbor did not
  start, the provider failed). None of it counts, and it is in no
  number.

**After a crash, run it again.** A try is never taken up part way, since
its workspace is half way through: one that was lost or never finished
is made again, whole, under the next number, by the same command.

**Ctrl-C while a Try runs through Harbor** does not leave at once. Auspex
ends Harbor, removes the containers, network and images that Try left in
the engine, says what it removed and exits 130. This takes up to about
fifteen seconds; a second Ctrl-C leaves at once and removes nothing. The
Try is not counted and the next `run` makes it again.

So naming a configuration makes only its tries, and raising `tries`
makes only the extra ones. A configuration no longer wanted is retired
(below); its tries stay.

### When no try matches

`run` and `publish` stop, before anything is made or written, when a
configuration they were asked for has tries that no longer match what
the exam is now and none that does. The exit code is 3: not a failure,
a question.

```
$ auspex run tern-docs
exams/tern-docs: 12 tries no longer match what the exam is now.

  fixture.source of tern-shop changed (3f9a1c20 then, 81bb02e7 now)
    as-shipped                         4 tries
    docs=restructure,assistant=sonnet  4 tries
    docs=none,assistant=sonnet         4 tries

Which is it?
  a new thing      give it a new name and leave the old one as it was
  the same thing   auspex build tern-docs     finds out by measurement, where the starting workspace is the same
                   auspex keep tern-docs --part fixture.source --reason "…"
  start over       auspex run tern-docs --start-over
```

- **A new thing.** Put the old content back under the old name and give
  the change a name of its own (a new value, a new fixture). Both keep
  their tries.
- **The same thing.** `auspex keep <exam> --part <part> --reason "..."`
  says the change made no difference to what an agent meets: a typo in
  a README, a comment in a hook. It writes `exams/<exam>/kept.json`
  (`kept/1`; commit it), one entry for each value the part has in a
  stale try, and those tries count again:

  ```json
  { "schema": "kept/1",
    "kept": [
      { "part": "fixture.source", "then": "sha256:3f9a…", "now": "sha256:81bb…",
        "by": "word", "reason": "a typo in the README", "date": "2026-12-06" } ] }
  ```

  Any part can be kept, and it is your word: `list`, the report (a
  section of `summary.md`, `stats.json` `kept`) and every comparison
  that reads those tries carry the reason and the date as a caution.
  Entries chain, so a try two kept edits back still matches. An entry
  does nothing once the part moves again, and `list` says so. A try
  stale by two parts needs both kept. `--configuration` and `--label`
  narrow it to those tries. It exits 1 with no reason, or when no try
  is stale by that part. One thing cannot be kept: a try with no
  attempt of a stage asked now (a stage added, or renamed). Take the
  stage out, or put it back as it was, and the tries count as they
  are. A stage whose prompt was reworded can be kept
  (`--part stages`).

  `auspex build <exam>` can find it out in place of your word. For each
  configuration whose tries no longer match, it builds the starting
  workspace as it is now (nothing run, no model) and writes entries with
  `"by": "measurement"` when three things hold: every part that moved
  is one the starting workspace holds entirely (`fixture.source` and
  `lays`; through Harbor `fixture.services` too); every such try
  recorded where it started, and they started from one workspace; and
  the workspace built now is that one. Otherwise it writes nothing for
  that configuration and says which of the three failed, with the paths
  that differ. This is for files that moved and did not change: a
  configuration's files moved into the fixture, a directory replaced by the git
  revision that holds the same tree. A measured entry names its
  `configuration` and is about that configuration's tries only, since
  only its workspace was built; so is your word when given with
  `--configuration` or `--label`. Bare, it cannot be measured when the
  exam declares a tree parameter (it is handed over outside the
  checkout) or when the fixture or a configuration supplies a file git ignores.
  Tries made before 2026-12-05 recorded no start and cannot be measured.
- **Start over.** `auspex run <exam> --start-over` makes the tries. The
  earlier ones stay where they are, left out.

Once a try of the exam as it is now exists, the earlier ones are
history: nothing stops, and `run` makes what is lacking. `run --practice`
never stops. `list`, `grade` and `report` never stop either; they say
what no longer matches and go on, and `list` says when `run` will stop.

A configuration's content changed under its name was refused before
this, by a rule of its own. It is now the stop like any other part (`who`, `sets`
or `lays` moved).

`grade` and `report` read the current tries. Stale ones are
listed with what moved and never graded or counted. Grading is
separate from running, and every model verdict is cached beside the
evidence, so a new check or a different judge is a regrade, not a
rerun. That holds through Harbor too, where a script Check runs in
Harbor's verifier when the Try is made. Change the script, a file
beside it, its expected values, or add a script Check, and `grade`
first has Harbor run its verifier again over each such Try, from what
the Try kept, with no agent started:

```
script check acceptance is not as 12 tries through Harbor met it: grading each again in Harbor's verifier, from what the try kept, with no agent started
  as-shipped/1  graded again  171s
```

It costs no model call, takes the engine, and takes about half a minute
a Stage. Only the changed Checks take the new verdict; a Check nobody
changed keeps the one it had, and `grade` says so when it answered
differently the second time. A Try that cannot be graded again says
why, and its verdicts for those Checks are `outdated`: out of every
number, never a fail, named in a line after the grade summary. Such a
Try is made again: move its directory out of `bank/<exam>/` (`grade`
names it) and `auspex run` the exam.

After the stages, `grade` says per check how many of them it has a pass
or fail for, of those the check applies to:

```
  completes    graded 24 of 24
  cites-docs   graded 24 of 24   8 new
  acceptance   graded 16 of 24   8 cannot be regraded from what was kept
  tone         graded 0 of 24   24 need a judge
```

`new` counts the stages the check had no pass or fail for before this
grade: a check just added reads all new. `cannot be regraded from what
was kept` is a script Check through Harbor that could not be graded
again, above.

## Trying a Check

A Check is easy to add after the Tries exist, and getting one right
takes a few goes: it fires beside the behaviour you meant, or not on
it. `auspex grade` is the wrong tool for that, since every wording you
try becomes a standard with a grade on every Try.

```bash
auspex check <exam> <check>             # every current and practice try
auspex check <exam> <check> --linked    # only the tries the check's why links to
auspex check <exam> <check> --try <id>  # only that try (repeatable); --configuration, --label and --scenario narrow too
```

The Check is the one in `exam.json` as it is on disk, new or edited,
committed or not. Nothing is graded: no `checks.json`, no grade, no
standard. When you like what it says, `auspex grade` makes it so.

```
check 'resent-a-refused-call' (observation; built in) asked of 72 stages in 12 tries; nothing is graded and no standard is made
  where its why points:
    restructure/3/book-shipment  fail  3 calls matched  /tern-docs/try/20261128-2029-qeh0/book-shipment#s41
  elsewhere, not a pass or not as on file:
    as-shipped/2/quote  fail (was pass)  1 call matched  /tern-docs/try/20261128-1907-k3ah/quote#s12
  70 pass, 2 fail; 1 not as the last grade has it
```

The Attempts its `why` links to come first: that is where you saw the
behaviour, so that is where it must fire. Then every Attempt that did
not pass, or that the last grade answered otherwise, each with the
address of the step the Check found. A pass that was a pass is counted
and not listed.

What it costs depends on what the Check reads
(`docs/configuration.md`, "What a Check reads"):

- A built-in, or a script that says `"reads": "record"`: nothing, and
  seconds.
- A model Check: what its judge will be asked is said before any is.
  The answers are kept in the Attempt's `verdicts/` as ever, so the
  `grade` that follows pays for none of them again. Try a wording on
  `--linked` before the whole Bank.
- A script that needs the workspace: run for a bare Try, and never for
  a Try through Harbor, where only Harbor's verifier can answer. `check`
  says how many Tries `grade` would grade again there and shows the
  verdicts on file.

`--json` answers as `check/1`: `kind` (`built_in`, `model`,
`script_record`, `script_world`), `role`, `verdicts` (a count by
verdict), `differ`, `not_run`, `regrade`, `notes`, and `attempts`, each
with `try`, `configuration`, `scenario` (where the Exam has several), `stage`, `try_number`,
`practice`, `linked`, `verdict` (null where not run), `reason`,
`on_file` and `address`. Exit 0 with an answer; 1 when there is none to
give (no such Check, no such Try, nothing to ask it of).

## Reading the Tries

`auspex tries <exam>` lists every Try in the Exam's Bank, one line
each: the ones a report counts and the ones it never reads. It is
where a reader starts, before opening any transcript.

```
$ auspex tries cli-for-agents
cli-for-agents: 6 tries: 3 counted, 3 lost
20261206-2230-46tk  local  lost     clear-for-scripts: running
20261206-2334-31oj  local  counted  held 4 of 4; 35 turns; 34 calls (edit 7, plan 7, read 10, shell 10); 350k in, 5.6k out; 183s
20261206-2334-98bg  local  counted  held 3 of 4; 28 turns; 27 calls (edit 7, plan 7, read 11, shell 2); 216k in, 3.8k out; 156s; not passed: clear-for-scripts/acceptance
```

A line has the Try's id, its Configuration (and Scenario), and what
became of it:

| state | means |
|---|---|
| `counted` | current, graded, and in the report's numbers |
| `not counted` | current and graded, but an integrity Check failed or a correctness Check errored; the line says which |
| `not graded` | current, with a Stage not graded under the Checks as they are now: `auspex grade` |
| `stale` | a part of what it met has moved; the line says which |
| `lost` | a Stage did not run; the line says which and why. A Practice Try that was lost reads `lost (practice)` |
| `practice` | made by `run --practice` |

Then, where the Try has them: the correctness Checks it held, as the
report counts them; its turns; its tool calls, by kind; its tokens in
and out; its cost; the seconds its Stages took; and each Check with a
role that did not pass, as `<stage>/<check>`, with the verdict when it
is not a plain fail. The counts are over the Stages that completed, so
a lost Try shows what it did before it was lost.

The viewer lists the lost Tries at `/<exam>/lost`, each with the
Stage it was lost at and the run's reason, and opening as far as it
left a record; the Exam's page links there.

`--configuration`, `--label` and `--scenario` narrow it as they do
elsewhere. `--json` answers as `tries/1`: the same Tries, each with
`state`, `practice`, `why`, the counts, `checks` (every Check that did
not pass and every observation with its answer and reason, as
`compare` gives them on a Try), `path` (the Try's directory) and
`address` (its page in the viewer; a lost or Stale Try has none). It
exits 0, or 1 when the Exam does not load or has no Try.

### One Try

`auspex read <exam> <try>` prints each Stage of a Try as a page, and
`<try>/<stage>` prints one. A Try is named by its id or by the end of
it (`9dg3`), when that names one. Any Try in the Bank can be read:
counted, Practice, Stale, or lost, as far as it left a record.

A page has, in order:

1. the Try's line from `auspex tries`, then the Stage's own counts and
   the directory its files are in;
2. **Steps**: each step by its id, with what was said, each call and
   its result;
3. **Wrote**: the files of the Stage's diff with the lines each
   gained and lost, a small new file whole;
4. **Checks not passed**: each with its role, its reason and the steps
   or files its evidence points at; observations answered no come last;
5. **Answer**: the agent's last message, whole.

Long text is cut so that a page can be read in one go, and **every cut
says how much it leaves out**:

| what | shown as |
|---|---|
| a message | its first 600 characters, then `…[+1,204 characters: --step 3]` |
| a result | its first 8 and last 4 lines, with `…[61 lines cut: --step 7]…` between |
| a result the agent marked an error | its first 28 and last 12 lines |
| a file or skill read of more than 12 lines | its first 2 lines |
| a heredoc in a shell command | `<<heredoc EOF: 147 lines, 7,708 bytes>>`, the commands around it kept |
| a file written by a tool | its path, lines and bytes |
| a directory of many written files | one line with the count |

`--step N` prints one step whole: `auspex read <exam> <try>/<stage>
--step 7`. `--only steps|wrote|checks|answer` prints one part, and with
no Try named it prints that part of every Try, so `auspex read <exam>
--only answer` is every answer, one after another.

Two things an agent does to its own record are undone as it is read,
and the files in the Bank stay as they were made: Claude Code's result,
which repeats its output under `[stdout]`, is said once; Qwen Code's
`tool_call` wrapper is the tool inside it.

`--json` answers as `read/1`: the same Stages with every step, call and
result whole, for a script. Before saying that a Try never did or said
something, search the whole record, not a page. It exits 0, or 1 when
the Exam, the Try, the Stage or the step is not there.

### One question of every Try

`auspex grep <exam> '<regex>'` holds a regular expression to every
line of the record of the Tries and prints each line that matches,
with the Try, the Stage and the step it is in. It reads the record
whole, never a page of it, so it is how to say that no Try did
something. Nothing is graded and `exam.json` is not edited.

```
$ auspex grep cli-for-agents 'isTTY' --in wrote
20261206-2334-3bie  local  clear-for-scripts  wrote src/cli.ts: if (!process.stdin.isTTY || !process.stderr.isTTY || !process.stdout.isTTY) {
20261206-2334-31oj  local  clear-for-scripts  wrote src/cli.ts: return process.stdin.isTTY && process.stdout.isTTY && process.stderr.isTTY;
20261206-2334-31oj  local  clear-for-scripts  wrote src/confirm.ts: if (!process.stdin.isTTY || !process.stdout.isTTY || !process.stderr.isTTY) {
3 lines matched /isTTY/ in 2 of 3 tries searched (wrote)
  local: 2 of 3; none in 20261206-2334-98bg
```

After the hits it says in how many Tries of each Configuration there
was one, and names the Tries with none: those are half of the answer.
A Configuration whose Tries are in more than one state says each
(`counted 4 of 4, practice 1 of 1`), since a Practice Try and a
counted one are different evidence. A Try with no trajectory is listed
as not searched: nothing is known of it.

| flag | narrows to |
|---|---|
| `--in <places>` | where to look, with commas between: `command` (every string among a call's arguments), `result`, `said` (what the agent said, its answer included), `answer` (its last message alone), `wrote` (the lines its diff added). Without it: `command`, `result`, `said` and `wrote` |
| `--kind <kind>` | calls of one kind (`shell`, `read`, `edit`, `mcp`, ...), whichever agent made them; alone, it looks in their commands and results |
| `--try <id>` | the Tries named, by id or the end of one (repeatable) |
| `--configuration`, `--label`, `--scenario` | as elsewhere |

Without `--try` it searches the current Tries, the Practice Tries and
the lost ones. A Stale Try is searched when it is named. The
expression is held to one line at a time, is case-sensitive (`(?i)`
at its start changes that), and a long line is printed as the part
around the match. `--json` answers as `grep/1`: `searched`, every Try
with its state and its count of hits, and `hits`. It exits 0 whether
or not anything matched, and 1 when the Exam does not load, a named
Try is not there or the expression is not one.

A question worth asking of every Try from now on belongs in
`exam.json` as a Check (`tool_args` with a `pattern`), tried first
with `auspex check`.

## Practice before measuring

A Try can be made as Practice: `auspex run <exam> --practice` makes one
Practice Try of each Configuration asked for (`--configuration`,
`--label`, or every one the Exam names), to be read. Nothing stops it:
not uncommitted files, not a part that moved. Whatever the Bank holds,
it makes one of each.

```
$ auspex run cli-for-agents --practice --configuration local
cli-for-agents: practice, one try of local, to be read and never counted
```

A Practice Try is graded like any Try, so its verdicts are there to
read. It is never counted: it
fills no Try the Exam wants, is never Stale, and no report, comparison,
coverage or Prediction reads it. `list` names the Practice Tries with
their ids, the report says how many there are (`stats.json`
`practice`), and the viewer lists them at `/<exam>/practice`, each
opening its Stages. A Practice Try is numbered among its
Configuration's Tries, so a number still names one Try, and its log
entry says it is one (`practice: true`). `publish` leaves Practice
Tries out; `publish --practice` takes them, marked by their log
entries, except one made from uncommitted files, which is left out as
any such Try is.

Practise while writing an Exam, to see what the agent makes of a Stage
and whether the Checks read it as you meant. Measure, with a plain
`run`, once the Exam is committed and what you want to know is a
number. (Until 2026-12-06 this was `--look`, and a Practice Try was
called a look; a log entry marked `look: true` is still read as one.)

## Committed, or said not to be

A try can be made again as it was only if what it met can be had again.
So before it makes anything, `run` commits the exam's directory, each of
its fixtures' and the runner it names, as they are on disk, under a ref
of its own: `refs/auspex/<exam>/<log id>`, whose parent is `HEAD`. It
uses an index file of its own, so your branch, your staged changes and
your working tree are left as they were. The log entry records it
(`snapshot`: `ref`, `commit`, `tree`):

```
$ auspex run cli-for-agents
not committed to git: exams/cli-for-agents/exam.json. These tries will be said to be made from uncommitted files, and `publish` leaves them out
run 20261205-1412-cli-for-agents-x7q2: 4 tries to make; what they meet is at refs/auspex/cli-for-agents/20261205-1412-cli-for-agents-x7q2
```

`git show refs/auspex/<exam>/<log id>:exams/<exam>/exam.json` is the
file as that run read it. A ref is never pushed and never removed by
Auspex; `git for-each-ref refs/auspex/` lists them.

- **What is taken.** Every file of those directories, an ignored one too,
  since a hook or the checkout can read it, and nothing that was deleted.
  Not the caches a tool leaves (`__pycache__` and the like) or a
  fixture's `source.exclude` directories.
- **Outside a repository** there is no snapshot and nothing is said of it.
- **When git cannot make it** (a stale lock, a full disk, a ref it
  cannot write), what happens depends on whether anything would be
  lost. With files of the Exam not committed, the snapshot would be the
  only copy of what the Tries meet, and nothing can make it afterwards:
  `run` stops before anything is made (exit 1) and says what git said.
  Fix that, or commit the files, and run again. With everything
  committed, git already has the files: `run` warns and goes on. A
  Practice Try is never stopped.
- **Still marked.** A try made while some of those files were not
  committed is counted like any other. The log entry lists the files
  (`uncommitted`), and `list`, the report and every comparison that reads
  those tries say so: "Try 3 of terse was made from uncommitted files
  (exams/x/exam.json): it is counted, and what it met is kept at
  refs/auspex/x/20261205-1412-x-x7q2." `publish` leaves them out, since
  whoever reads the folder could not have the snapshot. What is not asked
  for: the machine's own files (`exams/auspex.json` is outside the exam's
  directory), the files Auspex writes beside an exam (`built.json`,
  `retired.json`, `kept.json`, `predictions/`), `source.exclude` and tool caches.

A commit that is never pushed can be had again on this machine only.
Auspex does not look at that.

## What is compared

An Exam names one Configuration as its `baseline` (`exam.json`): the
current standard, however its author defines that, and the one to beat.
What a Configuration is compared with is the baseline, or the second
name you give `compare`. The baseline says nothing about what ships,
which Auspex cannot know; whoever wants a mark for that makes a label
and carries it.

The report compares every other Configuration with the baseline: try
against try, on the correctness checks each try held and on what it
cost, by the Mann–Whitney test with an exact p. **Plan for at least 4
tries of each configuration**, or 3 against 5: fewer can show a
difference and never confirm one, and `run` says so. One try is fine as
a shakedown, for setup problems and plain failures.

In an Exam with Scenarios the comparison is made in each, each is
shown, and they are also read as one, a try ranked only against tries
made in its own Scenario, whichever way each points. Beside each reading
is how many Scenarios point each way (`pointing`). Opposite differences
cancel when read as one; where one Scenario is confirmed better on
correctness Checks held and another confirmed worse, the verdict is
`reverses`.

In an Exam that names no baseline nothing is compared until you ask:
`auspex compare <exam> <one> <other>`. What a Configuration was made
`from` is how it is written, and is never what it is compared with.

## Asking a question

`compare`, `coverage` and `list --json` answer as JSON, for an agent
that is answering a person.

- **`auspex compare <exam> <one> [<other>]`** (`"schema": "answer/6"`):
  one Configuration against another, the other defaulting to the
  Exam's baseline. It says what was found, in which Scenarios,
  what was not run, when the tries were made, what so few tries could
  have shown, and any caution that goes with the answer: each of
  `cautions` has a `kind`, a short `fact` (what the viewer shows in its
  header), its whole `sentence`, and the `address` of what it is about
  where there is one; cautions of one kind are one entry. Each try
  behind a number is listed on its side of a cell with its address,
  what it held (`held`, and `quality_held` of `quality_asked` where
  the exam has quality checks) and `checks`: every check there that
  did not pass, whatever its role, and every observation with its
  answer, each with its stage and the verdict's reason. So an agent
  gets from a check to the tries it failed in, and to the try that
  failed differently from the rest, without opening a file. Each measure
  in a cell carries its pairings (`higher`, `lower`, `tied`: every try
  of the one set beside every try of the other) and one word read from
  them, its `assessment`: `better` or `worse` when confirmed;
  `leans_better` or `leans_worse` when not confirmed and one side is
  ahead by at least half of all pairings (12 to 4 of 16, or 8 to 0 with
  8 tied); for anything nearer to even, `too_few` when these tries
  could have confirmed no difference however they fell, with
  `too_few_because` saying why (`tries`: so few that no outcome could be
  confirmed, and more tries are the answer; `alike`: enough tries that
  tied too often, and a check that tells them apart is), and `unclear`
  when they could have. A lean describes the tries on file and is no
  finding. A measure's `direction` is `no_difference` when the pairings
  balance exactly: none was seen, which is not a finding that the two
  are the same. A comparison makes a fixed four tests, each at 0.05:
  correctness checks held, quality checks held (where any is asked),
  tool calls and tokens. Time is not compared. Among several scenarios
  they are the reading across them (`read_as_one`), and a cell's
  measures only describe: which way, and the pairings, with no `p`,
  `confirmed` or `assessment`. A comparison held to one scenario is
  that scenario's test. `confirmed_differences` counts the four that
  are confirmed, of those made. `verdict` reads correctness checks held
  and nothing else; `findings` is each of the other three confirmed,
  and the sentence ends with them. `passed` counts the tries that
  passed on each side, in a cell and read as one, with in how many
  scenarios more, fewer or as many passed; a measure read as one gives
  each scenario's typical try on each side (`medians`, `other_medians`).
  A check is never tested: `by_check`, in a cell and at the top over
  the scenarios compared where both sides were asked it, is how often
  it passed of the times asked on each side, with `direction`
  `more_often`, `less_often` or `as_often`, which says only which share
  is larger, and at the top `scenarios`, in how many it went each way;
  sorted by the gap, the widest first. A claim about one check is a
  prediction. Every number of a comparison counts only the checks both
  sides are asked; a check a `when` asks of one side alone is in a
  caution of kind `one_side`, never counted. `by_stage` is each stage's tallies, untested.
  `differs` is
  what the two say differently, read from their definitions ("model:
  claude-sonnet-5-5 against qwen3-coder-next", "DOCS: values/docs/restructure
  against not set");
  a cell's `start_differs` is where the workspaces their tries began
  from differed, which was measured. Each cell names its `scenario` and
  the `stages` a try goes through there; both sides are always asked the
  same ones.
- **`auspex compare <exam> --label change=terse`**: each Configuration
  carrying the label against the baseline, as a list of
  answers. The label only selects. There is no number across the
  answers: "did it help on all three agents" is three answers, read
  together by whoever asked.
- **`auspex coverage <exam>`** (`answer/6`): every Configuration in
  every Scenario with the tries it has, what it was made `from`, its
  labels, and what `build` measured it to change. The list knows only
  what exists: "did we try it on Qwen" is a filter on labels, and a
  Configuration nobody wrote is not a gap it can show.
- **`auspex list <exam> --json`** (`list/2`): the Exam's `baseline`, its Scenarios and
  Configurations as declared, each with `says`, what it says in words,
  which is derived from its definition and never typed.

None of them recommends anything. The skill for an agent that uses them
is [`skills/auspex-answers/`](../skills/auspex-answers/SKILL.md).

A comparison that would read a try not yet graded under the checks as
they are now is refused, so both sides are always under one standard.

## The Analysis

An Exam's pages say what was measured. An **Analysis** says what its
writer made of it: one Markdown file beside the Exam,
`exams/<exam>/analysis.md`, written by your agent in a session, with you
or without. The viewer shows it in a section of the Exam's page, under a
byline, as its writer's account and none of Auspex's. Auspex writes none of it and calls no model for it.
`skills/auspex-analysis/` is the guide for the agent that writes one.

It is plain Markdown (CommonMark with tables; raw HTML is shown as
text). Everything before the first heading is the lead: at most 60
words, refused over that. The whole draws a warning over 500.

A citation is a link whose target is a viewer address, as `compare` and
`coverage` give them:

| target | cites |
|---|---|
| `/<exam>/compare?configuration=<a>&against=<b>[&scenario=<id>]` | a comparison (leave `as_of` off) |
| `/<exam>/configuration/<name>` | a Configuration |
| `/<exam>/try/<id>` | a Try |
| `/<exam>/try/<id>/<stage>` | a Stage of a Try |
| `/<exam>/try/<id>/<stage>#s<step_id>` | a step of its transcript |
| `/<exam>#prediction-<name>` | a Prediction |

A link to a step whose text is in quotation marks is a quote, and is
held to that step by the judge's rule: the step's own words, whitespace
aside, with `...` where something is left out. A link to anywhere else
(a URL, a file) is allowed and not checked.

```bash
auspex analysis <exam>
auspex analysis <exam> --stamp --by "Claude Code, claude-fable-5-2" --with "<name>"
```

The first checks and writes nothing: every address names something the
Exam and its Bank hold, every quote is in its step, a cited Try that is
Stale or Practice is said, and the lead is short enough. It exits 0 with
nothing to fix, 1 with a problem, and 2 when `--stamp` is given no
`--by`. `--json` answers as `analysis-check/1`.

`--stamp` does the same and, with nothing to fix, writes
`exams/<exam>/analysis.json` (`analysis/2`; a stamp written as
`analysis/1`, which pinned no Prediction, is still read): who wrote this edition
(`written_by`, and `with` for each person who changed what it says),
when, the hash of the Markdown that was checked, and for each cited
comparison its verdict and each measure's assessment at that moment,
and for each cited Prediction how each of its changes had come out
(`predictions`).
`--with` may be given more than once, carries over from the last stamp
when left off, and `--with ""` takes the names off. Nothing but
`--stamp` writes that file.

From the stamp, the page and `auspex list` say what has **moved**:

- a cited comparison whose verdict or a measure's assessment is no
  longer the one pinned ("tool calls: leaned worse when written,
  confirmed worse now"), beside the citation and at the top of the page;
- a cited Try that was current and no longer is;
- Tries made since of a Configuration it cites;
- the Markdown itself, when it is not the text that was checked.

The writer never declares any of this. A paragraph that cites nothing
never moves.

Both files are committed with the Exam and are in no hash: writing or
rewriting an Analysis stales no Try, outdates no verdict and is not
asked for by `run` as an uncommitted file. Neither is ever compiled
into a task, so an Analysis may say what is planted. `publish` carries
both, unedited like any evidence, says the byline it will show (it may
name a person), and counts the cited Tries it left out; `publish.refuse`
searches the Markdown like every other file.

## Publishing

`auspex publish <exam> --dir <directory>` writes the exam as a viewer reads
it: a directory in Auspex's own layout (`exams/`, `fixtures/`, `bank/`,
`log/`) holding the exam's definition and fixtures, the log entries of its
current tries, and of each stage the evidence (`manifest.json`, `status`,
`core.json`, the trajectory or transcript, `diff.patch`) and what is
derived from it (`grades/`). It is what a team viewer
serves ([team-viewer.md](team-viewer.md)). The directory may already hold
other published exams; one that already holds this exam is refused.

- **What is left out.** A try made from uncommitted files (`run
  --uncommitted`) is never published, since whoever reads the folder could
  not make it again. `publish` says so first, in capitals, with how many
  and which, and publishes the rest; the folder's numbers are then not
  this machine's. With nothing else to publish it stops.
- **Which tries.** Every current, whole try, graded or not: one not yet
  graded under the checks as they are now reads so there, and the output
  counts them. Stale and lost tries stay home.
- **This machine in the records.** In every `manifest.json` and
  `entry.json` the machine's name becomes `machine`, the home directory
  `~` and the root's path `<root>`. `exams/auspex.json` may declare more:

  ```json
  "publish": {
    "scrub": { "gateway.internal:8080": "gateway" },
    "refuse": ["gateway.internal", "a-customer-name"]
  }
  ```

  `scrub` is replaced in those two files; `refuse` is text that must be in
  nothing published.
- **What refuses.** Anything shaped like an API key, in any file, or a
  `refuse` text. A key's shape is `sk-ant-` and 8 or more of `A-Z a-z 0-9
  _ -`, `sk-` and 32 or more, or `AIza` and 30 or more. Nothing is
  written, and each file is named with what was found in it: each string
  cut to its first ten characters, its length and the lines it is on, so
  you can search for it without the key being printed. A key-shaped
  string that a file of the exam or a fixture carries, where git holds
  that file unchanged, is let through wherever it is, in that file or
  quoted in a try's evidence, since it is as public as the repository
  already (a planted fake, or a placeholder in an `env.example` that an
  agent read).
- **What is only said.** Evidence is never edited, so a trajectory may
  still hold the machine's name or a path under home. Those files are
  listed first in the output, for you to read before the directory goes
  anywhere.
- **Read back.** Before anything lands, the copy is loaded as a bank; if
  any try would not read as current from it, nothing is written and the
  reason is given.

Exit 0 when published; 1 when refused, when there is nothing to publish,
or when the directory already holds the exam. `--json` answers as
`publish/1`: `did` (`published` or `refused`), `dir`, `tries`,
`not_graded`, `log_entries`, `fixtures`, `files`, `names` (the files that
still name this machine), `refused` (each `file` and `why`) and `left_out`
(the current tries made from uncommitted files, never published). `--to
<viewer>`, which sends the same thing to a running viewer, is not built.

## Retiring a configuration

An exam's configurations are what a reader looks at first. One nobody
is looking at any more can be retired, with the reason:

```
$ auspex retire tern-docs restructure --reason "we kept the docs as shipped"
exams/tern-docs/retired.json: restructure is retired. Its tries, predictions and comparisons stay; `run` makes no new tries of it. `auspex retire tern-docs restructure --bring-back` undoes this
```

```json
{
  "schema": "retired/1",
  "configurations": {
    "restructure": { "reason": "we kept the docs as shipped", "since": "2026-11-27" }
  }
}
```

Commit the file with the exam. Retiring deletes nothing: the tries stay in
the bank, the predictions keep their outcomes, and `compare` still answers
about the configuration. What changes is that `auspex run` makes no new
tries of it (and refuses one asked for with `--configuration`), `list` and the report mark it, and the viewer lists it under
"retired" with its reason, out of the main lists.

One thing is refused: retiring the Exam's baseline. Every other
Configuration is compared with it, so retiring it means their new tries
are compared with its old ones. Name another Configuration as
`baseline` in `exam.json` first. (`--anyway` passed an earlier refusal,
for a Configuration another was made `from`; it does nothing now.) A prediction never stops a
retirement: it reads the tries its configurations have, retired or not.
`--bring-back` removes the mark, and the next `run` makes whatever tries
it lacks.

With `--json`, each form answers in JSON in place of the sentence: what it
did (`listed`, `retired`, `reason_replaced` or `brought_back`), the mark
that was there before as `was` (when there was one), and every
configuration retired now, `named` saying whether `exam.json` still names
it.

```
$ auspex retire tern-docs restructure --reason "we kept the docs as shipped" --json
{
  "schema": "retire/1",
  "exam": "tern-docs",
  "file": "exams/tern-docs/retired.json",
  "did": "retired",
  "configuration": "restructure",
  "retired": {
    "restructure": { "reason": "we kept the docs as shipped", "since": "2026-11-27", "named": true }
  }
}
```

It exits 0 when it did what was asked, and 1 with the reason on stderr and
nothing changed when it is refused.

## The report

`auspex report <exam>` writes `reports/<exam>/explore/`. A report there
from before is moved into a directory of its own beside it, named by when
it was built (`reports/<exam>/explore/20261115-183450/`), so a report is
never overwritten.

- `stats.json` (`"schema": "configurations/7"`): the scenarios, the
  stages, the `baseline`, each configuration in each scenario with what
  it was made `from`, its labels, what it says and its tries, each
  configuration against the baseline with its `confirmed_differences` and `findings`,
  `totals` (each configuration by name over every scenario: counted
  tries, how many passed, stale tries), `stale_tries` (every stale try
  in the bank), the tries that were lost, how each
  prediction came out, the judges whose verdicts the tries hold, and
  `built_from`: when it was built, the runs that made its tries, how
  many current stages it read and how many stale ones it left out, each
  with why, and any narrowing asked for.
- `results.jsonl`: a row per stage of every try read.
- `summary.md`: the same as plain markdown, for a person or an agent.

When one configuration's tries came from runs made under different
conditions (Auspex's, nb's or Harbor's version, the runner, the
engine), `report` says so.

Each try gives the correctness checks it held, of all that
apply in its configuration (a stage a chained try did not reach holds
nothing), and what it cost: tool calls and tokens read (how long it
took is on the try, and is not compared). Where the
exam lists checks under `grading.quality`, a try gives one more number: the quality checks it held, of
those asked and answered (`quality_held`, `quality_asked`). It is
compared like the first, more being better, and makes no verdict:
correctness says whether the work was right, quality what you prefer
beyond that, and the two are never joined into one score. Where every
try on both sides held every correctness check, a comparison's sentence
says so and reads quality in its place. A configuration with no counted try is
not run, never "no change". A try with a stage that failed an integrity
check is listed and not counted. The method is named in the report's
last paragraph. No model writes any part of it; a judge's role ends at a
label and a quote. To read tries, transcripts and comparisons on a page,
start the viewer (`auspex-view <root>`, which prints the address to open).

In those files, and in a try's `manifest.json` and a run's `entry.json`,
a configuration's name is the field `configuration` (with `scenario`
beside it in an Exam that has several) and a stage is `stage`; in a
manifest `place` is where the stage comes in its try. Tries written before 2026-11-28, which
said `variant` and `task`, are not read: `list` counts them and the
viewer lists them as earlier attempts.
