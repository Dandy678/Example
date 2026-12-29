#!/usr/bin/env bash
# Needs: Managed.zip and ModMenu.cs in the same folder
set -e
rm -rf work && mkdir -p work/mod work/patch work/Managed
unzip -q Managed.zip -d work/Managed
M="$(dirname "$(find "$PWD/work/Managed" -name Assembly-CSharp.dll | head -1)")"
[ -f "$M/Assembly-CSharp.dll" ] || { echo "Assembly-CSharp.dll not found in Managed.zip"; exit 1; }
cp ModMenu.cs work/mod/

cat > work/mod/ModMenu.csproj <<XML
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <DisableImplicitFrameworkReferences>true</DisableImplicitFrameworkReferences>
    <NoStdLib>true</NoStdLib>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="$M/*.dll" />
  </ItemGroup>
</Project>
XML

cat > work/patch/patch.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <RollForward>Major</RollForward>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Mono.Cecil" Version="0.11.5" />
  </ItemGroup>
</Project>
XML

cat > work/patch/Program.cs <<'CS'
using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class P
{
    static void Main(string[] a)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(a[1]);
        var asm = AssemblyDefinition.ReadAssembly(a[0], new ReaderParameters { AssemblyResolver = resolver, InMemory = true });
        var mod = asm.MainModule;
        var player = mod.Types.First(t => t.Name == "PlayerScript");
        var menu = mod.Types.First(t => t.Name == "ModMenu");
        var start = player.Methods.First(m => m.Name == "Start");

        var core = resolver.Resolve(mod.AssemblyReferences.First(r => r.Name.StartsWith("UnityEngine"))).MainModule;
        var component = core.GetType("UnityEngine.Component") ??
            resolver.Resolve(new AssemblyNameReference("UnityEngine.CoreModule", new Version())).MainModule.GetType("UnityEngine.Component");
        var getGo = component.Methods.First(m => m.Name == "get_gameObject");
        var go = component.Module.GetType("UnityEngine.GameObject");
        var add = go.Methods.First(m => m.Name == "AddComponent" && m.HasGenericParameters);
        var generic = new GenericInstanceMethod(mod.ImportReference(add));
        generic.GenericArguments.Add(menu);

        var il = start.Body.GetILProcessor();
        var first = start.Body.Instructions[0];
        il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
        il.InsertBefore(first, il.Create(OpCodes.Call, mod.ImportReference(getGo)));
        il.InsertBefore(first, il.Create(OpCodes.Callvirt, generic));
        il.InsertBefore(first, il.Create(OpCodes.Pop));
        asm.Write(a[2]);
    }
}
CS

echo "== Compiling mod menu"
dotnet build work/mod -c Release -o work/modout

echo "== Merging"
dotnet tool install dotnet-ilrepack --tool-path work/tools
DOTNET_ROLL_FORWARD=Major work/tools/ilrepack /lib:"$M" /out:work/merged.dll "$M/Assembly-CSharp.dll" work/modout/ModMenu.dll

echo "== Patching"
mkdir -p output
dotnet run --project work/patch -- work/merged.dll "$M" "$PWD/output/Assembly-CSharp.dll"
echo "DONE: download output/Assembly-CSharp.dll"
