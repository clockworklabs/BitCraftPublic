using System.Reflection;
using System.Reflection.Emit;

namespace BitCraft
{
    //Genrates (or "emits") code to convert between region and global spacetime binding types.
    //Conversion is generated as IL code at runtime using C# Emit library (System.Reflection.Emit).
    //Conversion code is very similar to creating deep copies of objects.
	static class TypeConverter
	{
		public static NLog.Logger Logger => NLog.LogManager.GetLogger(nameof(TypeConverter));

        private static string[] ExcludedTypes = ["ForceGenerateTypes"];

        public static void Init()
		{
			var asmTypes = typeof(TypeConverter).Assembly.GetTypes();
			//Only generate converters for types that are present in both region and global namespaces
			var regionTypes = asmTypes.Where(t => t.Namespace == "BitCraft.Spacetime" && IsSpacetimeType(t) && !ExcludedTypes.Contains(t.Name))
				.ToDictionary(t => t.Name);
			var globalTypes = asmTypes.Where(t => t.Namespace == "BitCraft.Global" && IsSpacetimeType(t) && regionTypes.ContainsKey(t.Name))
				.ToDictionary(t => t.Name);
			regionTypes = regionTypes.Where(kvp => globalTypes.ContainsKey(kvp.Key)).ToDictionary();

			var log = Logger;
			foreach ((var typeName, var regionType) in regionTypes)
			{
				log.Trace($"Generating region-global converter for type {typeName}");
				var globalType = globalTypes[typeName];
				if (IsTaggedEnum(globalType))
				{
					GenerateTaggedEnumConverter(regionType, globalType);
					GenerateTaggedEnumConverter(globalType, regionType);
					foreach (var nestedRegionType in regionType.GetNestedTypes())
					{
						if (nestedRegionType.IsEnum || nestedRegionType.IsValueType) { continue; }
						var nestedGlobalType = globalType.GetNestedType(nestedRegionType.Name);
						Logger.Trace($"  Generating converter for nested type {nestedGlobalType.Name}");
						GenerateTaggedEnumOptionConverter(nestedRegionType, nestedGlobalType);
						GenerateTaggedEnumOptionConverter(nestedGlobalType, nestedRegionType);
					}
				}
				else
				{
					GenerateConverter(regionType, globalType);
					GenerateConverter(globalType, regionType);
				}
			}
		}

		private static bool IsSpacetimeType(Type t) => t.Assembly == typeof(TypeConverter).Assembly && (t.GetInterface(nameof(SpacetimeDB.BSATN.IStructuralReadWrite)) != null || IsTaggedEnum(t));

		private static bool IsTaggedEnum(Type t) => t.BaseType != null && t.BaseType.Name == "TaggedEnum`1";

		private static readonly Type[] TypeArr1 = new Type[1];
		private static void GenerateConverter(Type from, Type to)
		{
			//Make sure both types have same fields
			var fromFields = from.GetFields(BindingFlags.Instance | BindingFlags.Public);
			var toFields = to.GetFields(BindingFlags.Instance | BindingFlags.Public).ToDictionary(fi => fi.Name);
			if (fromFields.Length != toFields.Count || !fromFields.All(fi => toFields.ContainsKey(fi.Name)))
			{
				throw new Exception($"Region-global type mismatch: {from.Name}");
			}

			try
			{
                //Create dynamic mehtod
                TypeArr1[0] = from;
				DynamicMethod dm = new DynamicMethod($"convert_{from.Name}", to, TypeArr1);
				var il = dm.GetILGenerator();

				if (!from.IsValueType) //Value null check
				{
					il.Emit(OpCodes.Ldarg_0);
					var lPostNullCheck = il.DefineLabel();
					il.Emit(OpCodes.Brtrue, lPostNullCheck);
					il.Emit(OpCodes.Ldnull);
					il.Emit(OpCodes.Ret);
					il.MarkLabel(lPostNullCheck);
				}

				//Convert types by creating an object and copying all fields to it
				il.Emit(OpCodes.Newobj, to.GetConstructor(Type.EmptyTypes));
				foreach (var fiFrom in fromFields)
				{
					var fiTo = toFields[fiFrom.Name];
					ILGenerateFieldConversion(il, fiFrom, fiTo);
				}
				il.Emit(OpCodes.Ret);

				//Store delegate for fast invocation
				var del = dm.CreateDelegate(typeof(Func<,>).MakeGenericType(from, to));
				typeof(TypeConverter<,>).MakeGenericType(from, to).GetField("ConvertDelegate", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, del);
			}
			catch (Exception e)
			{
				NLog.LogManager.GetLogger(nameof(TypeConverter)).Error($"Failed to generate region-global converter for {from.Name}:\n{e}");
			}
		}

		private static void ILGenerateFieldConversion(ILGenerator il, FieldInfo fiFrom, FieldInfo fiTo)
		{
			//Assumes "to" instance is on stack and "from" instance is arg0
			il.Emit(OpCodes.Dup);
			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Ldfld, fiFrom);

			#region Convert SpacetimeType
			if (IsSpacetimeType(fiFrom.FieldType)) //SpacetimeTypes need to be converted recursively
			{
				var convertMethod = typeof(TypeConverter<,>).MakeGenericType(fiFrom.FieldType, fiTo.FieldType).GetMethod("Convert", BindingFlags.Public | BindingFlags.Static);
				il.Emit(OpCodes.Call, convertMethod);
			}
			#endregion
			#region Convert List
			else if (fiFrom.FieldType.IsGenericType && fiFrom.FieldType.GetGenericTypeDefinition() == typeof(List<>) &&
				IsSpacetimeType(fiFrom.FieldType.GenericTypeArguments[0]))
			{
				var convertMethod = typeof(TypeConverter<,>).MakeGenericType(fiFrom.FieldType.GenericTypeArguments[0], fiTo.FieldType.GenericTypeArguments[0])
					.GetMethod("ConvertList", BindingFlags.NonPublic | BindingFlags.Static);
				il.Emit(OpCodes.Call, convertMethod);
			}
			#endregion
			#region Nullable
			else if (fiFrom.FieldType.IsGenericType && fiFrom.FieldType.GetGenericTypeDefinition() == typeof(Nullable<>) &&
				IsSpacetimeType(fiFrom.FieldType.GenericTypeArguments[0]))
			{
                var fiFromVal = fiFrom.FieldType.GetGenericArguments()[0];
                var fiToVal = fiTo.FieldType.GetGenericArguments()[0];

                var vFrom = il.DeclareLocal(fiFrom.FieldType);
                var vTo = il.DeclareLocal(fiTo.FieldType);
                il.Emit(OpCodes.Stloc, vFrom);
                var lElse = il.DefineLabel();
                var lEnd = il.DefineLabel();

                //if (!from.HasValue) to = null;
                il.Emit(OpCodes.Ldloca, vFrom);
                il.Emit(OpCodes.Call, fiFrom.FieldType.GetProperty("HasValue", BindingFlags.Instance | BindingFlags.Public).GetMethod);
                il.Emit(OpCodes.Brtrue, lElse);
                il.Emit(OpCodes.Ldloca, vTo);
                il.Emit(OpCodes.Initobj, fiTo.FieldType);
                il.Emit(OpCodes.Br, lEnd);

                //else to = Convert(from.Value);
                il.MarkLabel(lElse);
                il.Emit(OpCodes.Ldloca, vTo);
                il.Emit(OpCodes.Ldloca, vFrom);
                il.Emit(OpCodes.Call, fiFrom.FieldType.GetProperty("Value", BindingFlags.Instance | BindingFlags.Public).GetMethod);
                if (fiFromVal != fiToVal)
                {
                    il.Emit(OpCodes.Call, typeof(TypeConverter<,>).MakeGenericType(fiFromVal, fiToVal)
                        .GetMethod("Convert", BindingFlags.Public | BindingFlags.Static));
                }
                il.Emit(OpCodes.Call, fiTo.FieldType.GetConstructor(new Type[] { fiToVal }));

                il.MarkLabel(lEnd);
                il.Emit(OpCodes.Ldloc, vTo);
			}
			#endregion

			il.Emit(OpCodes.Stfld, fiTo);
		}

		private static void GenerateTaggedEnumConverter(Type from, Type to)
		{
			try
			{
				//Create dynamic mehtod
				TypeArr1[0] = from;
				DynamicMethod dm = new DynamicMethod($"convert_{from.Name}", to, TypeArr1);
				var il = dm.GetILGenerator();

				if (!from.IsValueType) //Value null check
				{
					il.Emit(OpCodes.Ldarg_0);
					var lPostNullCheck = il.DefineLabel();
					il.Emit(OpCodes.Brtrue, lPostNullCheck);
					il.Emit(OpCodes.Ldnull);
					il.Emit(OpCodes.Ret);
					il.MarkLabel(lPostNullCheck);
				}

				//Tagged enums are implemented using inheritance, so we need to find the actual instance type and convert it
				foreach (var ntFrom in from.GetNestedTypes())
				{
					if (ntFrom.IsEnum || ntFrom.IsValueType) { continue; }
					var ntTo = to.GetNestedType(ntFrom.Name);
					il.Emit(OpCodes.Ldarg_0);
					il.Emit(OpCodes.Isinst, ntFrom);
					var lTypeMismatch = il.DefineLabel();
					il.Emit(OpCodes.Brfalse, lTypeMismatch);
					
					var convertMethod = typeof(TypeConverter<,>).MakeGenericType(ntFrom, ntTo).GetMethod("Convert", BindingFlags.Public | BindingFlags.Static);
					il.Emit(OpCodes.Jmp, convertMethod);
					il.MarkLabel(lTypeMismatch);
				}
				il.Emit(OpCodes.Ldnull);
				il.Emit(OpCodes.Ret);

				//Store delegate for fast invocation
				var del = dm.CreateDelegate(typeof(Func<,>).MakeGenericType(from, to));
				typeof(TypeConverter<,>).MakeGenericType(from, to).GetField("ConvertDelegate", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, del);
			}
			catch (Exception e)
			{
				NLog.LogManager.GetLogger(nameof(TypeConverter)).Error($"Failed to generate region-global converter for {from.Name}. Did you run `spacetime generate` for region and global modules?\n{e}");
			}
		}

		private static void GenerateTaggedEnumOptionConverter(Type from, Type to)
		{
			//Make sure both types have same fields
			var fromFields = from.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			var toFields = to.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).ToDictionary(fi => fi.Name);
			if (fromFields.Length != toFields.Count || !fromFields.All(fi => toFields.ContainsKey(fi.Name)))
			{
				throw new Exception($"Region-global type mismatch: {from.Name}");
			}

			try
			{
				//Create dynamic mehtod
				TypeArr1[0] = from;
				DynamicMethod dm = new DynamicMethod($"convert_{from.Name}", to, TypeArr1, true);
				var il = dm.GetILGenerator();

				if (!from.IsValueType) //Value null check
				{
					il.Emit(OpCodes.Ldarg_0);
					var lPostNullCheck = il.DefineLabel();
					il.Emit(OpCodes.Brtrue, lPostNullCheck);
					il.Emit(OpCodes.Ldnull);
					il.Emit(OpCodes.Ret);
					il.MarkLabel(lPostNullCheck);
				}

				//Records don't always have parameterless ctors, so we need to hack-instantiate them
				var miNewobj = typeof(System.Runtime.CompilerServices.RuntimeHelpers).GetMethod("GetUninitializedObject");
				il.Emit(OpCodes.Ldtoken, to);
				il.Emit(OpCodes.Call, typeof(Type).GetMethod("GetTypeFromHandle"));
				il.Emit(OpCodes.Call, miNewobj);
				foreach (var fiFrom in fromFields)
				{
					var fiTo = toFields[fiFrom.Name];
					ILGenerateFieldConversion(il, fiFrom, fiTo);
				}
				il.Emit(OpCodes.Ret);

				//Store delegate for fast invocation
				var del = dm.CreateDelegate(typeof(Func<,>).MakeGenericType(from, to));
				typeof(TypeConverter<,>).MakeGenericType(from, to).GetField("ConvertDelegate", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, del);
			}
			catch (Exception e)
			{
				NLog.LogManager.GetLogger(nameof(TypeConverter)).Error($"Failed to generate region-global converter for {from.Name}:\n{e}");
			}
		}
	}

	static class TypeConverter<TFrom, TTo>
	{
#pragma warning disable CS0649 // Field is never assigned to (yes it is, through reflection)
        private static Func<TFrom, TTo> ConvertDelegate;
#pragma warning restore CS0649

        //It's easier to write helper methods here instead of emitting them
        public static TTo Convert(TFrom from)
		{
			if (from == null)
			{
				return default;
			}

			var t = ConvertDelegate.Invoke(from);
			return t;
		}

		private static List<TTo> ConvertList(List<TFrom> from)
		{
			if (from == null)
			{
				return null;
			}

			var to = new List<TTo>(from.Count);
			for (int i = 0; i < from.Count; i++)
			{
				to.Add(Convert(from[i]));
			}
			return to;
		}
	}
}
