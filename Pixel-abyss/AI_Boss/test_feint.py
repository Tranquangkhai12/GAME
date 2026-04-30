"""test_feint.py — kiểm tra FEINT rule có fire không"""
import random
from generate_training_data import expert_decision, generate_feint_state

random.seed(0)
results = {}
for i in range(500):
    s = generate_feint_state()
    a = expert_decision(s)
    results[a] = results.get(a, 0) + 1

print("FEINT state test (500 samples):")
for k, v in sorted(results.items(), key=lambda x: -x[1]):
    pct = v / 500 * 100
    print(f"  {k}: {v} ({pct:.1f}%)")
