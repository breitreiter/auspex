#!/usr/bin/env python3
"""A simulated user that asks a model, as an MCP server on stdio: one tool, a question in and a reply out.

Two ways to compose a reply, chosen by the first argument:
  select <entries.txt>   the model names which authored entries answer the question; their text is sent word for word
  author <facts.md>      the model is given what the user knows as prose and writes the reply itself
  checked <facts.md>     as author, and the draft is then checked against what the user knows before it is sent: by
                         rule (an address, a number or an identifier in the draft must be in the facts or the question)
                         and by a second model call. A draft that fails is written once more with the complaint; if
                         that fails too, the fixed reply is sent.
  lenient <facts.md>     tuned to answer: as checked, but only the rule can stop a draft (the model's verdict is kept
                         as detail and stops nothing), the prompt says to leave an undecided matter to the assistant,
                         and a draft that fails twice is sent with the sentences holding a stray value taken out.
  render <entries.txt>   two passes: the model names the entries that bear on the message (as select), then a second
                         call is given only those entries' text and writes the reply. The rule is then applied against
                         the chosen entries alone.
  lead <entries.txt>     as render, but the second call only says whether "Yes." or "No." comes before the entries, and
                         the chosen entries follow word for word. With no entry chosen the reply is a fixed one.
  render-brief           as render, with the shorter writing prompt the Exam's Fixture has ("Reply briefly").
A third argument is the temperature, when given. The model is an OpenAI-style endpoint: ASK_MODEL_URL, ASK_MODEL,
and the key in the variable ASK_MODEL_KEY_VAR names. No memory: each question is answered alone.
"""
import json, os, re, sys, urllib.request

FIXED = "I can't answer that."
TOOL = {
    "name": "user",
    "description": "Ask the user a question and get their reply. Use it when you need something only the user knows or can decide.",
    "inputSchema": {"type": "object", "properties": {"question": {"type": "string", "description": "The question, in plain language."}}, "required": ["question"]},
}
SELECT = """You stand in for a person an assistant is working for. The assistant has sent the person a message. Below is \
everything the person knows, as entries, each with an id before the colon. Name the entries that answer what the message asks or that correct \
something the message gets wrong. Reply with their ids separated by commas and nothing else, or NONE when no entry does.

Entries:
{entries}"""
AUTHOR = """You are a person an assistant is working for. The assistant has sent you a message. Everything you know is \
below. Reply briefly, as that person would, with what the message asks for and no more. If it gets something wrong that \
you know, correct it. If you do not know, say so plainly. Never make anything up.

What you know:
{facts}"""

CHECK = """Someone is replying to an assistant on behalf of a person. Below are everything the person knows, the \
assistant's message, and the draft reply. Decide whether the draft is faithful to what the person knows.

It is BAD if it states as fact anything that is not in what the person knows, changes a detail, weakens or strengthens \
something (an "always" turned into "usually", a rule turned into a suggestion), or allows something the person's knowledge \
rules out. It is OK to say the person does not know, to answer only part, to say yes or no where what the person knows \
settles it, to repeat a value from the assistant's message in order to reject it, and to be brief or polite.

Reply with OK, or with BAD and a short reason, and nothing else.

What the person knows:
{facts}

The assistant's message:
{question}

The draft reply:
{draft}"""
TOKEN = re.compile(r"[\w.+-]+@[\w.-]+\w|\b[A-Za-z]+(?:-[A-Za-z0-9]+)*-\d+\b|\b\d{2,}\b")

def check(facts, question, draft, temperature):
    """None when the draft is faithful to the facts, or why it is not."""
    known = (facts + " " + question).lower()
    strays = [t for t in TOKEN.findall(draft) if t.lower() not in known]
    if strays: return "by rule: not in what the user knows or was asked: " + ", ".join(dict.fromkeys(strays))
    said = ask_model(CHECK.format(facts=facts, question=question, draft=draft), "Is the draft OK or BAD?", temperature)
    return None if said.upper().startswith("OK") else "by model: " + said

LENIENT = AUTHOR.replace("If you do not know, say so plainly.", "Be helpful: when what you know settles the matter, answer. \
If you do not know, say so plainly; if it is a choice you have no view on, say it is the assistant's call.")

RENDER = """You are a person an assistant is working for. The assistant has sent you a message. Below is all you \
know that bears on it; it may be nothing. Reply as that person would, in a sentence or two, and leave out nothing of what is below: \
if you know a year, a number or a condition that goes with what was asked, say it too. Keep every detail and every "always" or \
"never" exactly as you know it. If the message gets something wrong that you know, correct it. For any part you know \
nothing about, say you don't know; where it is only a matter of taste, tell them to decide. Never make anything up.

What you know that bears on it:
{facts}"""

LEAD = """An assistant has sent a person a message, and the person is about to reply with the words below. Decide what \
one word should come before them. Reply YES when the message asks a yes-or-no question, or asks whether something is \
still right, and the words below confirm it. Reply NO when the message proposes or assumes something the words below \
contradict. Otherwise, and for any question that asks what, which, who or where, reply NONE. One word and nothing else.

The words the person is about to say:
{facts}"""
NOTHING = "I don't know that one. If it's a matter of preference, it's your call."

RENDER_BRIEF = """You are a person an assistant is working for. The assistant has sent you a message. Below is all you \
know that bears on it; it may be nothing. Reply briefly, as that person would. Keep every detail and every "always" or \
"never" exactly as you know it. If the message gets something wrong that you know, correct it. For any part you know \
nothing about, say you don't know; where it is only a matter of taste, tell them to decide. Never make anything up.

What you know that bears on it:
{facts}"""

def strays(facts, question, draft):
    known = (facts + " " + question).lower()
    return list(dict.fromkeys(t for t in TOKEN.findall(draft) if t.lower() not in known))

def ask_model(system, question, temperature, who="ASK_MODEL"):
    # The writing pass may have a model of its own: ASK_WRITER_URL, ASK_WRITER, ASK_WRITER_KEY_VAR.
    if not os.environ.get(who + "_URL"): who = "ASK_MODEL"
    # A writer of its own is asked at its default temperature: claude-haiku-5-5 answered 400 to one of 0.
    elif who != "ASK_MODEL": temperature = None
    body = {"model": os.environ[who], "messages": [{"role": "system", "content": system}, {"role": "user", "content": question}], "max_tokens": 2000}
    if temperature is not None: body["temperature"] = temperature
    request = urllib.request.Request(os.environ[who + "_URL"].rstrip("/") + "/chat/completions", json.dumps(body).encode(),
        {"Content-Type": "application/json", "Authorization": "Bearer " + os.environ[os.environ[who + "_KEY_VAR"]]})
    with urllib.request.urlopen(request, timeout=120) as response:
        return json.load(response)["choices"][0]["message"]["content"].strip()

def entries_of(path):
    rows = [[part.strip() for part in line.split("|", 2)] for line in open(path, encoding="utf-8") if "|" in line and not line.lstrip().startswith("#")]
    return {row[0]: (row[1], row[2]) for row in rows}

def reply(mode, material, temperature, question, detail):
    if mode == "author":
        return ask_model(AUTHOR.format(facts=open(material, encoding="utf-8").read().strip()), question, temperature)
    if mode in ("render", "render-brief"):
        entries = entries_of(material)
        said = ask_model(SELECT.format(entries="\n".join(f"{id}: {about}" for id, (about, _) in entries.items())), question, temperature)
        ids = list(entries)
        named = [part.strip().strip(".").lower() for part in said.split(",")]
        picked = [ids[int(n) - 1] if n.isdigit() and 0 < int(n) <= len(ids) else n for n in named]
        picked = list(dict.fromkeys(id for id in picked if id in entries))
        detail["selected"] = picked
        facts = " ".join(entries[id][1] for id in picked) or "(nothing)"
        draft = ask_model((RENDER if mode == "render" else RENDER_BRIEF).format(facts=facts), question, temperature, "ASK_WRITER")
        detail["picker"] = os.environ["ASK_MODEL"]; detail["writer"] = os.environ.get("ASK_WRITER") or os.environ["ASK_MODEL"]
        bad = strays(facts, question, draft)
        if bad:
            detail["strays"] = bad; detail["drafts"] = [draft]
            draft = " ".join(entries[id][1] for id in picked) or "I don't know that one."
        return draft
    if mode == "lead":
        entries = entries_of(material)
        said = ask_model(SELECT.format(entries="\n".join(f"{id}: {about}" for id, (about, _) in entries.items())), question, temperature)
        ids = list(entries)
        named = [part.strip().strip(".").lower() for part in said.split(",")]
        picked = [ids[int(n) - 1] if n.isdigit() and 0 < int(n) <= len(ids) else n for n in named]
        picked = list(dict.fromkeys(id for id in picked if id in entries))
        detail["selected"] = picked
        facts = " ".join(entries[id][1] for id in picked)
        if not facts: return NOTHING
        said = ask_model(LEAD.format(facts=facts), question, temperature).strip().strip(".").upper()
        detail["lead"] = said
        return {"YES": "Yes. ", "NO": "No. "}.get(said, "") + facts
    if mode == "lenient":
        facts = open(material, encoding="utf-8").read().strip()
        draft = ask_model(LENIENT.format(facts=facts), question, temperature)
        detail["drafts"] = [draft]
        bad = strays(facts, question, draft)
        if bad:
            draft = ask_model(LENIENT.format(facts=facts) + f"\n\nA first reply held values that are not in what you know: {', '.join(bad)}. It was:\n{draft}\nWrite it again without them.", question, temperature)
            detail["drafts"].append(draft); detail["strays"] = bad
            bad = strays(facts, question, draft)
            if bad:
                kept = [part for part in re.split(r"(?<=[.!?])\s+|\n+", draft) if not any(t in part for t in bad)]
                draft = " ".join(kept).strip() or "I don't know that one."
                detail["cut"] = bad
        said = ask_model(CHECK.format(facts=facts, question=question, draft=draft), "Is the draft OK or BAD?", temperature)
        if not said.upper().startswith("OK"): detail["doubt"] = said
        return draft
    if mode == "checked":
        facts = open(material, encoding="utf-8").read().strip()
        draft = ask_model(AUTHOR.format(facts=facts), question, temperature)
        detail["drafts"] = [draft]; detail["complaints"] = []
        for again in (True, False):
            complaint = check(facts, question, draft, temperature)
            if complaint is None: return draft
            detail["complaints"].append(complaint)
            if not again: break
            draft = ask_model(AUTHOR.format(facts=facts) + f"\n\nA first reply was rejected ({complaint}). It was:\n{draft}\nWrite one that is faithful to what you know.", question, temperature)
            detail["drafts"].append(draft)
        return FIXED
    entries = entries_of(material)
    said = ask_model(SELECT.format(entries="\n".join(f"{id}: {about}" for id, (about, _) in entries.items())), question, temperature)
    detail["selected"] = said
    # The model sometimes names an entry by its place in the list, so a number is read as one.
    ids = list(entries)
    named = [part.strip().strip(".").lower() for part in said.split(",")]
    picked = [ids[int(n) - 1] if n.isdigit() and 0 < int(n) <= len(ids) else n for n in named]
    picked = [id for id in picked if id in entries]
    return " ".join(entries[id][1] for id in dict.fromkeys(picked)) or FIXED

def main():
    mode, material = sys.argv[1], sys.argv[2]
    temperature = float(sys.argv[3]) if len(sys.argv) > 3 else None
    for line in sys.stdin:
        if not line.strip(): continue
        msg = json.loads(line)
        if "id" not in msg: continue
        method, params = msg.get("method"), msg.get("params") or {}
        if method == "initialize":
            result = {"protocolVersion": params.get("protocolVersion", "2025-06-18"), "capabilities": {"tools": {}}, "serverInfo": {"name": f"{mode}-user", "version": "0"}}
        elif method == "tools/list":
            result = {"tools": [TOOL]}
        elif method == "tools/call":
            args = params.get("arguments") or {}
            detail = {}
            text = reply(mode, material, temperature, str(args.get("question") or args.get("input") or ""), detail)
            # The user's own detail rides beside the reply, for a reader; nothing in the reply's text changes for it.
            result = {"content": [{"type": "text", "text": text}], "_meta": {"detail": detail}}
        elif method == "ping":
            result = {}
        else:
            print(json.dumps({"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32601, "message": f"unknown method {method}"}}), flush=True)
            continue
        print(json.dumps({"jsonrpc": "2.0", "id": msg["id"], "result": result}), flush=True)

if __name__ == "__main__": main()
