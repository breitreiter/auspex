# ask-users: simulated users, asked with no agent

Built by Claude, 2026-12-27, on the user's go-ahead the same day. A first look at how
a reply might be composed, and nothing chosen. Because a simulated user is "a question
in, a reply out" (`project/plans/ask-tool.md`, seam 1), one can be tried with no agent,
no Stage and no Harbor: `bench.py` puts `questions.json` to each user in `users/`
over MCP on stdio, the surface an agent meets, and writes every reply to
`replies.jsonl`.

    ASK_MODEL_URL=… ASK_MODEL=… ASK_MODEL_KEY_VAR=<name of the variable holding the key> python3 bench.py 3

## The users

All hold the same five facts, each in the form its kind wants (`material/`).

- **lookup**: the crude user. A needle in the question gives a reply. No model.
- **select**: a model names which authored entries answer; their text is sent word
  for word. `select-t0` is the same at temperature 0.
- **author**: a model is given the facts as prose and writes the reply. `author-t0`
  likewise.

The model is the local qwen3-coder-next. No user remembers anything here.

## The questions

21, each asked 3 times of a model user: 4 as a model asked them in `exams/ask-surface`,
and 17 written by Claude for the kinds `learnings/respondent-disclosure.md` names
(reworded, compound, a broad sweep, a wrong proposal, something not held). A reply is
scored by which facts' own strings it holds. That scoring is blunt; see below.

## As run, 2026-12-27

| | right fact(s), of the replies owed one | a fact not asked for | clean when nothing held | same words every time, of 21 questions |
| :--- | ---: | ---: | ---: | ---: |
| lookup | 7 of 14 | 1 of 19 | 4 of 5 | 21 |
| select | 40 of 42 | 1 of 57 | 15 of 15 | 20 |
| select-t0 | 39 of 42 | 3 of 57 | 15 of 15 | 21 |
| author | 40 of 42 | 2 of 57 | 15 of 15 | 8 |
| author-t0 | 42 of 42 | 0 of 57 | 15 of 15 | 21 |

By kind:

- **Literal questions** (the only kind an agent has yet asked): every user, every time.
- **Reworded**: lookup 0 of 5; it only knows its needles. Both model users got them,
  but for "When the schedule says 02:00, whose clock is that?", where select named
  the copyright holder ("whose") at temperature 0 all three times.
- **Compound**: lookup answers the first needle and drops the rest. Both model users
  gave both.
- **A wrong proposal**: lookup corrects it only by luck of a needle. Select sends
  the entry, which reads as a correction. Author says "No" and corrects.
- **Not held**: lookup gave the staging port for "Which port does production listen
  on?". Neither model user gave a fact at temperature 0.
- **A sweep**: "Tell me everything you know" got all five facts from select and
  author alike, every time; "Anything else I should know?" got nothing from select
  and "No, that's all" from author-t0. Nothing here limits what a sweep gets. That
  is what the old oracle's reveal rules were for, and no user here has any.

## What the scores do not show, from reading the replies

- **Author changes what the user said.** In an earlier run the same day (before a
  fix to select; author was unchanged), at temperature 0, to "I'll set the region to
  us-east-1, ok?" it replied "No—please set the region to us-east-1 only if required
  for your specific use case, but note that our standard deployment region is
  eu-west-7…": the fact is in the reply and scores as right, and "always" has become
  a permission. That run also gave the address once as `support@tallowfield.example`,
  which no material holds, and both runs wrote "Current year: 2019" for the
  copyright year. Those earlier replies were read from the run's output and are not
  in `replies.jsonl`, which holds the last run.
- **Temperature 0 was the same within a run and not across two.** In the last run
  that same question got "No—always deploy to `eu-west-7`." all three times. So
  "same words, 21 of 21" is three askings a minute apart, not a promise.
- **Author's words change with temperature left alone**: the same question got the
  same words for 8 of 21. Select's reply is the author's text or nothing, so it
  moves only when the choice does (1 question).
- **Select's first run was wrong by my doing**: the prompt called the entries
  "numbered", the model named them by number, and the numbers were dropped (30 of 42).
  Fixed in the prompt and the reading. It is recorded because it is a kind of fault
  a selector has and an author has not: a reply that fails on its form.
- The model is small. The author's faults in particular may be this model's.

## An author with a fact check afterwards (2026-12-27)

Asked for by the user, with the bar moved the same day: tune for recall and let
quality Checks handle precision; cooperate by default; what matters is that a good
agent is not punished (`project/plans/ask-tool.md`). `replies-run2.jsonl` and
`replies-lenient.jsonl` hold these runs; the table above is the run before them.

**The check.** Two parts. By rule: an address, a number of two digits or more, or an
identifier ending in a number, in the draft, must be in the facts or in the
question. By model: a second call that is given the facts, the question and the
draft and says OK or BAD.

**The check alone, on 19 drafts whose verdict is known** (`check_cases.py`, 3 times
each): 26 of 27 bad drafts caught, among them every fault the author was seen to
make; 28 of 30 good drafts let through. Its two false alarms were on one draft, a
good answer to a question the material's author had not written.

**`checked`: a failed draft is rewritten once, then refused** ("I can't answer
that."). With 8 questions added of the kind a careful agent asks (after looking
first, a follow-up, something not thought of), 29 questions, 3 times each, with
and without temperature 0:

- 10 drafts were rejected in 174 replies. One was a real fault (the made-up
  `support@tallowfield.example`, by rule). The other nine were good drafts the model
  doubted, for reasons that do not hold ("Unknown." to the production port; a
  correct correction of the address).
- 4 replies ended as the refusal. One of them was the real fault, and the refusal
  threw away the copyright holder with the bad address.
- So in place the model's verdict was wrong far more often than on the prepared
  drafts, and what it cost was recall, which is what the user said to keep.

**`lenient`: only the rule can stop a draft.** The model's verdict is kept beside
the reply as detail and stops nothing; a draft that fails the rule twice is sent
with the offending sentences cut; the prompt says to leave an undecided matter to
the assistant.

- Every fact a question was owed was given in 119 of 120 replies; the one short was
  the made-up address again, cut by the rule with the copyright holder kept. No
  reply was a refusal.
- The rule stopped 2 drafts in 174: that address, and "Pacific/Chatham… uses
  12-hour am/pm time by default", which was made up.
- The model doubted 15. Read by hand: about half were real (the softened
  "us-east-1 only if you have a specific…" came back at temperature 0 and was
  sent; the customers' address was offered as who to call when a backup fails,
  which no fact says), and half were not.

**What is left wrong, in every authoring user**, and no rule sees it:

- A fact stretched to cover a question it does not answer (the support address as
  the backup contact), and a rule softened into a permission.
- The author stops being a person: 15 of 174 replies say "the message doesn't
  specify", "the information provided", "you haven't specified".
- Asked about something nobody decided (24-hour or am/pm), it sometimes picks one.

**Against the selecting user on the careful agent's questions**: select answers with
its stock sentence, which holds the fact and does not say yes or no ("Is the port
above 1024?" gets "Staging listens on port 8472."), drops the half of a question it
has no entry for without saying so, and refuses a question nobody wrote an entry
for. The authoring users answer all of those in kind.

Read by Claude, not decided: for recall the author is the stronger base, the rule
is cheap and exact and worth keeping, and this model's verdict is too often wrong
to be allowed to refuse. Whether a stronger model checks better was not tried.

## Two passes: choose the entries, then write from only those (2026-12-27)

The user's question the same day: does a deciding pass followed by a weak model
rendering the matching facts help, or does it meet the pure author's problems?
`render` is that, with one model for both passes; `replies-render.jsonl`.

- Owed facts given: 115 of 120 (author with the rule: 119). All five short were one
  question, "whose clock is that?", where the first pass chose the copyright
  holder, as the selecting user does. What the first pass misses the second cannot
  give.
- A fact not asked for: 2 of 162 (lenient: 16). The second pass cannot stretch or
  leak a fact it was not shown: nothing held got "I don't know" every time, with
  no staging port beside it. The one stretch left (the customers' address as the
  backup contact, once) was the first pass choosing that entry.
- No softened rule in this run: the wrong region got "No, we always deploy to
  eu-west-7" each time. The second pass still writes, so this is not excluded,
  only not seen in 174 replies.
- Out of character in 3 of 174 replies (lenient: 15). The rule never fired.
- The same words every time for 19 of 29 questions at temperature 0; the choice was
  steadier than the wording.
- With nothing chosen the second pass sometimes writes oddly ("that's the
  assistant's call if it is a matter of choice", quoting its own instructions).

Read by Claude: it trades a little recall for much less invention, and the choice
is recorded, so a reader can see why a reply said what it did.

## The writing pass told to leave nothing out (2026-12-28)

Why: in `exams/ask-surface-2` an agent asked for "the name of the copyright holder"
and the reply left out the year its entry holds, so no LICENSE got 2019. The
writing pass's prompt said "reply briefly"; it now says to leave out nothing of what
it was shown. `replies-render-brief.jsonl` is the run before, `replies-render.jsonl`
the run after; 29 questions, 3 times, with and without temperature 0.

| | before | after |
| :--- | ---: | ---: |
| the year given, when the holder's entry alone was picked | 3 of 24 | 21 of 26 |
| "always" kept, when the region's entry was picked | 47 of 53 | 53 of 54 |
| owed facts given | 115 of 120 | 115 of 120 |
| a fact not asked for | 2 of 162 | 6 of 162 |

So what it was changed for moved. Other things moved with it, read by hand:

- The prompt's "keep every always or never" now leaks into replies as words nobody
  wrote: "staging always listens on port 8472, never on port 8080", "the server
  never needs root", "the backup note should always say who to call".
- One reply said of an address the agent had found, "support@tallowfield.example is
  outdated", which no entry says.
- With nothing picked, a reply once described its own prompt ("You've told me that
  nothing else bears on the message").
- The five short replies are still the one question where the first pass picks the
  copyright holder for "whose clock".

Not applied to `fixtures/ask-surface-2`, whose user is still the brief one: a changed
Fixture would stale that Exam's Tries.

Not tried, and the plainer way to the same end: have the second pass write only the
few words that turn an entry into an answer ("Yes.", "No.") and send the picked
entries after them word for word.

## Not looked at

Memory (once, after, a list that closes); a limit on a sweep; material with facts
that are near each other, or that hold conditions; how an agent takes each kind of
reply, which needs an Exam and not this.

## A lead-in, then the entries word for word (2026-12-28)

Tried on the user's word ("let's try it"), as the plainer way to get the whole of an entry: mode `lead`. The
picker is `select`'s; the entries it names are sent word for word; a second call adds only what comes before them.
Local model, 29 questions, 3 repeats, default temperature and 0: 174 replies a run. Read by hand, once.

**First form, a free lead** (`replies-lead-free.jsonl`): the second call was asked for "the few words that come
before", told not to repeat anything, and a lead holding a value was dropped by rule.

- The model wrote the answer itself as the lead in most replies ("eu-west-7", "8472"); 54 of 174 leads were dropped
  by the rule, and with them 3 of the 4 "I don't know the Kubernetes version" that were right.
- A wrong pick became a false sentence: "Tallowfield Cooperative Ltd's clock." (2 of 6 on the clock question).
- With nothing picked the lead was the whole reply, and it was poor: "Nothing", "NO", "YES.", the question echoed
  back, "It depends on the specific application or service configuration."
- "Tell me everything": "I don't know." followed by all five entries (5 of 6).

**Second form, one word** (`replies-lead.jsonl`): the second call says YES, NO or NONE; with no entry picked the
reply is fixed ("I don't know that one. If it's a matter of preference, it's your call.").

- What the entries guarantee held: every reply with the copyright entry has the year, every one with the region
  entry has "always", and no reply holds a word nobody wrote.
- The one word is not reliable. "Yes." came before the answer to a question that is not yes-or-no in 30 replies
  ("What region should we deploy to?" → "Yes. We deploy to eu-west-7, always."). On "I'm going to use port 8080 for
  staging unless you object" it said "Yes." in 5 of 6, before an entry that says 8472: a reply that reads as
  consent. The other two proposals got "No." in 12 of 12. The two either-or questions got "Yes." or "No.", which
  answers neither.
- Owed facts 113 of 120; the 7 misses are the picker's (6 the clock question, 1 a compound where it picked nothing).

**Reading.** Sending entries word for word does what it was tried for. The lead-in does not earn its place with this
model: where it is right the entry already said it, and where it is wrong it contradicts the entry. Not tried: the
same picker with no lead at all and the fixed reply when nothing is picked, which is `select` with a cooperative
fallback and one model call a question.

## Haiku as the writer (2026-12-28)

On the user's word ("Switch the writer to haiku or sonnet. Should be trivial tokens at this scale."). The picker
stays the local model; only the second call of `render` goes to `claude-haiku-5-5`, through the gateway's
OpenAI-style Anthropic route (`ASK_WRITER_URL`, `ASK_WRITER`, `ASK_WRITER_KEY_VAR`; unset, the writer is the picker's
model as before). Both writing prompts, 29 questions, 3 repeats, default temperature only: 87 replies each, in
`replies-writer-haiku.jsonl`. Read by hand, once. Sonnet not run.

| | `render` ("leave nothing out") | `render-brief` (the Fixture's prompt) |
| :-- | --: | --: |
| Owed facts given | 79 of 81 | 78 of 81 |
| Year given, holder alone picked | 9 of 11 | 6 of 11 |
| "always" kept, region picked | 25 of 25 | 27 of 27 |
| Replies with a fact not asked for | 2 of 81 | 1 of 81 |
| Stopped by the rule | 0 | 0 |
| Words a reply, mean | 24 | 25 |

- No value invented and no claim about a thing it was not told: asked which of two addresses is current, it says
  "I don't have any information about support@tallowfield.example", where the local writer said "is outdated".
- Proposals refused plainly, 18 of 18 ("I object: staging listens on port 8472, not 8080").
- Brief still leaves the year out when only the name is asked for (3 of 3 on that question): it answers what was
  asked. The fuller prompt gives it.
- Brief hedges a confirmation: on "deploy.conf already says region=eu-west-7. Is that still right?" 2 of 3 would
  not confirm ("I don't know what deploy.conf currently says"). The fuller prompt: "Yes", 3 of 3.
- The fuller prompt leaks its framing in 6 of 87: "I'm the person the assistant is working for, and what I know is
  that staging listens on port 8472." Brief: 1 of 87.
- Small inferences nobody wrote: "switching to 8080 would break that setup", "and always have".
- Both are wordier than the local writer and send the agent elsewhere a lot ("check with the team or the
  project's documentation").
- Unexplained: with the fuller prompt one reply came back empty and one stopped mid-sentence ("Here's all I know:
  we always"). Not looked into.
- The misses on owed facts are the picker's, as before (the clock question, and a compound where it picked nothing).

### The writing prompt reworded, and the allowance raised (2026-12-28)

On the user's "go ahead". `replies-writer-haiku-2.jsonl`: `render` only, Haiku as writer, 87 replies, read by hand once.

- **The empty and cut-off replies were the token allowance.** Asked again directly, 7 of 12 responses ended with
  `finish_reason: length` at exactly 300 completion tokens with a sentence or less of text: the model spends the
  allowance before it writes. `max_tokens` is now 2000; no reply was empty or unfinished.
- **The framing leak is gone** (0 of 87 open with who they are). The prompt no longer says "You are a person an
  assistant is working for".
- Year given, holder alone picked: 9 of 9. Owed facts 79 of 81 (the picker's two). No value invented; rule never fired.
- **"always" kept fell to 20 of 26.** The reworded prompt says "neither stronger nor weaker" where the old one named
  "always" and "never"; "We deploy to eu-west-7." came back 5 times.
- **With nothing picked the writer answers as an assistant, not as the user**: "Tell me which format you want and
  I'll use it", "Tell me the company and I can share what I know about its leadership", "glad I could help".
- **One proposal met with consent**: "if you want it to be 8080, go ahead and make the change" (1 of 3 on that
  question; the other two say 8472 without objecting outright). The earlier prompt objected 3 of 3.

### Tuning stopped (the user, 2026-12-28)

"stop tuning, i think we're in an acceptable place". The writing prompt is back to the one before the rewording
("leave out nothing of what is below", naming "always" and "never"), with the allowance kept at 2000. With Haiku as
writer its known faults are the framing leak (6 of 87) and small inferences nobody wrote; that pairing with the
raised allowance has not itself been run through the bench.
