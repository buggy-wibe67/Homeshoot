#!/usr/bin/env bash
# Vérification HORS Unity (prérequis : .NET SDK 8, accès à nuget.org pour NUnit).
#  1. Compile le code du jeu contre des stubs reprenant les signatures documentées de Unity et Meta,
#     en respectant le découpage des assemblies (HomeShoot.Runtime ne voit pas le code Quest).
#  2. Exécute les tests NUnit de Assets/HomeShoot/Tests/EditMode (logique pure : géométrie, grille,
#     chemins, apparitions, vagues, score…) avec une implémentation réelle des maths Unity.
# Cela ne prouve PAS que le projet compile dans Unity ni qu'il fonctionne sur casque.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
A="$ROOT/Assets/HomeShoot"
WORK="${WORK:-$(mktemp -d)}"
mkdir -p "$WORK"

proj() { # nom, defines, includes(xml), refs(xml), extra(xml), sdk-props
  local name="$1" defs="$2" inc="$3" refs="$4" extra="${5:-}" fw="${6:-netstandard2.1}"
  mkdir -p "$WORK/$name"
  cat > "$WORK/$name/$name.csproj" <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>$fw</TargetFramework><LangVersion>9.0</LangVersion><Nullable>disable</Nullable>
  <EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>$defs</DefineConstants>
  <NoWarn>CS0626;CS1998;CS0618</NoWarn><TreatWarningsAsErrors>false</TreatWarningsAsErrors><IsPackable>false</IsPackable></PropertyGroup>
  <ItemGroup>$inc</ItemGroup>
  <ItemGroup>$refs</ItemGroup>
  $extra
</Project>
XML
}

variant() { # suffixe, defines communs
  local s="$1" d="$2"
  proj "Stubs$s" "$d" "<Compile Include=\"$HERE/UnityStubs.cs\" /><Compile Include=\"$HERE/MetaStubs.cs\" /><Compile Include=\"$HERE/EditorStubs.cs\" />" ""
  proj "Runtime$s" "$d" "<Compile Include=\"$A/Runtime/**/*.cs\" />" "<ProjectReference Include=\"../Stubs$s/Stubs$s.csproj\" />"
  proj "Quest$s" "$d" "<Compile Include=\"$A/Quest/**/*.cs\" />" "<ProjectReference Include=\"../Stubs$s/Stubs$s.csproj\" /><ProjectReference Include=\"../Runtime$s/Runtime$s.csproj\" />"
  # HomeShootSetup.cs dépend de URP et XR Management (paquets réels) : vérifié seulement dans Unity.
  proj "Editor$s" "$d;UNITY_EDITOR" "<Compile Include=\"$A/Editor/**/*.cs\" Exclude=\"$A/Editor/HomeShootSetup.cs\" />" "<ProjectReference Include=\"../Stubs$s/Stubs$s.csproj\" /><ProjectReference Include=\"../Runtime$s/Runtime$s.csproj\" /><ProjectReference Include=\"../Quest$s/Quest$s.csproj\" />"
  echo "== Compilation [$d]"
  for p in Runtime Quest Editor; do dotnet build "$WORK/$p$s/$p$s.csproj" -nologo -v q -clp:NoSummary 2>&1 | grep -E "error|warning CS" | sed "s|$ROOT/||; s| \[.*||" | sort -u || true; done
  for p in Runtime Quest Editor; do dotnet build "$WORK/$p$s/$p$s.csproj" -nologo -v q > /dev/null 2>&1 || { echo "ÉCHEC : $p [$d]"; exit 1; }; done
  echo "   OK"
}

variant "_meta" "HOMESHOOT_META;UNITY_ANDROID;HOMESHOOT_INPUT_SYSTEM"
variant "_sansmeta" "UNITY_ANDROID;HOMESHOOT_INPUT_SYSTEM"
variant "_legacyinput" "HOMESHOOT_META"

echo "== Tests EditMode (NUnit, hors Unity)"
proj "Tests" "UNITY_INCLUDE_TESTS" "<Compile Include=\"$A/Tests/EditMode/**/*.cs\" />" \
  "<ProjectReference Include=\"../Stubs_meta/Stubs_meta.csproj\" /><ProjectReference Include=\"../Runtime_meta/Runtime_meta.csproj\" />
   <PackageReference Include=\"Microsoft.NET.Test.Sdk\" Version=\"17.11.1\" /><PackageReference Include=\"NUnit\" Version=\"3.14.0\" /><PackageReference Include=\"NUnit3TestAdapter\" Version=\"4.6.0\" />" "" "net8.0"
dotnet test "$WORK/Tests/Tests.csproj" -nologo -v q --logger "console;verbosity=minimal" 2>&1 | grep -vE "^\s*$|Build started|Determining|Restored|warning NU" | tail -40
