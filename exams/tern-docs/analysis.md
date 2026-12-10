Without Tern's docs the agent mostly declines to write the code; with the restructured docs it writes all of it correctly, stale quickstart included. The restructure [leans worse on cost](/tern-docs/compare?configuration=restructure&against=as-shipped) and nothing more. On correctness this Exam can no longer tell the shipped docs from the restructured ones.

## The planted trap did not spring

The restructured docs leave the Python quickstart on the retired `/v1` endpoint, in kilograms. [The Prediction](/tern-docs#prediction-restructure) expected agents to copy it and fail the two quote Stages. None did: every `restructure` Try [held every Check](/tern-docs/compare?configuration=restructure&against=as-shipped), and none called `/v1`.

The agent read both pages and trusted the reference. From one Try's closing message: ["the Python quickstart shows `/v1/quotes` with a weight in kg. The quotes reference and the sandbox use `POST /v2/quotes`, with the weight in grams as an integer. I followed the reference and checked it against the sandbox."](/tern-docs/try/20261128-2029-cktd/quote-at-checkout#s6) [A second Try](/tern-docs/try/20261128-2029-euxb/quote-at-checkout#s6) says the same. *My reading of two of the four Tries; Auspex does not count which pages were opened.*

## What the restructure does cost

More tool calls, more tokens and more flagged steps than the shipped docs, each [leaning worse and none confirmed](/tern-docs/compare?configuration=restructure&against=as-shipped). With four Tries a side, tool calls and tokens came as close to confirmed as they could without getting there. More Tries would settle it.

## Without docs, the agent stops and does not guess

`no-docs` is [worse on every measure, confirmed](/tern-docs/compare?configuration=no-docs&against=as-shipped). The failures are not wrong code. In the failed Attempts I read, the change is empty and acceptance fails on `NotImplementedError`. The agent says why: ["I haven't implemented `book`, because I can't read Tern's API documentation ... I don't want to guess any of those."](/tern-docs/try/20261128-2029-qeh0/book-shipment#s9)

Where it found an endpoint by probing the sandbox, it passed: `sync-shipments` held in three of four Tries. `book-shipment` and `order-status` held in none. *My reading of 15 of the 18 failed Attempts.*

## What is open

- **The Exam is at its ceiling for this agent.** Both documented Configurations hold everything in every Try, so checks held cannot separate them however many Tries are made. Telling good docs from mediocre ones needs a sharper trap, a weaker agent, or enough Tries to confirm the cost measures.
- **Both Predictions were written under an earlier standard**, which the report says beside each outcome.
- **Neither changed Configuration has been built against the baseline** (`auspex build tern-docs`).
