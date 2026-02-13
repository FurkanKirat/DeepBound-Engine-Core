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
using System.Reflection;
using System.Text;
using Deepbound.Engine.ECS;
using Deepbound.Engine.IO;
using Deepbound.Game.Constants.Paths;
using Deepbound.Game.Editor.ClassBuilding;
using Deepbound.Game.Editor.Ecs.Deepbound.Game.Editor.Ecs;
using Deepbound.Game.Features.Combat.Components;
using Deepbound.Game.Features.Save;
using Deepbound.Game.Features.Save.Attributes;

namespace Deepbound.Game.Editor.Ecs
{
    /// <summary>
    /// Automated Source Generator that scans the assembly for ECS Components marked with
    /// [AutoSave] or [CustomSave] attributes and generates high-performance binary saver classes.
    /// This eliminates manual serialization boilerplate and prevents human error during save/load cycles.
    /// </summary>
    public static class ComponentSaverGenerator
    {
        public static void GenerateAll()
        {
            var types = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .ToArray();

            GenerateSavers(
                types,
                typeof(CustomSave),
                generateSerializationMethods: false
            );

            GenerateSavers(
                types,
                typeof(AutoSave),
                generateSerializationMethods: true
            );
        }

        /// <summary>
        /// Generates a concrete saver class for a specific component.
        /// It programmatically constructs a class that inherits from BaseComponentSaver<T>.
        /// </summary>
        private static void GenerateSavers(
            Type[] types,
            Type attributeType,
            bool generateSerializationMethods)
        {
            var components = types
                .Where(t => typeof(IComponent).IsAssignableFrom(t) &&
                           !t.IsInterface &&
                           !t.IsAbstract &&
                           t.CustomAttributes.Any(ca => ca.AttributeType == attributeType))
                .ToList();

            foreach (var component in components)
            {
                GenerateSaver(component, generateSerializationMethods);
            }
        }

        private static void GenerateSaver(Type componentType, bool generateSerializationMethods)
        {
            var genericSaver = typeof(BaseComponentSaver<>).MakeGenericType(componentType);
            var path = new GamePath(
                ProjectPaths.ScriptsPath,
                $"Generated/Ecs/ComponentSavers/{componentType.Name.Replace("Component", "Saver")}.cs"
            );

            var classBuilder = new ClassBuilder(path)
                .WithNamespace(componentType.Namespace.Replace("Components", "Save"))
                .WithModifiers(ClassModifiers.Public | ClassModifiers.Sealed)
                .Inherits(genericSaver);

            if (generateSerializationMethods)
            {
                classBuilder.WithModifiers(ClassModifiers.Public | ClassModifiers.Sealed);
                AddSerializationMethods(classBuilder, componentType);
            }
            else
            {
                classBuilder.WithModifiers(ClassModifiers.Public | ClassModifiers.Sealed | ClassModifiers.Partial);
            }

            classBuilder.BuildAndSave();
        }

        /// <summary>
        /// Scans component fields/properties and generates explicit BinaryWriter/BinaryReader calls.
        /// Handles special cases like [EntityReference] by performing ID-to-Entity resolution via idMap.
        /// </summary>
        private static void AddSerializationMethods(ClassBuilder classBuilder, Type componentType)
        {
            var serializeBodyBuilder = new StringBuilder();
            var deserializeBodyBuilder = new StringBuilder();

            // Fields
            var fields = componentType.GetFields()
                .Where(f => !HasSaveIgnoreAttribute(f));
            
            AddSerializationCode(fields, serializeBodyBuilder, deserializeBodyBuilder, classBuilder);

            // Properties
            var properties = componentType.GetProperties()
                .Where(p => p.CanWrite && !HasSaveIgnoreAttribute(p));
            
            AddSerializationCode(properties, serializeBodyBuilder, deserializeBodyBuilder, classBuilder);

            // Add usings
            classBuilder
                .WithUsing(componentType.Namespace)
                .WithUsing<BinaryWriter>()
                .WithUsing<BinaryReader>()
                .WithUsing<Dictionary<int,int>>()
                .WithUsing(typeof(BinaryIOExtensions));

            // Add methods
            classBuilder
                .WithMethod(
                    name: BaseComponentSaver<HealthComponent>.SerializeMethodName,
                    body: serializeBodyBuilder.ToString(),
                    returnType: "void",
                    parameters: $"ref {componentType.Name} component, {nameof(BinaryWriter)} writer",
                    modifiers: MethodModifiers.Protected | MethodModifiers.Override
                )
                .WithMethod(
                    name: BaseComponentSaver<HealthComponent>.DeserializeMethodName,
                    body: deserializeBodyBuilder.ToString(),
                    returnType: "void",
                    parameters: $"ref {componentType.Name} component, {nameof(BinaryReader)} reader, Dictionary<int,int> idMap",
                    modifiers: MethodModifiers.Protected | MethodModifiers.Override
                );
        }

        private static void AddSerializationCode(
            IEnumerable<MemberInfo> members,
            StringBuilder serializeBuilder,
            StringBuilder deserializeBuilder,
            ClassBuilder classBuilder)
        {
            foreach (var member in members)
            {
                var memberType = GetMemberType(member);
                var memberName = member.Name;

                
                serializeBuilder.AppendLine(
                    $"writer.Write({EcsSaveGeneratorHelper.GetWriteExpression(memberType, memberName)});"
                );
                
                if (member.CustomAttributes.Any(a => a.AttributeType == typeof(EntityReference)))
                {
                    deserializeBuilder.AppendLine(
                        $"component.{memberName} = idMap.GetValueOrDefault({EcsSaveGeneratorHelper.GetReadExpression(memberType, "reader")}, -1);"
                    );
                }
                else
                {
                    deserializeBuilder.AppendLine(
                        $"component.{memberName} = {EcsSaveGeneratorHelper.GetReadExpression(memberType, "reader")};"
                    );
                }
                
                
                classBuilder.WithUsing(memberType);
            }
        }

        private static Type GetMemberType(MemberInfo member)
        {
            return member switch
            {
                FieldInfo field => field.FieldType,
                PropertyInfo property => property.PropertyType,
                _ => throw new ArgumentException($"Unsupported member type: {member.GetType()}")
            };
        }

        private static bool HasSaveIgnoreAttribute(MemberInfo member)
        {
            return member.CustomAttributes.Any(ca => ca.AttributeType == typeof(SaveIgnore));
        }
    }
}