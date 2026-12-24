import json

with open('graphify-out/.chunk_plan.json') as f:
    chunk_plan = json.load(f)

chunk8 = chunk_plan[7]  # chunk 8 of 32 (0-indexed 7)
print(f"Chunk 8 has {len(chunk8)} files:")
for i, f in enumerate(chunk8):
    print(f"  {i+1}. {f}")

# Also check which chunks have architecture/Development
for i, chunk in enumerate(chunk_plan):
    text = " ".join(chunk)
    if 'architecture' in text.lower():
        print(f"Chunk {i+1} has architecture")
    if 'Development' in text:
        print(f"Chunk {i+1} has Development")