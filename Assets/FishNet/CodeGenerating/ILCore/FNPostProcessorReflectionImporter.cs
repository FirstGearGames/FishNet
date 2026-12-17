using MonoFN.Cecil;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace FishNet.CodeGenerating.ILCore
{
    internal class FNPostProcessorReflectionImporter : DefaultReflectionImporter
    {
        private const string k_SystemPrivateCoreLib = "System.Private.CoreLib";
        private const string k_SystemRuntime = "System.Runtime";
        private readonly AssemblyNameReference m_CorrectCorlib;
        private readonly Dictionary<string, AssemblyNameReference> m_DefiningAssemblies = new();

        public FNPostProcessorReflectionImporter(ModuleDefinition module) : base(module)
        {
            // System.Runtime: assemblies compiled against .NET 5+ reference packs (Unity 7 / CoreCLR) use it as their corlib.
            m_CorrectCorlib = module.AssemblyReferences.FirstOrDefault(a => a.Name == "mscorlib" || a.Name == "netstandard" || a.Name == "System.Runtime" || a.Name == k_SystemPrivateCoreLib);
        }

        public override AssemblyNameReference ImportReference(AssemblyName reference)
        {
            return m_CorrectCorlib != null && reference.Name == k_SystemPrivateCoreLib ? m_CorrectCorlib : base.ImportReference(reference);
        }

        /// <summary>
        /// .NET 5+ reference packs split the core library over many assemblies (List`1 lives in System.Collections,
        /// Action`2 in System.Runtime, ...), so a type coming from System.Private.CoreLib is scoped to the reference
        /// assembly that actually defines it. mscorlib / netstandard modules keep the single-corlib behaviour.
        /// </summary>
        protected override IMetadataScope ImportScope(Type type)
        {
            if (m_CorrectCorlib != null && m_CorrectCorlib.Name == k_SystemRuntime && type.Assembly.GetName().Name == k_SystemPrivateCoreLib)
            {
                AssemblyNameReference owner = FindDefiningReferenceAssembly(type);
                if (owner != null)
                    return owner;
            }

            return base.ImportScope(type);
        }

        private AssemblyNameReference FindDefiningReferenceAssembly(Type type)
        {
            Type top = type;
            while (top.IsNested)
                top = top.DeclaringType;

            string ns = top.Namespace ?? string.Empty;
            string key = $"{ns}.{top.Name}";
            if (m_DefiningAssemblies.TryGetValue(key, out AssemblyNameReference cached))
                return cached;

            AssemblyNameReference result = null;
            IAssemblyResolver resolver = module.AssemblyResolver;
            foreach (string candidate in CandidateReferenceAssemblies(resolver))
            {
                AssemblyDefinition asm;
                try
                {
                    asm = resolver.Resolve(new(candidate, new()));
                }
                catch
                {
                    continue;
                }

                if (asm?.MainModule.GetType(ns, top.Name) == null)
                    continue;

                result = module.AssemblyReferences.FirstOrDefault(a => a.Name == asm.Name.Name);
                if (result == null)
                {
                    result = new(asm.Name.Name, asm.Name.Version)
                    {
                        PublicKeyToken = asm.Name.PublicKeyToken,
                        Culture = asm.Name.Culture
                    };
                    module.AssemblyReferences.Add(result);
                }
                break;
            }

            m_DefiningAssemblies[key] = result;
            return result;
        }

        private IEnumerable<string> CandidateReferenceAssemblies(IAssemblyResolver resolver)
        {
            yield return k_SystemRuntime;
            yield return "System.Collections";
            foreach (AssemblyNameReference reference in module.AssemblyReferences.ToArray())
                yield return reference.Name;

            // Every other assembly of the reference pack (the folder that holds System.Runtime.dll).
            if (resolver is FNPostProcessorAssemblyResolver fnResolver)
            {
                string runtimePath = fnResolver.ReferencePaths.FirstOrDefault(p => Path.GetFileName(p) == $"{k_SystemRuntime}.dll");
                if (runtimePath != null)
                {
                    string packDir = Path.GetDirectoryName(runtimePath);
                    foreach (string path in fnResolver.ReferencePaths)
                    {
                        if (Path.GetDirectoryName(path) == packDir)
                            yield return Path.GetFileNameWithoutExtension(path);
                    }
                }
            }
        }
    }
}