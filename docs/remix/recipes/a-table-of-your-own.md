# A table of your own over a report

Beside. Run on 2026-12-22 against this repository's `tern-docs` report;
it cost nothing.

## What you want

"I want these results in my own dashboard, page or spreadsheet."

## What Auspex already does

`auspex report <exam>` writes `reports/<exam>/explore/`: `stats.json`
with every number, `results.jsonl` with a row per stage of every current
try, and `summary.md` for a person. The viewer renders the same numbers.

## What you build

A script in your own repository that reads two files. This one prints a
line per configuration, Auspex's own sentence for each comparison, and a
tally of every check's verdicts:

```python
#!/usr/bin/env python3
"""A table of your own over an auspex report. usage: table.py <root> <exam>"""
import collections, json, sys

root, exam = sys.argv[1], sys.argv[2]
report = f"{root}/reports/{exam}/explore"

stats = json.load(open(f"{report}/stats.json"))
if stats["schema"] != "configurations/7":
    sys.exit(f"stats.json is {stats['schema']}, and this script reads configurations/7")

print(f"{exam}, built {stats['built_from']['at']} from {len(stats['built_from']['log'])} run(s)")
for c in stats["configurations"]:
    t = c.get("tries")
    if not t:
        print(f"  {c['key']}: no graded tries ({c['state']})")
        continue
    held = t["held"]
    print(f"  {c.get('name') or c['key']}: {t['tries']} tries, {t['passed']} passed, "
          f"correctness checks held {held['min']} to {held['max']} of {c['correctness_checks']}")
for cmp in stats["comparisons"]:
    print(f"  {cmp['sentence']}")

# results.jsonl: one row per stage of every current try. Count each check's verdicts per configuration.
tally = collections.defaultdict(collections.Counter)
for line in open(f"{report}/results.jsonl"):
    row = json.loads(line)
    for check, verdict in row["checks"].items():
        tally[(row["configuration"], check)][verdict] += 1
for (configuration, check), verdicts in sorted(tally.items()):
    print(f"  {configuration}  {check}: " + ", ".join(f"{n} {v}" for v, n in sorted(verdicts.items())))
```

Its first lines on `tern-docs`:

```
tern-docs, built 2026-12-20T12:58:29Z from 1 run(s)
  as-shipped: 4 tries, 4 passed, correctness checks held 18 to 18 of 18
  restructure: 4 tries, 4 passed, correctness checks held 18 to 18 of 18
  no-docs: 4 tries, 0 passed, correctness checks held 13 to 14 of 18
  restructure against as-shipped: every try on both sides held every correctness check, so correctness does not tell them apart. …
  no-docs against as-shipped: 0 of 4 tries passed, against 4 of 4; worse on correctness checks held, confirmed (p = 0.029). …
```

## The seams it stands on

- `stats.json`: named, `configurations/7`. The script checks the schema
  before reading anything else.
- `results.jsonl`: described. It has no schema number, so read the
  changelog when you take a new version.

## What is not there

- Take a number from `stats.json` when it is there. The script counts
  verdicts from `results.jsonl` only because that tally is not a number
  the report states. Do not recompute a rate or a comparison yourself:
  Auspex does that once, and your page would drift from the report.
- `stats.json` is "as of when it was built". `built_from` says when, and
  from which runs. Run `auspex report` again after new tries or a new
  grade.
- To link a row to its evidence, a try is at `bank/<exam>/<try id>/`.
  `auspex compare` gives each try's `path`; `stats.json` gives each
  try's number, not its directory.
