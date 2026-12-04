using System.Reflection;
using System;
using System.Collections.Generic;

internal static class ReflectionUtil
{
    public static IEnumerable<Type> EnumerateAssemblyTypes(Assembly asm)
    {
        if (asm == null)
        {
            yield break;
        }

        var types = asm.GetTypes();
        foreach (var type in types)
        {
            yield return type;
        }
    }
}