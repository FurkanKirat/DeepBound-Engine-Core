/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepbound.Engine.IO;
using Deepbound.Game.Constants.Paths;
using Deepbound.Game.Editor.ClassBuilding;
using Deepbound.Game.Features.Common.Configs;
using Deepbound.Game.Services.Debug;
using Deepbound.Game.Services.IO.Utils;
using UnityEditor;

namespace Deepbound.Game.Editor.Ecs
{
    /// <summary>
    /// Synchronizes the Config Database with the code-base by generating a static registry map.
    /// It automatically discovers all IComponentConfig implementations and maps them to their 
    /// respective string IDs, enabling data-driven entity instantiation.
    /// </summary>
    public static class ConfigRegistryGenerator
    {
        /// <summary>
        /// Scans all assemblies for component configurations and generates a central Dictionary 'Map'.
        /// This registry allows the engine to resolve JSON-based entity data into concrete component types at runtime.
        /// </summary>
        public static void GenerateRegistry()
        {
            var targetPath = new GamePath(ProjectPaths.ScriptsPath,"Generated/Ecs/ConfigTypeRegistry.cs");
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            var configTypes = assemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(IComponentConfig).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
                .ToList();

            var classBuilder = new ClassBuilder(targetPath);

            var dictEntries = new List<DictionaryEntry>();
            foreach (var type in configTypes)
            {
                dictEntries.Add(new DictionaryEntry
                {
                    Key = type.Name.Replace("Config", ""),
                    Value = $"new {type.Name}()"
                });
                classBuilder.WithUsing(type.Namespace);
            }
            var dictionaryConfig = new MemberConfig
            {
                MemberName = "Map",
                TypeDescriptor = new DictionaryTypeDescriptor(TypeDescriptors.String, TypeDescriptors.FuncTypeDescriptor(typeof(IComponentConfig))),
                Kind = MemberConfig.MemberKind.Dictionary,
                Entries = dictEntries
            };
            string content = classBuilder
                .WithMember(dictionaryConfig)
                .Build();
            
            if (!File.Exists(targetPath.AbsolutePath) || File.ReadAllText(targetPath.AbsolutePath) != content)
            {
                FileUtils.SaveText(targetPath.AbsolutePath, content);
                AssetDatabase.Refresh();
                GameLogger.Debug($"Config Registry is updated: {configTypes.Count} config found.", nameof(ConfigRegistryGenerator));
            }
        }
    }
}