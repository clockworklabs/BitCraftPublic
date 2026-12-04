using System;
using System.IO;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    [Serializable]
    public struct SerializableType : ISerializationCallbackReceiver
    {
        [SerializeField]
        private byte[] data;

        public Type Type => GetType(data);

        public SerializableType(Type type)
        {
            data = GetData(type);
        }

        public void OnBeforeSerialize()
        {
            data = GetData(Type);
        }

        public void OnAfterDeserialize() { }

        private static byte[] GetData(Type type)
        {
            using (var stream = new MemoryStream())
            {
                using (var w = new BinaryWriter(stream))
                {
                    Write(w, type);
                    return stream.ToArray();
                }
            }
        }

        private static Type GetType(byte[] data)
        {
            using (var stream = new MemoryStream(data))
            using (var reader = new BinaryReader(stream))
            {
                return Read(reader);
            }
        }

        private static Type Read(BinaryReader reader)
        {
            var paramCount = reader.ReadByte();
            if (paramCount == 0xFF)
            {
                return null;
            }

            var typeName = reader.ReadString();
            var type = Type.GetType(typeName);
            if (type == null)
            {
                return null;
            }

            if (type.IsGenericTypeDefinition && paramCount > 0)
            {
                var p = new Type[paramCount];
                for (var i = 0; i < paramCount; i++)
                {
                    p[i] = Read(reader);
                }

                type = type.MakeGenericType(p);
            }

            return type;
        }

        private static void Write(BinaryWriter writer, Type type)
        {
            if (type == null)
            {
                writer.Write((byte)0xFF);
                return;
            }

            if (type.IsGenericType)
            {
                var t = type.GetGenericTypeDefinition();
                var p = type.GetGenericArguments();
                writer.Write((byte)p.Length);
                writer.Write(t.AssemblyQualifiedName);
                for (var i = 0; i < p.Length; i++)
                {
                    Write(writer, p[i]);
                }

                return;
            }

            writer.Write((byte)0);
            writer.Write(type.AssemblyQualifiedName);
        }
    }
}