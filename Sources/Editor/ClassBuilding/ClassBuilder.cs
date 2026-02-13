/*
 * [TECHNICAL SHOWCASE - DEEPBOUND ENGINE]
 * This file is part of the core architecture of DeepBound, a high-performance 2D Sandbox Engine.
 * * Key Features: Data-Oriented Design, Zero-Allocation Systems, and Automated Tooling.
 * Note: Some internal optimizations and proprietary dependencies have been omitted for
 * demonstration purposes. Full source resides in a private commercial repository.
 */

using System;
using System.Collections.Generic;
using System.Text;
using Deepbound.Engine.IO;
using Deepbound.Game.Core;
using Deepbound.Game.Editor.Utils;
using Deepbound.Game.Services.IO.Utils;
using UnityEditor;

namespace Deepbound.Game.Editor.ClassBuilding
{
    /// <summary>
    /// A robust Fluent API for programmatic C# code generation within the Unity Editor.
    /// Used by Source Generators to automate the creation of serialization registries, 
    /// constants, and component savers, ensuring type-safety and reducing manual boilerplate.
    /// </summary>
    public sealed class ClassBuilder
    {
        private readonly StringBuilder _builder = new();
        private readonly HashSet<string> _imports = new();
        private readonly List<Type> _inherits = new();
        private readonly List<MemberConfig> _members = new();
        private readonly List<MethodInfo> _methods = new();
        
        public string NamespaceName { get; private set; }
        public string ClassName { get; }
        public string ClassPath { get; }
        
        private int _currentIndent;
        private ClassModifiers _modifiers = ClassModifiers.Public | ClassModifiers.Static;
        
        public ClassBuilder(GamePath path)
        {
            ClassName = NamespaceGeneratorUtils.GetClassNameFromPath(path);
            NamespaceName = NamespaceGeneratorUtils.CalculateNamespace<GameRoot>(path);
            ClassPath = path.AbsolutePath;
        }
        
        // ==================== BUILDER METHODS ====================


        /// <summary>
        /// Sets the namespace and returns the builder for method chaining.
        /// </summary>
        public ClassBuilder WithNamespace(string ns)
        {
            NamespaceName = ns;
            return this;
        }
        /// <summary>
        /// Set class modifiers (public, static, partial, etc.)
        /// </summary>
        public ClassBuilder WithModifiers(ClassModifiers modifiers)
        {
            _modifiers = modifiers;
            return this;
        }
        
        /// <summary>
        /// Make class partial
        /// </summary>
        public ClassBuilder AsPartial()
        {
            _modifiers |= ClassModifiers.Partial;
            return this;
        }
        
        /// <summary>
        /// Make class non-static (removes Static flag)
        /// </summary>
        public ClassBuilder AsNonStatic()
        {
            _modifiers &= ~ClassModifiers.Static;
            return this;
        }
        
        /// <summary>
        /// Add base class or interface
        /// </summary>
        public ClassBuilder Inherits<T>()
        {
            _inherits.Add(typeof(T));
            return this;
        }
        
        /// <summary>
        /// Add multiple base classes/interfaces
        /// </summary>
        public ClassBuilder Inherits(params Type[] types)
        {
            _inherits.AddRange(types);
            return this;
        }
        
        /// <summary>
        /// Add a using statement
        /// </summary>
        public ClassBuilder WithUsing(string @namespace)
        {
            AddImport(@namespace);
            return this;
        }
        
        /// <summary>
        /// Add a using statement
        /// </summary>
        public ClassBuilder WithUsing<T>()
        {
            AddImport(typeof(T).Namespace);
            return this;
        }
        
        /// <summary>
        /// Add a using statement
        /// </summary>
        public ClassBuilder WithUsing(Type type)
        {
            AddImport(type.Namespace);
            return this;
        }

        
        
        /// <summary>
        /// Add multiple using statements
        /// </summary>
        public ClassBuilder WithUsings(params string[] namespaces)
        {
            foreach (var ns in namespaces)
            {
                AddImport(ns);
            }
            return this;
        }
        
        /// <summary>
        /// Add a member (field, collection, dictionary)
        /// </summary>
        public ClassBuilder WithMember(MemberConfig config)
        {
            _members.Add(config);
            return this;
        }
        
        /// <summary>
        /// Add a comment line
        /// </summary>
        public ClassBuilder WithComment(string comment)
        {
            // Store comments as special members or handle separately
            return this;
        }
        /// <summary>
        /// Add a method with simple string body
        /// </summary>
        public ClassBuilder WithMethod(
            string name, 
            string body, 
            string returnType = "void",
            string parameters = "",
            MethodModifiers modifiers = MethodModifiers.Public | MethodModifiers.Static)
        {
            var method = new MethodInfo
            {
                Name = name,
                Body = body,
                ReturnType = returnType,
                Parameters = parameters,
                Modifiers = modifiers
            };
        
            _methods.Add(method);
            return this;
        }
        
        private void AddMethod(MethodInfo method)
        {
            // Build signature
            var signature = BuildMethodSignature(method);
            AddLine(signature);
            AddLine("{");
            _currentIndent++;
        
            // Body
            foreach (var line in method.Body.Split('\n'))
            {
                var trimmed = line.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    AddLine(trimmed);
                }
            }
        
            _currentIndent--;
            AddLine("}");
        }
        
        private string BuildMethodSignature(MethodInfo method)
        {
            var parts = new List<string>();
            var m = method.Modifiers;
        
            // Access modifier
            if (m.HasFlag(MethodModifiers.Public)) parts.Add("public");
            else if (m.HasFlag(MethodModifiers.Private)) parts.Add("private");
            else if (m.HasFlag(MethodModifiers.Protected)) parts.Add("protected");
            else if (m.HasFlag(MethodModifiers.Internal)) parts.Add("internal");
        
            // Other modifiers
            if (m.HasFlag(MethodModifiers.Static)) parts.Add("static");
            if (m.HasFlag(MethodModifiers.Virtual)) parts.Add("virtual");
            if (m.HasFlag(MethodModifiers.Override)) parts.Add("override");
            if (m.HasFlag(MethodModifiers.Abstract)) parts.Add("abstract");
            if (m.HasFlag(MethodModifiers.Sealed)) parts.Add("sealed");
            if (m.HasFlag(MethodModifiers.Async)) parts.Add("async");
            if (m.HasFlag(MethodModifiers.Partial)) parts.Add("partial");
        
            // Return type and name
            parts.Add(method.ReturnType);
            parts.Add($"{method.Name}({method.Parameters})");
        
            return string.Join(" ", parts);
        }

        
        // ==================== BUILD METHODS ====================
        
        /// <summary>
        /// Build and return the class as string (without saving)
        /// </summary>
        public string Build()
        {
            BuildClass();
            return ToString();
        }
        
        /// <summary>
        /// Build and save the class to file
        /// </summary>
        public void BuildAndSave()
        {
            BuildClass();
            SaveToFile();
        }
        
        private void BuildClass()
        {
            // Start namespace
            AddLine($"namespace {NamespaceName}");
            AddLine("{");
            _currentIndent++;
            
            // Build class declaration
            var classDeclaration = BuildClassDeclaration();
            
            if (_inherits.Count > 0)
            {
                string inheritStr = BuildInheritanceList();
                AddLine($"{classDeclaration} : {inheritStr}");
            }
            else
            {
                AddLine(classDeclaration);
            }
            
            AddLine("{");
            _currentIndent++;
            
            // Add all members
            foreach (var member in _members)
            {
                AddMember(member);
            }
            
            if (_members.Count > 0 && _methods.Count > 0)
            {
                AddLine("");
            }
            
            foreach (var method in _methods)
            {
                AddMethod(method);
            
                if (method != _methods[^1])
                {
                    AddLine("");
                }
            }
            
            // End class
            _currentIndent--;
            AddLine("}");
            _currentIndent--;
            AddLine("}");
            
            // Add header
            // Using StringBuilder for efficient string concatenation during large file generation.
            // Imports are dynamically inserted at the start of the buffer after the build process.
            _builder.Insert(0, "//THIS FILE WAS AUTOMATICALLY GENERATED. DO NOT MODIFY IT MANUALLY.\n");
        }
        
        // ==================== PRIVATE HELPERS ====================
        
        private string BuildClassDeclaration()
        {
            var parts = new List<string>();
            
            if (_modifiers.HasFlag(ClassModifiers.Public)) parts.Add("public");
            else if (_modifiers.HasFlag(ClassModifiers.Internal)) parts.Add("internal");
            else if (_modifiers.HasFlag(ClassModifiers.Private)) parts.Add("private");
            else if (_modifiers.HasFlag(ClassModifiers.Protected)) parts.Add("protected");
            
            if (_modifiers.HasFlag(ClassModifiers.Static)) parts.Add("static");
            if (_modifiers.HasFlag(ClassModifiers.Abstract)) parts.Add("abstract");
            if (_modifiers.HasFlag(ClassModifiers.Sealed)) parts.Add("sealed");
            if (_modifiers.HasFlag(ClassModifiers.Partial)) parts.Add("partial");
            
            parts.Add("class");
            parts.Add(ClassName);
            
            return string.Join(" ", parts);
        }
        
        private string BuildInheritanceList()
        {
            var inheritParts = new List<string>();
            
            foreach (var inherit in _inherits)
            {
                if (!string.IsNullOrEmpty(inherit.Namespace))
                {
                    AddImport(inherit.Namespace);
                }
                inheritParts.Add(GetTypeName(inherit));
            }
            
            return string.Join(", ", inheritParts);
        }
        
        /// <summary>
        /// Recursively resolves type names and automatically registers required namespaces 
        /// for generic arguments.
        /// </summary>
        private string GetTypeName(Type type)
        {
            if (!type.IsGenericType)
            {
                return type.Name;
            }

            var genericTypeName = type.Name.Split('`')[0];
            var genericArgs = type.GetGenericArguments();
        
            var argNames = new List<string>();
            foreach (var arg in genericArgs)
            {
                argNames.Add(GetTypeName(arg));
            
                if (!string.IsNullOrEmpty(arg.Namespace))
                {
                    AddImport(arg.Namespace);
                }
            }
        
            return $"{genericTypeName}<{string.Join(", ", argNames)}>";
        }
        
        private void AddMember(MemberConfig config)
        {
            AddImports(config.TypeDescriptor.RequiredUsings);
            
            switch (config.Kind)
            {
                case MemberConfig.MemberKind.Field:
                    AddField(config);
                    break;
                case MemberConfig.MemberKind.Collection:
                    AddCollection(config);
                    break;
                case MemberConfig.MemberKind.Dictionary:
                    AddDictionary(config);
                    break;
            }
        }

        private void AddField(MemberConfig config)
        {
            var finalValue = config.ValueMode == MemberConfig.MemberValueMode.Literal
                ? config.TypeDescriptor.FormatValueLiteral(config.Value)
                : config.Value;
            
            string declaration = config.TypeDescriptor.CanBeConst ? "const" : "static readonly";
            AddLine($"public {declaration} {config.TypeDescriptor.TypeName} {config.MemberName} = {finalValue};");
        }

        private void AddCollection(MemberConfig config)
        {
            var descriptor = config.TypeDescriptor;
            var elementType = CollectionTypeDescriptorFactory.GetElementType(descriptor);
            
            AddLine($"public static readonly {descriptor.TypeName} {config.MemberName} = {descriptor.GetInitializer()}");
            AddLine("{");
            _currentIndent++;
            
            foreach (var element in config.Elements)
            {
                var finalValue = element.ValueMode == MemberConfig.MemberValueMode.Literal
                    ? elementType.FormatValueLiteral(element.Value)
                    : element.Value;
                AddLine($"{finalValue},");
            }
            
            _currentIndent--;
            AddLine("};");
        }
        
        private void AddDictionary(MemberConfig config)
        {
            if (config.TypeDescriptor is not DictionaryTypeDescriptor dictDesc)
                throw new ArgumentException("Dictionary member must use DictionaryTypeDescriptor");
            
            AddLine($"public static readonly {dictDesc.TypeName} {config.MemberName} = new()");
            AddLine("{");
            _currentIndent++;
            
            foreach (var entry in config.Entries)
            {
                var key = entry.KeyMode == MemberConfig.MemberValueMode.Literal
                    ? dictDesc.KeyType.FormatValueLiteral(entry.Key)
                    : entry.Key;
                
                var value = entry.MemberValueMode == MemberConfig.MemberValueMode.Literal
                    ? dictDesc.ValueType.FormatValueLiteral(entry.Value)
                    : entry.Value;
                
                AddLine($"{{ {key}, {value} }},");
            }
            
            _currentIndent--;
            AddLine("};");
        }
        
        private void SaveToFile()
        {
            FileUtils.SaveText(ClassPath, ToString());
            AssetDatabase.Refresh();
        }

        private void AddImports(IEnumerable<string> imports)
        {
            foreach (var import in imports)
            {
                AddImport(import);
            }
        }

        private void AddImport(string import)
        {
            if (!_imports.Add(import)) return;
            _builder.Insert(0,$"using {import};\n");
        }
        
        private string Indent()
        {
            return new string('\t', _currentIndent);
        }

        /// <summary>
        /// Manages scope indentation levels to ensure the generated source code 
        /// adheres to standard C# formatting conventions.
        /// </summary>
        private void AddLine(string line)
        {
            _builder.AppendLine($"{Indent()}{line}");
        }
        
        public override string ToString() => _builder.ToString();
        
        private class MethodInfo
        {
            public string Name { get; set; }
            public string Body { get; set; }
            public string ReturnType { get; set; }
            public string Parameters { get; set; }
            public MethodModifiers Modifiers { get; set; }
        }
    }
}