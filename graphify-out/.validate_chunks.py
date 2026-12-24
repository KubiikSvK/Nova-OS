import json, os, sys

BASE = r"C:\Users\jvane\Projekty\NOVA-OS"
out_dir = os.path.join(BASE, "graphify-out")
plan = json.loads(open(os.path.join(out_dir, ".chunk_plan.json"), encoding="utf-8").read())
chunks = plan.get("chunks", plan) if isinstance(plan, dict) else plan

def norm(p):
    return os.path.normcase(os.path.normpath(p)).replace("\\", "/")

def norm_rel(p):
    return norm(p)

missing_files = []
problems = []
for i, chunk in enumerate(chunks, start=1):
    files = chunk["files"] if isinstance(chunk, dict) and "files" in chunk else chunk
    path = os.path.join(out_dir, f".graphify_chunk_{i:02d}.json")
    if not os.path.exists(path):
        print(f"chunk {i:02d} [MISSING JSON] files={len(files)}")
        missing_files.extend(files)
        continue
    d = json.loads(open(path, encoding="utf-8").read())
    nodes, edges, cov = d.get("nodes", []), d.get("edges", []), d.get("coverage", {})
    cov_norm = {norm(k): v for k, v in cov.items()}
    missing, extra, zero = [], [], 0
    for f in files:
        nf = norm(f)
        if nf not in cov_norm:
            missing.append(f)
        elif cov_norm[nf] == 0:
            zero += 1
    for k, v in cov_norm.items():
        # phantom = coverage key not in plan and not an absolute existing file
        real = os.path.exists(k)
        if not real and norm(k) not in {norm(f) for f in files}:
            extra.append(k)
    bad_src = []
    plan_norms = {norm(f) for f in files}
    for n in nodes:
        s = n.get("source_file", "")
        if norm(s) not in plan_norms:
            bad_src.append(s)
    status = "OK" if not (missing or bad_src) else "DEFECT"
    print(f"chunk {i:02d} [{status}] files={len(files)} nodes={len(nodes)} edges={len(edges)} "
          f"cov={len(cov)} zero={zero} missing_cov={len(missing)} extra_cov={len(extra)} bad_src={len(bad_src)}")
    if missing:
        print("   missing coverage:", *missing[:3], "..." if len(missing) > 3 else "")
    if bad_src:
        print("   bad source_file:", *bad_src[:3])
    if extra:
        print("   extra/phantom cov keys:", *extra[:4])
    if zero:
        print("   zero-coverage plan files:", *missing[:0], [f for f in files if cov_norm.get(norm(f)) == 0][:3])
