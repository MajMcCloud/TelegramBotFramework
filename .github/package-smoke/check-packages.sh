#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../.."
core_version="$(dotnet msbuild TelegramBotBase/TelegramBotBase.csproj -getProperty:PackageVersion)"
workspace="$(mktemp -d)"
trap 'rm -rf -- "$workspace"' EXIT

projects=(TelegramBotBase/TelegramBotBase.csproj TelegramBotBase.Extensions.*/*.csproj)
for project in "${projects[@]}"; do
    dotnet pack "$project" -c Release --no-build -o "$workspace/packages"
done

python3 - "$workspace" "$core_version" "${projects[@]}" <<'PY'
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile

workspace = Path(sys.argv[1])
core_version = sys.argv[2]
expected_ids = {Path(path).stem for path in sys.argv[3:]}

consumer = ET.fromstring('''<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup>
        <OutputType>Exe</OutputType>
        <TargetFramework>net10.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings>
    </PropertyGroup>
    <ItemGroup />
</Project>''')
references = consumer.find("ItemGroup")
packed_ids = set()

for package_path in sorted((workspace / "packages").glob("*.nupkg")):
    with ZipFile(package_path) as package:
        manifest_path = next(name for name in package.namelist() if name.endswith(".nuspec"))
        manifest = ET.fromstring(package.read(manifest_path)).find("{*}metadata")
        package_id = manifest.findtext("{*}id")
        version = manifest.findtext("{*}version")
        if package_id in packed_ids:
            raise SystemExit(f"Multiple packages built for {package_id}")
        packed_ids.add(package_id)

        assemblies = {name for name in package.namelist() if name.startswith("lib/") and name.endswith(".dll")}
        if assemblies != {f"lib/net10.0/{package_id}.dll"}:
            raise SystemExit(f"Unexpected runtime assemblies in {package_path.name}: {sorted(assemblies)}")
        if package_id == "TelegramBotBase":
            if version != core_version:
                raise SystemExit(f"Expected TelegramBotBase {core_version}, got {version}")
        else:
            core = manifest.find(".//{*}dependency[@id='TelegramBotBase']")
            if core is None or core.get("version") != core_version:
                raise SystemExit(f"{package_path.name} must depend on TelegramBotBase {core_version}")

        ET.SubElement(references, "PackageReference", Include=package_id, Version=f"[{version}]")

if packed_ids != expected_ids:
    raise SystemExit(f"Expected {sorted(expected_ids)}, found {sorted(packed_ids)}")

ET.indent(consumer)
ET.ElementTree(consumer).write(workspace / "PackageSmoke.csproj", encoding="utf-8")
PY

cp .github/package-smoke/{NuGet.Config,SmokeTest.cs} "$workspace/"
dotnet restore "$workspace/PackageSmoke.csproj" --configfile "$workspace/NuGet.Config" \
    --packages "$workspace/cache" -p:NuGetAuditMode=all -warnaserror:NU1901,NU1902,NU1903,NU1904
dotnet run --project "$workspace/PackageSmoke.csproj" -c Release --no-restore
