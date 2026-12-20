using BitCraft.GameSystems.AssetManagement;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public class AnimateCollectedItem : MonoBehaviour
{
    private class ItemInfo
    {
        public string name;
        public int id;
        public int quantity;
        public int outcome;
    }

    [SerializeField]
    private CollectedItemText collectedItemTextPrefab;
    private ResourcePool<CollectedItemText> _collectedItemTextPool;
    private Dictionary<HexCoordinates, Queue<ItemInfo>> _animationQueues;
    private Queue<ItemInfo> _playerQueue;
    private readonly Dictionary<Object, ItemInfo> _iconRequests = new Dictionary<Object, ItemInfo>();

    public static AnimateCollectedItem Shared { get; private set; }

    private void Start()
    {
        if (Shared == null)
        {
            Shared = this;
            _animationQueues = new Dictionary<HexCoordinates, Queue<ItemInfo>>();
            _playerQueue = new Queue<ItemInfo>();
            _collectedItemTextPool = new ResourcePool<CollectedItemText>(() =>
            {
                return Instantiate(collectedItemTextPrefab);
            });
        }
    }

    public void AnimateOnPlayer(ItemStack itemStack)
    {
        var outcome = Player.Local.State.GetAmountHeld(itemStack.Item) + itemStack.Quantity;
        _playerQueue.Enqueue(new ItemInfo() { id = itemStack.ItemId, quantity = itemStack.Quantity, outcome = outcome, name = itemStack.Item.Name });
        if (_playerQueue.Count == 1)
        {
            StartCoroutine(AnimatePlayerQueue());
        }
    }

    public void AnimateAtCoordinates(HexCoordinates coordinates, ItemStack itemStack)
    {
        if (!_animationQueues.ContainsKey(coordinates))
        {
            _animationQueues[coordinates] = new Queue<ItemInfo>();
        }

        var queue = _animationQueues[coordinates];
        var outcome = Player.Local.State.GetAmountHeld(itemStack.Item) + itemStack.Quantity;

        queue.Enqueue(new ItemInfo() { id = itemStack.ItemId, quantity = itemStack.Quantity, outcome = outcome, name = itemStack.Item.Name });
        if (queue.Count == 1)
        {
            StartCoroutine(AnimateQueue(coordinates));
        }
    }

    private IEnumerator AnimateQueue(HexCoordinates coordinates)
    {
        var queue = _animationQueues[coordinates];
        while (queue.Count > 0)
        {
            var itemInfo = queue.Peek();
            var position = coordinates.ToCenterPosition(elevation: TerrainChunks.GetElevation((SmallHexTile)coordinates));
            Animate(position, itemInfo);
            yield return new WaitForSeconds(0.5f);
            queue.Dequeue();
        }
    }

    private IEnumerator AnimatePlayerQueue()
    {
        while (_playerQueue.Count > 0)
        {
            var itemInfo = _playerQueue.Peek();
            var position = Player.Local.transform.position;
            Animate(position, itemInfo);
            yield return new WaitForSeconds(0.5f);
            _playerQueue.Dequeue();
        }
    }

    private void Animate(Vector3 position, ItemInfo itemInfo)
    {
        var collectedItemText = _collectedItemTextPool.Get();
        collectedItemText.gameObject.SetActive(true);

        if (itemInfo.quantity > 0)
        {
            collectedItemText.icon.gameObject.SetActive(true);
            collectedItemText.collectedItemName.gameObject.SetActive(true);
            // Pooled texts are reused, so only apply a late-loading icon if this text still shows that item.
            var icon = collectedItemText.icon;
            _iconRequests[icon] = itemInfo;
            icon.sprite = ItemAssetManager.DefaultSprite;
            ItemAssetManager.LoadIcon(itemInfo.id, itemInfo.quantity, sprite =>
            {
                if (icon != null && _iconRequests.TryGetValue(icon, out var current) && current == itemInfo)
                {
                    icon.sprite = sprite;
                }
            });
            collectedItemText.collectedCountText.text = $"<style=p><size=8>+{{0}}</size></style>|~{itemInfo.quantity}";
            collectedItemText.collectedItemName.text = $"<style=p><size=8>{{0}} ({{1}})</size></style>|~{itemInfo.name}|~{itemInfo.outcome}";
            collectedItemText.transform.position = position;
        }
        else
        {
            // Don't show fail if qty is 0 right now
            collectedItemText.gameObject.SetActive(false);
            collectedItemText.icon.gameObject.SetActive(false);
            collectedItemText.collectedItemName.gameObject.SetActive(false);
            collectedItemText.collectedCountText.text = $"<style=redbig><color=red><size=8>Task Failed</size></color></style>";
            collectedItemText.transform.position = position;
        }

        collectedItemText.OnAnimationComplete = () =>
        {
            _collectedItemTextPool.Add(collectedItemText);
            collectedItemText.gameObject.SetActive(false);
        };
    }
}