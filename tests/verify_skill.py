"""Exercise the unpacked skill in a fresh home without downloading a CLI."""

import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import zipfile


def verify(version, home):
    packages = Path(__file__).resolve().parents[1] / "artifacts" / "packages"
    with zipfile.ZipFile(packages / f"EastGuard.Skill.{version}.zip") as bundle:
        bundle.extractall(home / "skills")
    skill = home / "skills" / "eastguard"
    for name in ("SKILL.md", "LICENSE", "references/SPECIFICATION.md", "references/Review.md"):
        if not (skill / name).is_file():
            raise RuntimeError(f"Missing skill resource {name}.")

    env = {
        **os.environ,
        "HOME": str(home),
        "USERPROFILE": str(home),
        "DOTNET_CLI_HOME": str(home),
        "DOTNET_NOLOGO": "1",
        "HTTPS_PROXY": "http://127.0.0.1:1",
        "NO_PROXY": "",
    }
    setup = [sys.executable, "-I", str(skill / "scripts" / "install_cli.py")]
    package = skill / "assets" / f"EastGuard.Cli.{version}.nupkg"
    original = package.read_bytes()
    package.write_bytes(b"damaged")
    rejected = subprocess.run(setup, cwd=home, env=env, capture_output=True, text=True)
    if not rejected.returncode or "SHA-256 mismatch" not in rejected.stderr:
        raise RuntimeError("The installer did not reject a modified package before installation.")

    package.write_bytes(original)
    tool = subprocess.check_output(setup, cwd=home, env=env, text=True).strip()
    package.unlink()
    if subprocess.check_output(setup, cwd=home, env=env, text=True).strip() != tool:
        raise RuntimeError("The installer did not reuse the existing tool.")

    def run(*args):
        return json.loads(subprocess.check_output([tool, *args, "--json"], cwd=home, env=env))

    if run("--version")["version"] != version:
        raise RuntimeError("Unexpected CLI version in the skill.")
    sample = home / "Example.cs"
    sample.write_text("namespace Demo; class Example { void Run(bool ok) { if (ok) return; } }")
    report = run("analyze", sample, "--store", home / "runs")
    page = run("show", "--store", home / "runs", "--run", report["id"], "--rule", "FL-02")
    if not report["complete"] or page["matched"] != 1 or page["findings"][0]["id"] != "EG0004":
        raise RuntimeError("Expected the missing braces finding in the saved run.")
    print(f"Verified the offline EastGuard skill and CLI {version}.")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory(prefix="EastGuard skill ") as folder:
        verify(sys.argv[1], Path(folder))
