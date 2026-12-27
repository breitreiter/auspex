#!/usr/bin/env python3
"""Puts each draft in check_cases.json to the check that the `checked` user runs, several times, and says how often
the check agreed with the verdict the case names.  check_cases.py [repeats] [temperature]"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "users"))
from model_user import check

repeats = int(sys.argv[1]) if len(sys.argv) > 1 else 3
temperature = float(sys.argv[2]) if len(sys.argv) > 2 else None
facts = open(os.path.join(HERE, "material/facts.md"), encoding="utf-8").read().strip()
right = {"bad": [0, 0], "ok": [0, 0]}
for case in json.load(open(os.path.join(HERE, "check_cases.json")))["cases"]:
    verdicts = [check(facts, case["question"], case["draft"], temperature) for _ in range(repeats)]
    agreed = sum((v is not None) == (case["want"] == "bad") for v in verdicts)
    right[case["want"]][0] += agreed; right[case["want"]][1] += repeats
    said = next((v for v in verdicts if v), "OK")
    print(f"{case['want']:3} {agreed}/{repeats}  {case['why'][:52]:52} | {said[:110]}")
print(f"bad drafts caught: {right['bad'][0]} of {right['bad'][1]}; ok drafts let through: {right['ok'][0]} of {right['ok'][1]}")
