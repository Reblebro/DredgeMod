using System;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Linq;
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: RetailApi <local DREDGE managed assembly> <built mod DLL>");
    return 2;
}
using var original = new PEReader(File.OpenRead(args[0]));
using var mod = new PEReader(File.OpenRead(args[1]));
var game = original.GetMetadataReader();
var probe = mod.GetMetadataReader();
var types=game.TypeDefinitions
  .Select(h=>game.GetTypeDefinition(h)).ToLookup(t=>game.GetString(t.Name));
var results=new System.Collections.Generic.SortedSet<string>();
foreach (var handle in probe.MemberReferences){
 var m=probe.GetMemberReference(handle);
 if(m.Parent.Kind!=HandleKind.TypeReference) continue;
 var tref=probe.GetTypeReference((TypeReferenceHandle)m.Parent);
 var scope=tref.ResolutionScope;
 while(scope.Kind==HandleKind.TypeReference)scope=probe.GetTypeReference((TypeReferenceHandle)scope).ResolutionScope;
 if(scope.Kind!=HandleKind.AssemblyReference || probe.GetString(probe.GetAssemblyReference((AssemblyReferenceHandle)scope).Name)!="Assembly-CSharp")continue;
 var tn=probe.GetString(tref.Name);var mn=probe.GetString(m.Name);
 var fields=types[tn].SelectMany(t=>t.GetFields()).Select(game.GetFieldDefinition).Where(f=>game.GetString(f.Name)==mn).ToArray();
 var methods=types[tn].SelectMany(t=>t.GetMethods()).Select(game.GetMethodDefinition).Where(f=>game.GetString(f.Name)==mn).ToArray();
 if(m.GetKind()==MemberReferenceKind.Field && fields.Length>0 && fields.All(f=>(f.Attributes&FieldAttributes.FieldAccessMask)!=FieldAttributes.Public))
   results.Add($"Nonpublic field: {tn}.{mn}");
 if(m.GetKind()==MemberReferenceKind.Method && methods.Length>0 && methods.All(f=>(f.Attributes&MethodAttributes.MemberAccessMask)!=MethodAttributes.Public))
   results.Add($"Nonpublic method: {tn}.{mn}");
}
foreach(string line in results) Console.WriteLine(line);
Console.WriteLine($"{results.Count} direct nonpublic retail references");
return results.Count == 0 ? 0 : 1;
