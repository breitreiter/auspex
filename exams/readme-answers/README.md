# readme-answers

The first exam with a real model, and the second to run after
`playground`. It asks a question nearly every project has: does the
documentation tell a reader what they need? Here the reader is a small,
cheap model and the documentation is one README. There is no code to write
and no tool to call, so it needs no sandbox: only a provider and a key.

```bash
auspex setup                     # add Gemini for the built-in harness; name it gemini
auspex run readme-answers        # run it again after an interruption: it continues
auspex grade readme-answers
auspex report readme-answers     # then open reports/readme-answers/explore/summary.md
```

| | |
|---|---|
| fixture | `fixtures/empty`: nothing; the model's whole context is the README |
| configurations | `as-shipped`: Gemini Flash-Lite (`gemini-flash-lite-latest`) given jot's README as it ships. `for-scripts`, made from it: the same README with a section on using jot from a script |
| attempts | 4 tries of each configuration, set in `exam.json`. A try is all six stages, once; four a side is the fewest that can confirm a difference |
| stages | six questions about jot (`fixtures/jotcli`), each asked in a conversation of its own. Three the README as shipped answers (how to add a task, an exit code, where the tasks live); three only the section for scripts does (what exit code `clear` gives with no terminal, whether `echo y \| jot clear` works, how long it waits) |
| pass | `correct`: the `ANSWER:` line matches the stage's expected answer |
| validity | `answered`: the stage ended cleanly. A stage the provider cut short (a rate limit, say) loses its whole try: it is left out rather than counted wrong, and `run` makes another |

What to expect: both configurations get the first three right. On the last three,
`as-shipped` can only guess, and the report shows how often a guess is
wrong. That gap is the point: a change to the documentation, measured
try against try, as how many of a try's six answers were right. `for-scripts` is made `from` `as-shipped`,
so the report gives it against `as-shipped` from the first run.

**Cost.** 48 requests, each a few thousand tokens. On Gemini's free tier
that is free; free-tier requests may be used by Google to improve its
models. A free tier allows only a few requests a minute, and nb waits and
retries when it is throttled, so a run can take a few minutes.

**A different provider.** `as-shipped` names the provider `gemini`, the name
`auspex setup` suggests, and `for-scripts` takes it from there. If you named it
something else, or want another model (OpenAI's `gpt-5.4-nano` on a machine
whose Gemini key has no free tier), change `provider` and `model` on
`as-shipped` in `exam.json` before the first run; after it, a changed
configuration needs a new name.
`auspex setup --check` lists the models your key can reach.

**How it is built.** Each configuration sets the exam's `README` parameter, a
directory under `values/docs/`. `program.nb` gives that README to the model as
the system message (`system @{{param.README}}/README.md`) with no tools, then
asks the stage's question and for the two-line reply the checks read.
Every check is deterministic: `correct` is a regular expression per stage,
in the stage's `expect`. `reference/shakedown.sh` proves the checks on
nb's Mock provider, every stage passing with scripted right answers and none
with `--wrong`, at no cost.
