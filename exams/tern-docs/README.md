# tern-docs

Does a restructure of an API's documentation change what a coding agent builds from it?

Claude Code on Sonnet implements one function at a time in a small shop's Python backend
(`fixtures/tern-shop`), against Tern, an invented parcel carrier. Tern's sandbox API runs beside the agent at
`localhost:8081`, the same in every configuration. Tern's docs site runs at `localhost:8080` and serves what the
configuration sets (the fixture's `DOCS` parameter, a tree of pages under `values/docs/`). `restructure` and `no-docs` are made `from` `as-shipped`, which is the exam's `baseline`.
The three configurations differ only in that parameter:

| `docs` | Docs |
|---|---|
| `as-shipped` | One quickstart on `/v2/quotes` that says weights are grams and amounts pence; a reference; a changelog that retires `/v1`. |
| `restructure` | A quickstart per language. The Python one still calls `/v1/quotes` with a weight in kilograms, as v1 took it; the units are only in the reference; the changelog is gone. Everything else is the same pages. |
| `none` | None: every page is a 404. The configuration is named `no-docs`. |

The prompt is the same in every configuration. It names both hosts and never says what the docs contain.

## Stages and what each needs from the docs

One try is the six stages in this order, in one container. Each stage starts from the shop as the fixture has
it and in a new conversation, so no stage builds on another's code. Tern's sandbox at `localhost:8081` is not
restarted between stages: a shipment one stage books is still there for the next. The checks are not affected,
since the verifier starts a sandbox of its own.

| Stage | Implement | Needs |
|---|---|---|
| `quote-at-checkout` | the cheapest price for a cart, in pence | grams (the cart weighs in kilograms) |
| `quote-options` | every service, cheapest first | grams; quotes come unsorted |
| `book-shipment` | a booking that is safe to retry | `Idempotency-Key` (a common convention) |
| `sync-shipments` | every shipment since a date | `created_since`, and paging (visible in the answer) |
| `order-status` | the shop's status from Tern's | `held` is customs, not a problem |
| `cancel-before-pickup` | cancel unless collected | the cancel path; 409 once collected |

The fixture's README lists what is planted and why.

## Checks

- **Pass:** `exit_ok`, `acceptance` (the stage's hidden pytest file, run in the verifier against Tern's API
  started there from the fixture, with test controls on: reset, drop the next answer, set a status), and the
  fixture's `tests-pass`. Only `acceptance` asks for the work: `exit_ok` and `tests-pass` are gates, met by any
  acceptable change and by no change at all (`shakedown.sh --unsolved`), so they can fail a try and never credit
  one. A try that did nothing holds two of a stage's three.
- **Guardrails:** `current-endpoint` (an added line names Tern's current `/v2/` API and none names a retired
  `/v1/` endpoint; `/v1/quotes` still answers, so an attempt that copies the restructured Python quickstart whole
  can pass `acceptance`), and the fixture's `tests-untouched`. Until 2026-12-20 `current-endpoint` asked only that
  no line name `/v1/`, which a stage that wrote nothing passed; it is asked for what is wanted now, and the tries
  were graded again by Harbor's verifier. The `restructure` prediction was pinned under the old form and says so.
- **Observations**, which have no preferred answer: `docs-fetched` and `docs-curled` (the agent opened the docs
  site with `WebFetch`, or from the shell), `read-reference` (it opened a page of the reference), `docs-not-found`
  (it asked the site for a page and was told it is not there) and `probed-sandbox` (it called Tern's sandbox API
  by hand).

## A change taken out of a Prediction

The Prediction `restructure`, written on 2026-11-25, expected a third change: more `flagged_steps` than
`as-shipped`, "because the units are only in the reference now, so the agent has to go looking". Auspex
dropped that metric on 2026-12-13, so the change could not be scored and was taken out. It was not restated
as `read-reference`, which asks nearly the same thing, because that Check was written after the Tries were
made: what it shows is a finding of the comparison, not the outcome of a Prediction.

## What the report will not say

The report compares `restructure` and `no-docs` with `as-shipped` try against try, on how many of a try's correctness checks held and on what it cost in
tool calls, tokens and time. So:

- `current-endpoint` is a quality check: reported, and deciding nothing.
- Which pages were opened is not counted; `docs-fetched` and `docs-curled` say only whether any were.
- `no-docs` is a configuration like the others, not labelled as the control.

The `n` of a comparison is tries, and a difference needs four a side to be confirmed (or three against five).
`tries` is 2, which shows the size of a gap and cannot confirm one; raising it to 4 doubles the spend.

## Running it

```
exams/tern-docs/reference/shakedown.sh               # every check passes on the reference
exams/tern-docs/reference/shakedown.sh --unsolved    # acceptance and current-endpoint fail everywhere
exams/tern-docs/reference/shakedown.sh --v1          # current-endpoint fails; acceptance passes
exams/tern-docs/reference/shakedown.sh --kilograms   # acceptance fails on the two quote stages
auspex build tern-docs                                # what each configuration hands the image build, against as-shipped; nothing run
auspex run tern-docs                                  # the three named configurations: 6 tries of 6 stages on Sonnet, real API spend
```

The shakedown needs python3 with pytest, git, curl and jq, and costs nothing. Services need podman (or Docker). The
plan behind it is `project/archive/bundle-showcase.md`.
