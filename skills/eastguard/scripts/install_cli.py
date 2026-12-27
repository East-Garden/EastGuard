"""Install the verified EastGuard tool outside the project and print its path."""

import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import urllib.request


ASSETS = Path(__file__).resolve().parents[1] / "assets"
MANIFEST = json.loads((ASSETS / "cli.json").read_text(encoding="utf-8"))
VERSION = MANIFEST["version"]
PACKAGE = f"EastGuard.Cli.{VERSION}.nupkg"
URL = f"https://github.com/East-Garden/EastGuard/releases/download/v{VERSION}/{PACKAGE}"


def install():
    destination = Path.home() / ".eastguard" / "tools" / VERSION
    tool = destination / ("eastguard.exe" if os.name == "nt" else "eastguard")
    if tool.is_file():
        return tool
    if destination.exists():
        raise RuntimeError(f"Check the incomplete installation at {destination}.")
    if not shutil.which("dotnet"):
        raise RuntimeError("The .NET 10 SDK is required.")

    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=destination.parent) as folder:
        work = Path(folder)
        package = work / PACKAGE
        if (ASSETS / PACKAGE).is_file():
            shutil.copyfile(ASSETS / PACKAGE, package)
        else:
            with urllib.request.urlopen(URL, timeout=60) as response, package.open("wb") as output:
                shutil.copyfileobj(response, output)
        if hashlib.sha256(package.read_bytes()).hexdigest() != MANIFEST["sha256"]:
            raise RuntimeError("EastGuard package SHA-256 mismatch. Installation stopped.")

        # Use only the verified package, independently of project feeds and cached packages.
        staging = work / "tools"
        environment = {
            **os.environ,
            "NUGET_PACKAGES": str(work / "packages"),
            "DOTNET_CLI_UI_LANGUAGE": "en",
            "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE": "true",
        }
        subprocess.run(
            [
                "dotnet", "tool", "install", "EastGuard.Cli", "--version", VERSION,
                "--tool-path", str(staging), "--source", folder,
            ],
            cwd=work,
            env=environment,
            stdout=sys.stderr,
            check=True,
        )
        if not (staging / tool.name).is_file():
            raise RuntimeError("The package did not install the expected executable.")
        staging.rename(destination)
    return tool


if __name__ == "__main__":
    try:
        print(install())
    except (OSError, RuntimeError, subprocess.CalledProcessError) as error:
        sys.exit(f"EastGuard installation failed. {error}")
