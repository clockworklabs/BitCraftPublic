using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sirenix.OdinInspector;
using SpacetimeDB;
using SpacetimeDB.BSATN;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.StaticData
{
    public interface ICustomTableUploader<TObj, TSats>
        where TObj : MultiStaticDataScriptableObject<TSats>
        where TSats : IStructuralReadWrite
    {
        bool UploadTable(List<TObj> allEntries);
    }

    public abstract class StaticDataScriptableObject : ScriptableObject
    {
        public struct IdGenerationResult
        {
            public bool Successful;
            public int Id;
            public string ErrorMessage;

            public static implicit operator IdGenerationResult(string errorMessage)
            {
                return new IdGenerationResult { Successful = false, ErrorMessage = errorMessage };
            }

            public static implicit operator IdGenerationResult(int id)
            {
                return new IdGenerationResult { Successful = true, Id = id };
            }
        }

#if UNITY_EDITOR
        [StaticDataFilterable(order: -11)] 
        public string FileName => Path.GetFileName(AssetDatabase.GetAssetPath(this));
#endif

        [ReadOnly, StaticDataFilterable(order: -9), ShowIf(nameof(ShowIdInInspector)), HorizontalGroup("Id")]
        public int id;

        [StaticDataFilterable(order: -10)]
        public abstract string DisplayName { get; }
        protected virtual bool ShowIdInInspector => true;
        public virtual bool IdIsAutoInc => false;

        public abstract IEnumerable<object> GetAllSatsPrimaryKeys();

        public virtual IdGenerationResult GenerateIdIfBad()
        {
#if UNITY_EDITOR
            StaticDataCache.Refresh(GetType());
            
            const int maxAttempts = 100;
            var idAttempt = id;
            for (var i = 0; i < maxAttempts; i++)
            {
                var badId = idAttempt == 0 || StaticDataCache.Get(GetType()).Any(obj => obj.id == idAttempt && obj != this);
                if (!badId)
                {
                    return idAttempt;
                }

                idAttempt = System.Security.Cryptography.RandomNumberGenerator.GetInt32(1, int.MaxValue);
            }

            return $"Couldn't generate a unique id for {name} after {maxAttempts} attempts. Something's gone awry.";
#endif
            return "Error";
        }

        public int GenerateIdOrThrow()
        {
            var result = GenerateIdIfBad();
            if (result.Successful)
            {
                return result.Id;
            }
            else
            {
                throw new Exception($"{this.GetType().ToString()}.GenerateId() was not successful");
            }
        }

        public string GenerateFileName()
        {
            if (DisplayName == "0")
            {
                id = GenerateIdIfBad().Id;
            }

            var displayName = string.IsNullOrEmpty(DisplayName) ? "NoName" : DisplayName;
            displayName = displayName.Replace(" ", "");

            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            {
                displayName = displayName.Replace(c, '_');
            }

            return $"{GetType().Name}_{displayName}";
        }

        public void SaveToFile()
        {
#if UNITY_EDITOR
            var typeName = GetType().Name;
            var folderPath = $"{StaticDataHelper.StaticDataSOPath}/{typeName}";
            Directory.CreateDirectory(folderPath);
            var path = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{GenerateFileName()}.asset");
            name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(this, path);
#endif
        }

        [HorizontalGroup("Id", width: 15), Button(SdfIconType.Clipboard, ""), ShowIf(nameof(ShowIdInInspector))]
        private void CopyIdToClipboard()
        {
            GUIUtility.systemCopyBuffer = id.ToString();
        }
    }

    public abstract class MultiStaticDataScriptableObject<T> : StaticDataScriptableObject where T : IStructuralReadWrite
    {
        public abstract IEnumerable<T> AllToSats();
        public abstract Action<List<T>> GetUploadReducer();
        public abstract string GetStageReducer();

        public abstract object GetPrimaryKey(T sat);

        public override IEnumerable<object> GetAllSatsPrimaryKeys()
        {
            foreach (var sat in AllToSats())
            {
                yield return GetPrimaryKey(sat);
            }
        }
    }

    public abstract class StaticDataScriptableObject<T> : MultiStaticDataScriptableObject<T> where T : IStructuralReadWrite
    {
        public override IEnumerable<T> AllToSats()
        {
            yield return ToSats();
        }

        protected abstract T ToSats();
    }
}
