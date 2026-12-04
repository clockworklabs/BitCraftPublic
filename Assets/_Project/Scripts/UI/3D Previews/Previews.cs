using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.UI.Randy
{
    public partial class Previews : MonoBehaviour
    {
        [SerializeField]
        private CharacterPreview _characterPrefab;
        private CharacterPreview CharacterPrefab => _characterPrefab;
        [FormerlySerializedAs("_profilePrefab")] [SerializeField]
        private CharacterPreview _portraitPrefab;
        private CharacterPreview PortraitPrefab => _portraitPrefab;
        // [SerializeField]
        // private CharacterPreview _profilePrefab;
        // private CharacterPreview ProfilePrefab => _profilePrefab;
        
        private static Previews Instance { get; set; }
        
        private static Pool<CharacterPreview> _characters;
        private static Pool<CharacterPreview> Characters => _characters ??= new Pool<CharacterPreview>(Instance.CharacterPrefab, Instance.transform, Vector3.zero, 150);
        private static Pool<CharacterPreview> _portraits;
        private static Pool<CharacterPreview> Portraits => _portraits ??= new Pool<CharacterPreview>(Instance.PortraitPrefab, Instance.transform, Vector3.down * 200, 150);

        private void Awake()
        {
            Instance = this;
        }

        public static (int id, CharacterPreview preview) GetPreviewForPlayer(ulong entityId, bool isUnique = false)
        {
            var (id, preview) = Characters.Get(entityId, isUnique);
            
            preview.Init(entityId);
            return (id, preview);
        }
        public static void DropInterestForPlayer(int key) => Characters.DropInterest(key);

        public static (int id, CharacterPreview portrait) GetPortrait(ulong entityId, bool isUnique = false)
        {
            var (id, preview) = Portraits.Get(entityId, isUnique);
            
            preview.Init(entityId);
            return (id, preview);
        }
        public static void DropInterestForPortrait(int key) => Portraits.DropInterest(key);
    }
}