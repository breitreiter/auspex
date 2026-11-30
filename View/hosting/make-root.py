#!/usr/bin/env python3
"""Make a root the viewer can serve: make-root.py <auspex root> <dest> [--replace old=new]... [--public <exam>]... <exam>...

Each exam named after --public is copied like the rest and listed in the root's public.json (public/1): under
`auspex-view --sign-in` those are open to anyone and the rest need a sign-in. Under `--public` every exam in the root
is public whatever the file says, so a root for --public should hold public exams only.

Copies, for each exam, its definition, the fixtures it names, the log entries of its current tries and, per stage of
each try, only the files the viewer reads. It stands in for `auspex publish` (project/plans/report-hosting.md) until
that verb exists. It scrubs only what it is told to: each --replace is applied to the text of every manifest.json
and entry.json (where a machine's name, its paths and its gateway are recorded). Read what it wrote, and search it
for the names of this machine, before it goes anywhere.
"""
import json, os, re, shutil, subprocess, sys

STAGE_FILES = ["manifest.json", "status", "checks.json", "core.json", "trajectory.json", "transcript.jsonl", "friction.json", "diff.patch"]
LITTER = shutil.ignore_patterns("__pycache__", ".pytest_cache", "node_modules", "bin", "obj", ".git", "PLAN.md")

def current(root, exam):
    """The ids of the exam's current tries: those whose attempts `auspex report` just read into results.jsonl."""
    out = subprocess.run(["dotnet", os.path.join(root, "bin/Debug/net10.0/auspex.dll"), "report", exam], cwd=root, capture_output=True, text=True, stdin=subprocess.DEVNULL)
    if out.returncode != 0: sys.exit(f"auspex report {exam}: {out.stderr or out.stdout}")
    read = {json.loads(line)["id"] for line in open(os.path.join(root, "reports", exam, "explore", "results.jsonl")) if line.strip()}
    bank, tries = os.path.join(root, "bank", exam), []
    for t in sorted(os.listdir(bank)):
        stages = os.path.join(bank, t, "stages")
        if not os.path.isdir(stages): continue
        ids = [json.load(open(os.path.join(stages, s, "manifest.json")))["id"] for s in os.listdir(stages) if os.path.exists(os.path.join(stages, s, "manifest.json"))]
        if ids and all(i in read for i in ids): tries.append(t)
    return tries

def main():
    root, dest, rest = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]), sys.argv[3:]
    replace, exams, public = [], [], []
    while rest:
        arg = rest.pop(0)
        if arg == "--replace": replace.append(rest.pop(0).split("=", 1))
        elif arg == "--public": public.append(rest.pop(0)); exams.append(public[-1])
        else: exams.append(arg)
    if os.path.exists(dest): sys.exit(f"{dest} exists; remove it first")
    for exam in exams:
        definition = json.load(open(os.path.join(root, "exams", exam, "exam.json")))
        # dirs_exist_ok: an earlier exam may have borrowed a file of this one, which made its directory.
        shutil.copytree(os.path.join(root, "exams", exam), os.path.join(dest, "exams", exam), ignore=LITTER, dirs_exist_ok=True)
        fixtures = set(re.findall(r'"fixture":\s*"([^"]+)"', json.dumps(definition)))
        # A hook or a script the exam borrows from another exam (../<exam>/hooks/x.sh) is part of what it is.
        for borrowed in sorted(set(re.findall(r'"(\.\./[^"]+)"', json.dumps(definition)))):
            src = os.path.normpath(os.path.join(root, "exams", exam, borrowed))
            dst = os.path.normpath(os.path.join(dest, "exams", exam, borrowed))
            if os.path.isfile(src) and src.startswith(root + os.sep) and not os.path.exists(dst):
                os.makedirs(os.path.dirname(dst), exist_ok=True); shutil.copy2(src, dst)
        for fixture in sorted(fixtures):
            if not os.path.exists(os.path.join(dest, "fixtures", fixture)):
                shutil.copytree(os.path.join(root, "fixtures", fixture), os.path.join(dest, "fixtures", fixture), ignore=LITTER)
        tries, logs = current(root, exam), set()
        if not tries: sys.exit(f"{exam}: no current tries")
        for t in tries:
            stages = os.path.join(root, "bank", exam, t, "stages")
            for stage in sorted(os.listdir(stages)):
                src, dst = os.path.join(stages, stage), os.path.join(dest, "bank", exam, t, "stages", stage)
                os.makedirs(dst)
                for name in STAGE_FILES:
                    if os.path.exists(os.path.join(src, name)): shutil.copy2(os.path.join(src, name), dst)
                if os.path.isdir(os.path.join(src, "grades")): shutil.copytree(os.path.join(src, "grades"), os.path.join(dst, "grades"))
                logs.add(json.load(open(os.path.join(src, "manifest.json")))["log"])
        for log in sorted(logs):
            os.makedirs(os.path.join(dest, "log", log))
            for name in ["entry.json", "status.json"]:
                if os.path.exists(os.path.join(root, "log", log, name)): shutil.copy2(os.path.join(root, "log", log, name), os.path.join(dest, "log", log))
        for dp, _, files in os.walk(dest):
            for name in files:
                if name in ("manifest.json", "entry.json"):
                    path = os.path.join(dp, name)
                    text = was = open(path, encoding="utf-8").read()
                    for old, new in replace: text = text.replace(old, new)
                    if text != was: open(path, "w", encoding="utf-8").write(text)
        print(f"{exam}{' (public)' if exam in public else ''}: {len(tries)} tries, {len(logs)} log entries, fixtures {', '.join(sorted(fixtures))}")
    with open(os.path.join(dest, "public.json"), "w", encoding="utf-8") as f:
        json.dump({"schema": "public/1", "exams": public}, f, indent=2); f.write("\n")

if __name__ == "__main__": main()
