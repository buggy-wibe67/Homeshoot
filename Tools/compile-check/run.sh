#!/usr/bin/env bash
# Vérification de compilation HORS Unity, contre des stubs minimaux (Stubs.cs, EditorStubs.cs)
# qui reprennent les signatures relevées dans la documentation Meta/Unity.
# Cela détecte les fautes de syntaxe et de typage de NOTRE code, mais ne prouve pas que les
# vraies API Unity/Meta correspondent : seule une compilation dans l'éditeur Unity le prouve.
# Prérequis : .NET SDK 8.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
run() {
  local name="$1" defs="$2" editor="$3" extra=""
  mkdir -p "$WORK/$name"
  if [ "$editor" = 1 ]; then
    extra="<Compile Include=\"$ROOT/Assets/HomeShoot/Editor/**/*.cs\" /><Compile Include=\"$HERE/EditorStubs.cs\" />"
  fi
  cat > "$WORK/$name/check.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion>
  <EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>$defs</DefineConstants><NoWarn>CS0626</NoWarn></PropertyGroup>
  <ItemGroup><Compile Include="$ROOT/Assets/HomeShoot/Scripts/**/*.cs" /><Compile Include="$HERE/Stubs.cs" />$extra</ItemGroup>
</Project>
XML
  echo "== $name ($defs)"
  dotnet build "$WORK/$name/check.csproj" -nologo -v q
}
run device "HOMESHOOT_META;UNITY_ANDROID" 0
run editor "HOMESHOOT_META;UNITY_EDITOR;UNITY_ANDROID" 1
run sans-paquets-meta "UNITY_EDITOR;UNITY_ANDROID" 1
