#!/usr/bin/env python3
"""Run a deterministic slice of the .NET test methods for parallel CI shards."""
import argparse
import re
import subprocess
import sys

parser = argparse.ArgumentParser()
parser.add_argument("--shard", type=int, required=True)
parser.add_argument("--shards", type=int, required=True)
args = parser.parse_args()
if args.shards < 1 or not 0 <= args.shard < args.shards:
    raise SystemExit("Invalid shard index/count")

project = "tests/LD.Core.Tests/LD.Core.Tests.csproj"
listed = subprocess.run(
    ["dotnet", "test", project, "--configuration", "Release", "--no-build", "--list-tests"],
    check=True, text=True, stdout=subprocess.PIPE
).stdout
names = []
inside = False
for line in listed.splitlines():
    if "The following Tests are available:" in line:
        inside = True
        continue
    if not inside:
        continue
    name = line.strip()
    if not name or "." not in name:
        continue
    # VSTest may append theory display arguments; the filter needs the method FQN.
    name = re.sub(r"\\([^()]*\\)$", "", name)
    if name not in names:
        names.append(name)

if not names:
    raise SystemExit("No test methods discovered; refusing to report an empty shard as passed")

assigned = names[args.shard::args.shards]
if not assigned:
    print(f"Shard {args.shard + 1}/{args.shards}: no test methods assigned (suite has {len(names)} methods).")
    raise SystemExit(0)

filter_expression = "|".join(f"FullyQualifiedName={name}" for name in assigned)
print(f"Shard {args.shard + 1}/{args.shards}: running {len(assigned)} of {len(names)} discovered test methods.")
command = [
    "dotnet", "test", project, "--configuration", "Release", "--no-build",
    "--filter", filter_expression,
    "--logger", f"trx;LogFileName=domain-tests-shard-{args.shard + 1}.trx"
]
raise SystemExit(subprocess.run(command).returncode)
