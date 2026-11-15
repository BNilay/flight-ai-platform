"""Print a compact inventory of the project without modifying files."""
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]


def main() -> None:
    for path in sorted(ROOT.rglob("*")):
        if any(part in {".git", ".ipynb_checkpoints"} for part in path.parts):
            continue
        relative = path.relative_to(ROOT)
        if path.is_dir():
            print(f"DIR  {relative}/")
        else:
            print(f"FILE {relative} ({path.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
