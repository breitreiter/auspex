# The viewer — developer notes

A light viewer for agent trajectories (ATIF): what an agent did on a
stage, where it stumbled, and how one configuration's tries went. It is
part of auspex, the runner, grader and reporter of evals, which keeps
checks, the report and the problem → change → rerun loop. The viewer
reads what auspex wrote.

**On the names.** Until 2026-11-28 this viewer alone was called auspex
and the rest was proctor; it was split off from proctor on 2026-11-11
and moved back in on 2026-11-24. The whole is auspex now, and this is
the viewer (`auspex-view`). The notes under `project/view/` were written
before that: there "auspex" is this viewer and "proctor" is the rest.

**The line (2026-11-14):** the viewer renders, auspex codes. Anything that
needs a model, analytic or generative, and so an API key or serious local
compute, belongs in auspex, along with the deterministic tools that feed
it (event table, normalisers, operators). The viewer makes no model calls.

**The viewer lives in auspex's repository since 2026-11-24**, as `View/`
(stage 1 of auspex's `project/plans/rename-to-auspex.md`): its own
project in the same solution, its own namespace and binary, started on
auspex's root as before. Its design notes are `project/view/` at the
repository's root, and every `project/…` path below means that
directory. Two things did not come along and are still in the old
checkout (`/srv/aiwork/auspex`): `project/trials/`, the throwaway
scripts and their outputs, which quote transcripts; and `datasets/`.

**It may call auspex's code for what only auspex may work out**
(`Measured.cs`): an Exam's Configurations, where it has
Tries, one Configuration against another. The rule is unchanged, the viewer
renders and auspex codes: the viewer computes no rate, no test and no
count of its own, and makes no model call. A hosted viewer has no model
key, so anything a model does is done on a person's own machine by the
agent they work with, and reaches a page only as a link to it.

The viewer's first pass exists (2026-11-15).

## The program

.NET 10, one project at the root, pages rendered on the server, no
JavaScript build. **It reads auspex's bank** (since 2026-11-23, build
step 1 of `project/build-plan.md`): give it auspex's root, the directory
holding `bank/` and `exams/`.

- `Program.cs`: `auspex-view <root> [--port N] [--public | --sign-in]`, or
  `auspex-view <root> --export <dir> <exam>`, which serves nothing.
  Prints the URL to open, which carries that start's token.
- `Server.cs`: three modes. By default loopback only, a token cookie on
  every route. `--public` listens on every address with no token, every
  exam in the root public, rendered pages kept. `--sign-in`
  (`project/plans/viewer-sign-in.md`) listens on every address: the exams
  in the root's `public.json` are open, and every other first segment of
  an address, a real exam or not, sends an anonymous visitor to
  `/sign-in?returnUrl=…` (`May` in `Server.Start` is the one decision, per exam);
  Google through ASP.NET's handler, the cookie keeping the email alone,
  forwarded headers trusted from any proxy; only a public exam's pages are
  kept. Every asset is embedded in the assembly and served by one
  handler. No development mode (`project/workbench.md`, "Packaging").
  `?format=json` (`project/plans/share-link.md`) answers Auspex's own JSON
  through the same gate: an exam's `configurations/7` (`Measured.Stats`),
  a comparison's and coverage's `answer/6`, serialized with the CLI's
  `Verbs.AnswerJson`; a refusal is Auspex's words as text (422); a page with
  no schema yet (a configuration, a try, a stage) says where the exam's is
  (404). Run locally, a request carrying the start's token and
  `?format=json` is answered in place, with no cookie, for an agent on the
  machine. `Page` puts each exam page's Share button right: removed under
  `--sign-in` for a private exam, whose link needs a key not built yet
  (step 3), and given the token when run locally.
- `Export.cs`: `auspex-view <root> --export <dir> <exam>`
  (`project/plans/static-export.md`): one exam's pages as a folder of
  files, for a server of static files. It starts the server open on
  loopback (`Server.Start`'s `local`), fetches every page reachable from
  the exam's page plus a comparison of every ordered pair of
  configurations the exam page lets a person tick, and writes what came
  back: an address is a directory with `index.html` (`FileOf`), a query
  string one more directory named from its parameters, a redirect is
  followed, and every link is rewritten relative. Only this file knows
  about files, with two hooks in `page.js`: the Share button's
  `data-file` (its `data-url` is then a file's address) and the Compare
  button's `data-pairs` (pair to file). A link out of the exam other than
  to `/` stops the export, and so does one that is not answered, except a
  link to a Try the root does not hold (`publish` leaves some out): its
  words stay as text and `Exported.Absent` names it. `one.css` names its fonts relatively for the
  same reason.
- `SignIn.cs`: the sign-in mode's settings from the environment
  (`AUSPEX_VIEW_GOOGLE_CLIENT_ID`, `AUSPEX_VIEW_GOOGLE_CLIENT_SECRET`,
  `AUSPEX_VIEW_DOMAIN`, one bare domain) and the one rule that admits an
  account: its email verified and its `hd` claim the domain (`Admits`,
  `Keep`). Never the email's spelling.
- `SignInPage.cs`: `/sign-in` under `--sign-in`: closed beta, the Google
  button (its G inline, so the page fetches nothing), the reason a sign-in
  failed (`error=google`, `error=not-listed` with the email), or who is
  signed in. Under `--public` `/sign-in` redirects to `/`.
- `PublicExams.cs`: the root's `public.json` (`public/1`), read only under
  `--sign-in`; no file means no exam is public, and one naming an exam the
  root lacks stops the start.
- `hosting/`: `Containerfile` (the mode is the container's arguments,
  `--public` by default), `deploy.sh` (publish the viewer, make the root with
  `auspex publish <exam> --dir` for each exam, which scrubs and refuses by
  `exams/auspex.json`'s `publish` block, write `public.json` from
  `--public <exam>`, build,
  run it here and read every exam's page, and with `--push` put it live).
  The user's guide is `docs/team-viewer.md`.
- `Bank.cs`: reads what auspex wrote, and nothing more: the exams in
  `bank/`, the files of each stage of a try
  (`bank/<exam>/<try id>/stages/<i>-<id>/`: `manifest.json`, `status`,
  `trajectory.atif.jsonl` or else `trajectory.json`, `core.json`, and the grade under
  the checks as they are now, `grades/<standard>.json`, whose path is
  `Standard.FileOf`; `checks.json` only for an attempt of the earlier shape), and
  from `exams/<exam>/` the description. It also reads what was made
  before stages and configurations, by the earlier layout
  (`bank/<exam>/<filed>/<task>/<n>/` and `bank/<exam>/<filed>/<n>/stages/…`),
  kept apart as `Exam.Earlier`: auspex reads none of it, so nothing of
  it is counted. `Exam.Readable` says whether `exam.json` is of the form
  Auspex reads (`configurations`, and no `axes`). Auspex's file names live here only.
- `Pages.cs`: what a bank holds as plain links, nothing counted
  (`Pages.Held`): at `/<exam>/earlier`, the attempts made before the
  exam was stages and configurations, which `ExamPage.EarlierLink` points at, and
  at `/<exam>` an exam auspex cannot load; the shared page helpers. `Open` is the one page head:
  every page is in the designed style (since 2026-11-27) and none loads
  a script.
- `ExamPage.cs`: the page of an Exam, `/<exam>`, as agreed on the
  layout canvas (2026-12-08 and 09; the record is
  `project/plans/whole-configurations-build-7.md`). The top names the
  Exam's baseline, a link. Sections are
  vocabulary words: Scenarios (each with its one line; left out of an
  Exam with one); Configurations; Predictions (the outcome and its
  numbers in one column, then what each side has and whether that is
  enough); Stages under the Scenario they are asked in; Checks grouped
  under what each role decides, with no badge for the role. The
  Configurations table (since 2026-12-13, `project/plans/reading-across-scenarios.md`)
  is over every Scenario by default where there are several, the
  picker's first choice (`ExamPage.AcrossRow`): a row a Configuration,
  its Tries that passed of its Tries, then for Checks held, tool calls
  and tokens the one reading across the Scenarios in the short word
  with how they point under it. One Scenario at a time stays as the
  detail (`?scenario=`), the baseline's row first: a row is two lines,
  the name with a strip for each measure, centred on the baseline's
  median; then its Tries made against those wanted, and under each strip the word and the row's own median. There
  a word is one Scenario's among several and only describes (higher,
  lower, more, fewer; rule 2), unless the Exam has one Scenario. No
  time column. It reads `Measured.Stats` and, per row that is not the
  baseline (`ExamPage.AgainstOf`), `Measured.Compare`.
- **The bar over the table** (`#bar`, `page.js`): a search by name, the
  Scenario as a dropdown whose items are addresses (`?scenario=<id>`),
  one dropdown per label key (values of one key alternatives, keys
  narrowing each other, as `--label` does; kept in the address as
  `#labels=k%3Dv,…`, which the Scenario items carry), the count shown
  and selected, and Compare. Every row has a checkbox, disabled where
  there is no counted Try. Compare is never disabled: pressed with
  anything but two ticked it says to select two. The filter is in the
  script so that a static export has no page per combination.
- **An assessment is a word with a tooltip** (`ExamPage.Assessed`,
  `ComparePage.Said`, `Pages.Tipped`): `Measure.Assessment` as Auspex gave
  it, coloured and marked (a ringed check, `ComparePage.Marker`, read
  aloud as "confirmed") only when confirmed, with the pairings it rests
  on in Web Awesome's tooltip. A cost says more or fewer, Checks held
  better or worse; the Exam's page says the short word, a comparison
  "than" after a confirmed one. `too_few` is "too few tries" or "too
  alike to tell" by `TooFewBecause`. A measure with no assessment
  (`Measure.Among`) is a plain direction. No page shows a percentage
  change. The viewer works out neither the word nor the tally.
- `ConfigurationPage.cs`: one Configuration, in every Scenario,
  `/<exam>/configuration/<name>` (`?scenario=<id>` and `<name>@<scenario>`
  open the same page), as agreed on the canvas (2026-12-09): a report on
  how this one did, and no comparison. The top says what it is (its
  author's sentence, who does the work, what it sets and lays, its
  labels as plain words, its Tries and how many passed, from the
  report's `totals`). Then Results, a row a Scenario (the typical Try,
  then the lowest and highest); Stages (what went wrong, once for each
  reason, with the Checks that failed for it); the Predictions that
  name it on either side; Checks under their roles, a column a Scenario,
  as counts; every Try under its
  Scenario, with squares for the Stages only where a Scenario has
  several. It reads `Measured.Report`.
- `ComparePage.cs`: one Configuration against another,
  `/<exam>/compare?configuration=<name>[&against=<name>][&scenario=<id>][&as_of=…][&checks=<id>]`,
  at the address `auspex compare` writes, as agreed on the canvas
  "Auspex: reading across Scenarios" (2026-12-13). `configuration` is
  the left and what it is measured against the right (the baseline,
  when it is one of the two), so a row reads as a sentence. Three
  sections in the same five columns (`.c5`), so they line up: Results,
  the one reading there is (Tries that passed, then Checks held, quality
  Checks held where asked, tool calls, tokens; each side's typical Try,
  the word, how the Scenarios point); Scenarios, a row each with Tries
  passed on each side (a link to those Tries), one plain word for Checks
  held, then tool calls and tokens, no colour and no confirmed; Checks
  under their roles as counts with "more often", "less often" or "as
  often" between, over every Scenario with in how many each way, or the
  one `checks=` picks (a Scenario's name links there). No time. Facts
  at the top (`confirmed_differences` among them), and the answer's
  cautions among them (`ExamPage.CautionFacts`).
- **A caution is a fact in the header** (the user, 2026-12-13): on the
  Exam's page and a comparison's, each kind of caution is one fact, a
  term (`ExamPage.CautionTerm`) and Auspex's `fact`, a link to what it
  is about, with its sentence as the title; never a paragraph. A kind
  with no term (too few tries, other comparisons, differs in several
  things) is said elsewhere on the page or is not about these tries,
  and stays in the JSON. The standard's moves are on no page (the user,
  2026-12-15): every number reads the Checks as they are now, both sides
  alike, so a move leaves nothing mixed, and changing the Checks after
  Tries is how an Exam gets better. `list`, `grade` and `summary.md`
  still say them.
- `AnalysisPage.cs`: an Exam's Analysis, a section of the Exam's page
  (`#analysis`, the user, 2026-12-13; it had a page of its own at
  `/<exam>/analysis` until then, now 404; nothing when the Exam has
  none): beside the heading, that it is a summary of the findings
  in its writer's words, then the byline, what moved since the stamp
  (`Measured.AnalysisMoved`, Auspex's words), then the Markdown rendered
  with Auspex's own pipeline (raw HTML off). Each citation gets the
  class `cite` and a title by its kind, a quote `cite quote`, and where
  what it cites reads differently now, both readings after the link.
  The section
  computes nothing and adds no claim of its own. Not built: marking the
  quoted span on the Stage's page when opened from a quote.
- `AnswerPages.cs` (`AxesPages.cs` until slice 6): the comparison's
  entry (what Auspex refuses, said in its words) and `Q`, which builds
  an address with a query. Coverage has no page since 2026-12-09:
  `/<exam>/coverage` goes to the Exam's page, and still answers
  `?format=json`.
- `TryStagePage.cs`: one stage of a try, the fourth designed page
  (2026-11-27), at `/<exam>/try/<id>/<stage>`, and at the bank's path
  for an earlier attempt (`/<exam>/<filed>/<try>/<stage>`, or
  `/<exam>/<filed>/<task>/<n>` for one of a single task, which has no
  tabs). Stage tabs with auspex's right or wrong (from
  `Measured.Report`; an earlier attempt has none, and a stage that did
  not complete says its status), verdicts grouped
  by the role the grade records ("role not recorded" for a grade
  from before roles), each with why it is checked and its script when
  the file has them, evidence as pills that open the
  step (`:target` marks it, no script), each step a native `details`,
  and `?show=prompt|files`. It replaced the first pass's `StagePage.cs`
  and `stage.js`; search and selecting a check went with the script.
- **A mark beside a row is about its own Tries** (the user,
  2026-11-27; `ExamPage.Own`). A row is one Configuration in one Scenario,
  and the mark on the index, the exam page and the configuration page reads
  only the cell of Auspex's answer that is that Scenario, on correctness
  Checks held, as the comparison page does. The reading across Scenarios is
  on the comparison page's "every scenario". No verdict is a badge beside a
  name (the user, 2026-11-30), and nothing is Live, so there is no live mark.
- **A retired configuration** (`ConfigurationRow.Retired`, from auspex's
  `retired.json`) is left out of the exam page's Configurations rows and the
  index's list, and counted beneath them: on the exam page a `<details
  id="retired">` with each one's name, date, tries and reason, which the
  index's "N retired" links to. Its own page says it is retired and why.
- **How a page explains itself is `project/view/style-guide.md`**
  (the user, 2026-12-13; read it before writing any text on a page): a
  rare screen explains inline; a screen in the normal flow is designed
  not to need it, then hands the reader a tooltip or a link (how
  anything is counted is the docs', linked from the footer,
  `Pages.Close`, and from nowhere else); a section's note introduces
  its concept to someone who knows nothing of Auspex or evals and says
  why it matters to them, and never narrates the screen.
- `IndexPage.cs`: the exams, `/`, the fifth designed page (2026-11-27):
  a row an exam, most recently tried first, with its
  Configurations and the marks `ExamPage.Standing` gives them,
  its predictions and its tries; an exam auspex cannot load is a plain row. It
  lists exams that have a bank, as before.
- **Type is six roles and nothing else** (the canvas's board "6 · Type",
  agreed 2026-11-27): Title, Heading, Lead, Body, Small and Code, each
  one face, size and line height, as `--t-*` tokens at the top of
  `one.css`. Two weights, 400 and 600 (`.strong`); 700 is the two
  heading roles'. Mono (`.mono`, which is Code) is only for what could
  be typed or pasted, so tags, marks and pills are Small in Geist. No
  page and no rule sets a font size: a new piece of text takes a role's
  class (`.small`, `.mono`, `.name`, `.desc`, `.said`, …) or the body's.
  The Title's 26px on a narrow screen is the one exception.
- `assets/one.css` and `assets/fonts/`: the one stylesheet (dark
  ground, Geist, Space Grotesk heads, lime rules), copied from the
  canvas's `auspex.css`, and its three fonts, vendored (SIL OFL) so a
  page asks nothing of the network.
- A quote is found by Auspex's judge rule, in Auspex's `Grade/Quote.cs`
  (moved out of here on 2026-12-10, so the Analysis is checked by the
  same rule the page marks a span with).
- **The built pages are the design now** (the user, 2026-11-27): the
  canvas is left to age, so a change is made here and looked at here,
  and the boards are not kept in step. A script is added where it earns
  its place (`assets/page.js`: a link opens its step; search on a stage,
  on the component's input).
- **Any two configurations compared** (2026-11-27): on the exam page
  each configuration with counted tries has a `wa-checkbox`
  (`data-pick`), and `page.js` turns two ticks into the Compare
  button's label and address, `X vs Y` as the comparison's page is
  titled: X is the Exam's baseline when it is one of the two
  (`data-from` names it on the others), else the first ticked. The button goes to a page and submits nothing, which is
  what "read-only" means here: buttons and scripts are fine, writes
  are not.
- **Interactive parts are Web Awesome components** (the user,
  2026-11-27: a component library keeps the micro-interactions a
  hand-made part loses, and its theme forces type and colour to be
  named). `Pages.Open` links Web Awesome's stylesheet, then `one.css`,
  which sets the theme's tokens from ours (faces, sizes folded onto the
  six roles, weights, surfaces, text), so `size="small"` is Small,
  medium Body, large Lead. In use: `wa-details` for a transcript step
  and the fold-outs (`.quiet`), `wa-button` for step pills, `wa-tooltip`
  for what a tag means (`Pages.Tagged`), `wa-toast` for what Share put on
  the clipboard (`Pages.Open`'s `share`, `page.js`). `assets/page.js` opens the
  step a link points at. Stage tabs are links to other pages, so they
  are not a tab group. Tags and marks are `wa-badge` with our own
  kinds (`.tag-*` outlined, `.light-*` filled): each kind sets the four
  colour tokens the badge reads, and none uses the library's `variant`,
  so no colour borrows its meanings (the user, 2026-11-27: lime is not
  "brand", lilac is the integrity role and never "warning"). Web
  Awesome's base layer styles every native element (`details`, `pre`,
  `button`): where a page uses one, `one.css` says what it should be.
- `assets/webawesome/` and `assets/components.js`:
  Web Awesome 3.14.0 (MIT), vendored by
  `tools/vendor_webawesome.py` from the npm tarball's `dist-cdn/`: only
  the components in its `COMPONENTS` list, the chunks they import, and
  the stylesheet with its `@import`s. `VERSION` records the version and
  checksum. `assets/components.js` (written by the same script) is the
  one module a page loads; there is no autoloader. To use another
  component, add it to `COMPONENTS` and rerun. Never use `wa-icon`
  without `library=`: the default library fetches from Font Awesome's
  CDN. Dark mode is the `wa-dark` class, set from the system setting by
  an inline script in each page's head.
- `Measured.cs`: the one doorway to auspex's code (`Auspex.Exam.Load`,
  `Auspex.Answers.Compare` and `Coverage`, and `Stats`, an exam's
  report as `auspex report` computes it). What it gives is rendered
  as given; what auspex refuses is shown in auspex's words.
- The stage page takes `?check=<name>`, so a link can point at one verdict.
- `Auspex.View.Tests/`: starts the real server on a free port and crawls it.
  `AnswersBank` is an Auspex root with `Auspex.Tests/exams/axes-answers`
  (five Configurations in two Scenarios) whose Bank the Auspex built
  beside the tests made: `shipped`, `rewritten` and `long` in each
  Scenario; `AnswerPagesTests` holds each page against what
  `auspex compare` and `auspex coverage` answer.

```
dotnet build                                   # at the repository's root: auspex and the viewer
dotnet test View/Auspex.View.Tests --no-build       # AnswerPagesTests makes a bank with the auspex just built, so nb must be built too
AUSPEX_VIEW_TEST_PUBLISH=1 AUSPEX_VIEW_TEST_ROOT=<auspex root> dotnet test View/Auspex.View.Tests --no-build
dotnet View/bin/Debug/net10.0/auspex-view.dll <auspex root>
# no bank on hand: Auspex.Tests/exams/axes-answers/make.sh <empty dir> makes one, on Mock
```

Not built: the person's disposition on a point and the treatment record
(`project/loop.md`). The viewer writes nothing yet.

## Read first

**Start with `project/where-we-are.md`** (2026-11-21): the moving
pieces, what is decided and what waits on the user, while they get back
up to speed. It supersedes anything below that it contradicts.

The design work in progress, in order (journeys, then the inventory,
then pages, whose mocks are a design canvas,
https://claude.ai/artifact/XE4Baec27NiQMhLuXh5a6Q):

- `project/journeys.md`: where the person is when they open the viewer
  (2026-11-16, corrected by the user; their notes are the quoted lines
  and settle the guesses). Journey 2, "it passed and I do not believe
  it", is the centre; the coding session acts and the viewer shows; no
  trajectory compared across several configurations.
- `project/inventory.md`: superseded (2026-11-22), never revised; it
  predates the bank and speaks of batches. The page docs and the build
  plan cover its first pass. Read it only for the marks proposal (one
  address, four writers) and its open questions on dispositions, which
  wait for build step 6.

- `project/build-plan.md`: the order of work from the designs to
  running pages (2026-11-22, proposed): onto the bank, the Web Awesome
  skeleton, the stage page on today's attempts, then stages and the
  exam page as auspex delivers them.
- `project/exam-page.md`: the page for one exam (2026-11-22, written
  from artboard 1 as reviewed, for the user to confirm). Setups against
  live on correctness checks held and flagged steps per try, setup tabs,
  the stage-by-try grid, friction per kind, the agent's findings, every
  try.
- `project/stage-page.md`: the page for one stage of a try (2026-11-22,
  agreed apart from typography and colour). Stage tabs, a checks pane
  beside the transcript, failure first whenever a check failed. Asks
  auspex for `why`, `describes` and evidence on each verdict
  (auspex's `project/plans/check-evidence.md`).

The model and the direction:

- `project/model.md`: the data model from first principles (2026-11-15,
  agreed), in the words of that day; the two modes of
  use (finding a first pass, changing something live). Superseded by
  auspex's `project/plans/whole-configurations.md`: an exam is stages
  and configurations, each whole (2026-12-07).
- `project/loop.md`: the current direction (2026-11-14). The loop from
  coded friction to a check to a treatment, the file contract with
  auspex (`friction.json` per attempt), and what the viewer owns: the
  review view, the person's dispositions, the treatment record.
- `project/direction.md`: superseded in part by `loop.md` (2026-11-12).
  Keep it for the reasoning: the model writes the account of a run, and
  every number is a query and every quote checked. Its toolset (event
  table, operators, normalisers, citation checks, kept queries) now
  belongs in auspex.
- `project/regimes.md`: what a person needs after a run of attempts
  (2026-11-12, quiet regime revised 2026-11-14). Six arrival states,
  three regimes (loud, rare, quiet), and the price to chase a rare
  failure. Quiet friction is two kinds: a scent that ends as a check,
  and the rest, which a practitioner judges with the ledger as an aid.
  `project/trials/` holds the throwaway scripts behind its numbers.
- `project/surprise.md`: a research direction (2026-11-12, first test
  2026-11-13). Per-step "how surprising was that result", next to
  friction; five candidate measures and how each sits with the rules
  below.
- Friction is gone (0.9.0, 2026-12-13; `project/plans/friction-to-checks.md`):
  where an agent struggled is asked by Checks, and no page reads a
  `friction.json`, which an older Bank may still hold. The notes here
  that describe it (`loop.md`, `regimes.md`, `surprise.md`,
  `exam-page.md`, `stage-page.md`, `where-we-are.md`, `journeys.md`,
  the learnings) are in the words of their day and are not brought
  over. The file contract and the surface declaration are in
  `project/archive/` (`friction-contract.md`, `friction-surface.md`).
- `project/off-path.md`: hypothesis (2026-11-13). Frontier agents pass
  given bash, so the case that needs analysis and a UI is a pass that
  left the surface under test (raw SQL in place of the CLI). Drill-in
  from a failed check is kept there as a minor case.
- `project/demo.md`: nice to have (2026-11-13). A static read-only demo
  for people trying the viewer and for employers; writes to local storage, no
  runtime model. Lists the choices that keep it cheap (one built file,
  the local reader behind a read-only flag, writes as plain documents).
- `project/workbench.md`: the earlier plan, moved from auspex
  uncommitted. Its step 4 ("the reading tool waits on beats") is
  superseded by `direction.md`. Paths in it like `todo.md`, `lab.md` and
  `project/lab/` are auspex's.
- `project/learnings/`: notes on prior art, one per source, each with the
  user's take in the frontmatter and what the source actually says
  checked against it. ET², InconLens, Docent, HoneyHive, ATO timelines,
  randomness in agentic evals, Inspect Petri, bloom-viewer (with Bloom's
  judge), process mining, Suchman's Plans and Situated Actions, studies
  of where programmers' time goes, Rasmussen on electronic trouble
  shooting. One is our own measurement, not a source:
  `off-family-friction-reader.md` (Haiku as the friction reader, before
  friction was removed; no sign it favours Claude's runs, and the task
  may be less like judging than assumed).
- `datasets/README.md` and `datasets/INDEX.md`: 31 auspex experiments
  in the old layout, copied on 2026-11-12, frozen.

Background that stays in auspex's repo, read it there:

- `project/todo.md`, the sections "Beats", "Beats, second cut", "Three
  things a reader does with trajectories" and "An analyst over the
  transcripts".
- `project/lab/observe.py` and `project/lab/trials/`: the throwaway
  beat-cutting trials, the seed for the code.
- `project/plans/on-disk-layout.md` and `project/plans/bank.md`: the
  layout auspex writes now (the bank and the log).
- `Run/Ingest.cs`, `Ingest.Kinds`: auspex's agent-neutral tool kinds per
  agent, and how a Qwen Code `tool_call` wrapper is unwrapped.

## Vocabulary

Auspex's, fixed in its `CLAUDE.md` and `docs/configuration.md`, and
used here the same way:

- An **exam** is one question, the stages that ask it and the checks
  that grade them, with what is under test declared as configurations.
- A **stage** is one prompt and one desired outcome, in a **fixture**,
  the repository the work is done in.
- A **check** is one yes-or-no grading question asked of a finished
  stage; where it is listed sets its role (`correctness`, `integrity`,
  `quality`, or in no list an observation).
- A **configuration** is what a try ran as, whole and under a name: who
  does the work, what it sets and the files it lays. Each is compared with the one the Exam names
  as its baseline. A **label** on one is for finding it, and
  is never interpreted. A **scenario** is where a try runs: a fixture and
  the stages asked there.
- A **try** is one configuration in one scenario, run once through that
  scenario's stages; an **attempt** is one stage of it. Several tries per
  configuration, because the agent is stochastic.
- The **bank** is every try of an exam (`bank/<exam>/<try id>/`). What
  one `auspex run` did is a **log entry**, a record, never a grouping a
  person reads results by.
- Nothing is live: what a configuration is compared with is the exam's
  baseline, or the second name given. A **prediction** is what should
  change in a configuration, said before its tries are made.

The old words (suite, arm, experiment, sample, cell, baseline, batch, variant, axis, value, live)
name the old layout only: `datasets/`, the viewer's code and its pages
until they move. Use them for those paths and nothing else, and write
nothing new in them.

The viewer's own words:

- A **step** is an ATIF step, by its original id. Anything a person or a
  model says points back at one.
- A **beat** is a stretch of an attempt: orient, then one per iteration,
  then wrap. It is a derived column now, not the unit a reader reads,
  and it is never used for measurement.

## Rules carried over from auspex

- **No count from a model.** Every number in an analysis comes from a
  query that can be rerun. Every quote a model gives is checked against
  the step it cites: a substring match with all whitespace removed, the
  same rule as auspex's judge. Prose is fine; an unchecked count or
  quote is not.
- **Plumbing costs $0.** Building and testing tools runs on the copied
  datasets, the scripted runs, or local models on `imp`, never a hosted
  model or a paid judge. Model work done for analysis (summaries, labels)
  happens in-session or through a subagent, never through the minrouter
  gateway, whose daily caps are budget guardrails. A hosted model runs
  only when the question is about that model, and its spend is agreed
  first.
- **Embeddings do not group anything.** At these sizes they are unstable,
  they group by syntax, and a cluster cannot be defended. They are kept
  for discovery only.
- **Scripted runs are controls.** `smoke`, `gate-oracle`, `playground`
  and `conformance` answer from Mock or the stub model. Use them to test
  plumbing, never as findings about agents.

## Working with the user

- **Private material stays in `/srv/aiwork/proctor-private/`.** That
  covers anything not meant for a public repo: session notes and job
  framing. `datasets/proctor-private/` is private as well.
- **Public copy:**
  - say evals, measure and grade, never "AI testing";
  - never name Grafana, the user's employer or the employer's product,
    anonymising any precedent from them.
- **Clickable links:** opening files with `xdg-open` does nothing here.
  Give every page or rendering as a bare URL or path on its own line.
  The scratchpad cannot be read by the user, so copy renderings to
  `/srv/aiwork/proctor-private/views/`.
- **GitHub:** show the exact text of any issue or comment before posting
  it as the user, and file an issue only for a confirmed bug.
