using UnityEngine;
using System.Collections.Generic;
using FF1.Core;
using FF1.Character;

namespace FF1.World
{
    /// <summary>
    /// Types of shops in FF1
    /// </summary>
    public enum ShopType
    {
        Weapon,     // Sells weapons
        Armor,      // Sells armor
        Item,       // Sells consumable items
        Magic,      // Sells spells (White or Black)
        WhiteMagic, // White magic specific
        BlackMagic  // Black magic specific
    }

    /// <summary>
    /// Shop system for buying and selling items/equipment/spells
    /// </summary>
    public class Shop : MonoBehaviour
    {
        [Header("Shop Properties")]
        [SerializeField] private string _shopName = "Shop";
        [SerializeField] private ShopType _shopType;

        [Header("Inventory")]
        [SerializeField] private ShopItem[] _inventory;

        [Header("Settings")]
        [SerializeField] private float _sellPriceMultiplier = 0.5f; // Sell items for 50% of buy price
        [SerializeField] private bool _canSellItems = true;

        // State
        private bool _isOpen = false;
        private PartyManager _partyManager;

        // Events
        public event System.Action<Shop> OnShopOpened;
        public event System.Action<Shop> OnShopClosed;
        public event System.Action<ShopItem, bool> OnTransaction; // item, isBuy

        #region Properties
        public string ShopName => _shopName;
        public ShopType Type => _shopType;
        public bool IsOpen => _isOpen;
        public ShopItem[] Inventory => _inventory;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _partyManager = ServiceLocator.Instance.Get<PartyManager>();
        }
        #endregion

        #region Shop Control
        /// <summary>
        /// Opens the shop interface
        /// </summary>
        public void Open()
        {
            if (_isOpen)
            {
                Debug.LogWarning($"Shop {_shopName} is already open!");
                return;
            }

            _isOpen = true;

            // Lock player movement
            PlayerController player = FindFirstObjectByType<PlayerController>();
            player?.LockMovement();

            OnShopOpened?.Invoke(this);
            GameEvents.TriggerShopOpened(_shopName);

            Debug.Log($"Opened shop: {_shopName} ({_shopType})");

            // TODO: Show shop UI
            // For now, just log inventory
            LogInventory();
        }

        /// <summary>
        /// Closes the shop interface
        /// </summary>
        public void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;

            // Unlock player movement
            PlayerController player = FindFirstObjectByType<PlayerController>();
            player?.UnlockMovement();

            OnShopClosed?.Invoke(this);
            GameEvents.TriggerShopClosed();

            Debug.Log($"Closed shop: {_shopName}");
        }
        #endregion

        #region Buy/Sell
        /// <summary>
        /// Attempts to buy an item
        /// </summary>
        public bool BuyItem(ShopItem item, int quantity = 1)
        {
            if (!_isOpen)
            {
                Debug.LogWarning("Cannot buy from closed shop!");
                return false;
            }

            if (item == null)
            {
                Debug.LogError("Cannot buy null item!");
                return false;
            }

            if (_partyManager == null)
            {
                Debug.LogError("PartyManager not found!");
                return false;
            }

            int totalCost = item.price * quantity;

            // Check if party has enough gold
            if (_partyManager.Gold < totalCost)
            {
                Debug.Log($"Not enough gold! Need {totalCost}, have {_partyManager.Gold}");
                // TODO: Show "not enough gold" message
                return false;
            }

            // Check if item is available
            if (!item.isUnlimitedStock && item.currentStock < quantity)
            {
                Debug.Log($"Not enough stock! Need {quantity}, have {item.currentStock}");
                // TODO: Show "sold out" message
                return false;
            }

            // Process purchase
            _partyManager.RemoveGold(totalCost);

            if (!item.isUnlimitedStock)
                item.currentStock -= quantity;

            // Add item to party inventory
            AddItemToParty(item, quantity);

            OnTransaction?.Invoke(item, true);
            GameEvents.TriggerItemPurchased(item.itemId, quantity, totalCost);

            Debug.Log($"Bought {quantity}x {item.itemName} for {totalCost} gold");

            return true;
        }

        /// <summary>
        /// Attempts to sell an item
        /// </summary>
        public bool SellItem(string itemId, int quantity = 1)
        {
            if (!_isOpen)
            {
                Debug.LogWarning("Cannot sell to closed shop!");
                return false;
            }

            if (!_canSellItems)
            {
                Debug.Log("This shop doesn't buy items");
                // TODO: Show message
                return false;
            }

            if (_partyManager == null)
            {
                Debug.LogError("PartyManager not found!");
                return false;
            }

            // TODO: Check party inventory for item
            // For now, just calculate sell price and add gold

            // Find item in shop inventory to get base price
            ShopItem item = GetShopItem(itemId);
            if (item == null)
            {
                Debug.LogWarning($"Shop doesn't recognize item: {itemId}");
                return false;
            }

            int sellPrice = Mathf.RoundToInt(item.price * _sellPriceMultiplier * quantity);

            // Add gold to party
            _partyManager.AddGold(sellPrice);

            // Remove item from party inventory
            RemoveItemFromParty(itemId, quantity);

            OnTransaction?.Invoke(item, false);
            GameEvents.TriggerItemSold(itemId, quantity, sellPrice);

            Debug.Log($"Sold {quantity}x {item.itemName} for {sellPrice} gold");

            return true;
        }

        private void AddItemToParty(ShopItem item, int quantity)
        {
            // TODO: Add to party inventory based on item type
            switch (_shopType)
            {
                case ShopType.Weapon:
                    // Add weapon
                    Debug.Log($"Added weapon: {item.itemName}");
                    break;

                case ShopType.Armor:
                    // Add armor
                    Debug.Log($"Added armor: {item.itemName}");
                    break;

                case ShopType.Item:
                    // Add consumable
                    Debug.Log($"Added item: {item.itemName} x{quantity}");
                    break;

                case ShopType.Magic:
                case ShopType.WhiteMagic:
                case ShopType.BlackMagic:
                    // Learn spell
                    Debug.Log($"Learned spell: {item.itemName}");
                    break;
            }
        }

        private void RemoveItemFromParty(string itemId, int quantity)
        {
            // TODO: Remove from party inventory
            Debug.Log($"Removed from party: {itemId} x{quantity}");
        }
        #endregion

        #region Item Queries
        /// <summary>
        /// Gets a shop item by ID
        /// </summary>
        public ShopItem GetShopItem(string itemId)
        {
            if (_inventory == null) return null;

            foreach (ShopItem item in _inventory)
            {
                if (item != null && item.itemId == itemId)
                    return item;
            }

            return null;
        }

        /// <summary>
        /// Gets all available items (in stock)
        /// </summary>
        public List<ShopItem> GetAvailableItems()
        {
            List<ShopItem> available = new List<ShopItem>();

            if (_inventory == null) return available;

            foreach (ShopItem item in _inventory)
            {
                if (item != null && (item.isUnlimitedStock || item.currentStock > 0))
                {
                    available.Add(item);
                }
            }

            return available;
        }

        /// <summary>
        /// Checks if an item is in stock
        /// </summary>
        public bool IsInStock(string itemId)
        {
            ShopItem item = GetShopItem(itemId);
            if (item == null) return false;

            return item.isUnlimitedStock || item.currentStock > 0;
        }
        #endregion

        #region Utility
        /// <summary>
        /// Restocks all items to max
        /// </summary>
        public void Restock()
        {
            if (_inventory == null) return;

            foreach (ShopItem item in _inventory)
            {
                if (item != null && !item.isUnlimitedStock)
                {
                    item.currentStock = item.maxStock;
                }
            }

            Debug.Log($"Shop {_shopName} restocked");
        }

        private void LogInventory()
        {
            Debug.Log($"=== {_shopName} Inventory ===");
            if (_inventory == null || _inventory.Length == 0)
            {
                Debug.Log("Empty");
                return;
            }

            foreach (ShopItem item in _inventory)
            {
                if (item != null)
                {
                    string stock = item.isUnlimitedStock ? "∞" : item.currentStock.ToString();
                    Debug.Log($"- {item.itemName}: {item.price}G (Stock: {stock})");
                }
            }
        }
        #endregion

        #region Save/Load Support
        public ShopSaveData GetSaveData()
        {
            List<int> stockLevels = new List<int>();
            if (_inventory != null)
            {
                foreach (ShopItem item in _inventory)
                {
                    stockLevels.Add(item != null ? item.currentStock : 0);
                }
            }

            return new ShopSaveData
            {
                shopName = _shopName,
                stockLevels = stockLevels.ToArray()
            };
        }

        public void LoadSaveData(ShopSaveData data)
        {
            if (data.stockLevels != null && _inventory != null)
            {
                int count = Mathf.Min(data.stockLevels.Length, _inventory.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_inventory[i] != null && !_inventory[i].isUnlimitedStock)
                    {
                        _inventory[i].currentStock = data.stockLevels[i];
                    }
                }
            }
        }
        #endregion
    }

    #region Data Structures
    /// <summary>
    /// Represents an item in a shop's inventory
    /// </summary>
    [System.Serializable]
    public class ShopItem
    {
        [Header("Identity")]
        public string itemId;
        public string itemName;
        public string description;

        [Header("Pricing")]
        public int price;

        [Header("Stock")]
        public bool isUnlimitedStock = true;
        public int currentStock = 10;
        public int maxStock = 10;

        [Header("Requirements")]
        public CharacterClass[] restrictedToClasses; // null = any class can buy
    }

    /// <summary>
    /// Save data for shop state
    /// </summary>
    [System.Serializable]
    public struct ShopSaveData
    {
        public string shopName;
        public int[] stockLevels;
    }
    #endregion
}