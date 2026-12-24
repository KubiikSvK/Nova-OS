import json, os, sys

p = r"C:\Users\jvane\Projekty\NOVA-OS\graphify-out\.chunk_plan.json"
plan = json.loads(open(p, encoding="utf-8").read())
print("top type:", type(plan).__name__)
if isinstance(plan, dict):
    print("top keys:", list(plan.keys())[:10])
    chunks = plan.get("chunks", plan)
    print("chunks type:", type(chunks).__name__, "len:", len(chunks))
else:
    print("list len:", len(plan))
    chunks = plan
print("sample element:", json.dumps(chunks[0])[:400])
