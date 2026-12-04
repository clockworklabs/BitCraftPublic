using System;
using System.CodeDom;
using System.CodeDom.Compiler;
using System.IO;
using Microsoft.CSharp;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    public class CodeGenerator
    {
        private string ProvidersPath { get; }
        private string EditorsPath { get; }

        public CodeGenerator(string providersPath, string editorsPath)
        {
            ProvidersPath = providersPath;
            EditorsPath = editorsPath;
        }

        public void Generate(Type type)
        {
            if (type == null)
            {
                return;
            }

            var providerUnit = GenerateProvider(type);
            var editorUnit = GenerateProviderEditor(type);

            GenerateCsFile(ProvidersPath, providerUnit);
            GenerateCsFile(EditorsPath, editorUnit);
        }

        private static CodeCompileUnit GenerateProvider(Type type)
        {
            var className = $"{type.Name}Provider";

            var compileUnit = CreateCompileUnit();
            var codeNamespace = AddNamespace(compileUnit);
            var codeClass = AddClass(className, codeNamespace);
            AddBaseType(codeClass, type);
            AddBaseType(codeClass, typeof(IPlatformProvider<MonoBehaviour>), type);

            var field = AddField(codeClass, type.MakeArrayType(), "targets", MemberAttributes.Private);
            AddAnnotation(field, typeof(SerializeField));
            AddFieldGetter(codeClass, field, "Targets", MemberAttributes.Public);

            return compileUnit;
        }

        private static CodeCompileUnit GenerateProviderEditor(Type type)
        {
            var className = $"{type.Name}ProviderEditor";

            var compileUnit = CreateCompileUnit();
            var codeNamespace = AddNamespace(compileUnit);
            var codeClass = AddClass(className, codeNamespace);
            AddAnnotationWithType(codeClass, typeof(CustomEditor), $"{type.Name}Provider");
            AddBaseType(codeClass, typeof(PlatformProviderEditor));

            return compileUnit;
        }

        private static CodeCompileUnit CreateCompileUnit()
        {
            return new CodeCompileUnit();
        }

        private static CodeNamespace AddNamespace(CodeCompileUnit compileUnit)
        {
            var codeNamespace = new CodeNamespace("BitCraft.Multiplatform.Providers");
            compileUnit.Namespaces.Add(codeNamespace);

            return codeNamespace;
        }

        private static CodeTypeDeclaration AddClass(string name, CodeNamespace codeNamespace)
        {
            var codeClass = new CodeTypeDeclaration(name);
            codeNamespace.Types.Add(codeClass);

            return codeClass;
        }

        private static void AddBaseType(CodeTypeDeclaration codeClass, Type parentType)
        {
            AddBaseType(codeClass, parentType, null);
        }

        private static void AddBaseType(CodeTypeDeclaration codeClass, Type parentType, params Type[] genericTypes)
        {
            var baseType = new CodeTypeReference(parentType);
            if (genericTypes != null)
            {
                if (parentType.GenericTypeArguments == null ||
                    parentType.GenericTypeArguments.Length != genericTypes.Length)
                {
                    throw new ArgumentException(
                        "The parent type should specify the base type of the generic arguments.");
                }

                baseType.TypeArguments.Clear();
                for (int i = 0, n = genericTypes.Length; i < n; i++)
                {
                    var genericType = genericTypes[i];
                    if (!parentType.GenericTypeArguments[i].IsAssignableFrom(genericType))
                    {
                        throw new ArgumentException(
                            "The parent type should specify the base type of the generic arguments.");
                    }

                    baseType.TypeArguments.Add(
                        new CodeTypeReference(genericType, CodeTypeReferenceOptions.GenericTypeParameter));
                }
            }

            codeClass.BaseTypes.Add(baseType);
        }

        private static CodeMemberField AddField(
            CodeTypeDeclaration codeClass,
            Type type,
            string name,
            MemberAttributes attributes
        )
        {
            var field = new CodeMemberField(type, name)
            {
                Attributes = attributes
            };

            codeClass.Members.Add(field);

            return field;
        }

        private static void AddFieldGetter(
            CodeTypeDeclaration codeClass,
            CodeMemberField field,
            string name,
            MemberAttributes attributes
        )
        {
            var property = new CodeMemberProperty
            {
                Type = field.Type,
                Name = name,
                Attributes = attributes,
                GetStatements =
                {
                    new CodeMethodReturnStatement(
                        new CodeFieldReferenceExpression(new CodeThisReferenceExpression(), field.Name))
                }
            };

            codeClass.Members.Add(property);
        }

        private static CodeAttributeDeclaration AddAnnotation(CodeTypeMember member, Type type)
        {
            var annotation = new CodeAttributeDeclaration(new CodeTypeReference(type));

            member.CustomAttributes.Add(annotation);

            return annotation;
        }

        private static CodeAttributeDeclaration AddAnnotationWithType(
            CodeTypeMember member,
            Type type,
            string typeArgument
        )
        {
            var annotation = AddAnnotation(member, type);
            annotation.Arguments.Add(new CodeAttributeArgument(new CodeTypeOfExpression(typeArgument)));

            return annotation;
        }

        private static void GenerateCsFile(string folder, CodeCompileUnit compileUnit)
        {
            var provider = new CSharpCodeProvider();

            var name = compileUnit.Namespaces[0].Types[0].Name;
            var folderPath = $"{folder}/{name}";
            var path = provider.FileExtension[0] == '.'
                ? $"{folderPath}{provider.FileExtension}"
                : $"{folderPath}.{provider.FileExtension}";

            using (var sw = new StreamWriter(path, false))
            {
                var tw = new IndentedTextWriter(sw, "    ");

                provider.GenerateCodeFromCompileUnit(compileUnit, tw, new CodeGeneratorOptions());

                tw.Close();
            }
        }
    }
}