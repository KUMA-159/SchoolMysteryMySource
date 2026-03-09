using SchoolMystery.Player;
using System;
using UnityEngine;

namespace SchoolMystery.Item
{
    public class ItemObject : MonoBehaviour, IInteractable
    {
        /// <summary>
        /// このアイテムを所有しているプレイヤー
        /// </summary>
        [ReadOnly]
        public PlayerObject Owner;

        public TargetType TargetType => TargetType.Item;
        public InteractActionType ActionType { get => _actionType; set => _actionType = value; }

        [SerializeField]
        private InteractActionType _actionType = InteractActionType.PickUp;
        [Header("アイテムの基本情報")]
        /// <summary>
        /// アイテム名
        /// </summary>
        public string ItemName;
        /// <summary>
        /// アイテムの説明
        /// </summary>
        [TextArea(3, 10)]
        public string ItemDescription;
        /// <summary>
        /// アイテムのID
        /// </summary>
        public int ItemId;
        /// <summary>
        /// アイテムのアイコン
        /// </summary>
        public Sprite ItemIcon;
        /// <summary>
        /// アイテムの種類
        /// </summary>
        public ItemType ItemType;
        /// <summary>
        /// アイテムの最大スタック数
        /// </summary>
        public int MaxStack;
        /// <summary>
        /// アイテムの耐久値
        /// </summary>
        public float MaxDurability;
        /// <summary>
        /// 1秒間に減少する耐久値 1=1%
        /// </summary>
        public float DurabilityDecreaseRate;

        [Header("アイテムの状態")]
        /// <summary>
        /// アイテムの現在の耐久値
        /// </summary>
        [SerializeField]
        private float _currentDurability;
        /// <summary>
        /// アイテムの現在のスタック数
        /// </summary>
        [SerializeField]
        private int _currentStack;

        private void Awake()
        {
            if (ItemType == ItemType.Utility)
            {
                if (_currentStack <= 0)
                {
                    _currentStack = 1;
                }
            }
            else if (ItemType == ItemType.Tool)
            {
                _currentStack = 1;
                _currentDurability = MaxDurability;
            }
        }

        /// <summary>
        /// アイテムの現在の耐久値
        /// </summary>
        public float CurrentDurability
        {
            get => _currentDurability;
            set
            {
                float oldDurability = _currentDurability;
                float newDurabilityClamped = value;

                if (newDurabilityClamped > MaxDurability)
                {
                    newDurabilityClamped = MaxDurability;
                }

                if (newDurabilityClamped <= 0)
                {
                    _currentDurability = 0;
                    if (oldDurability != 0) // Only invoke if it changed to 0
                    {
                        OnStateChanged?.Invoke(this, true); // Destroyed (will be handled by inventory or self)
                        DestroyItem(); // If durability reaches 0, item is destroyed directly
                    }
                }
                else
                {
                    _currentDurability = newDurabilityClamped;
                    if (oldDurability != _currentDurability)
                    {
                        OnStateChanged?.Invoke(this, false); // State changed, not destroyed
                    }
                }
            }
        }

        /// <summary>
        /// アイテムの現在のスタック数
        /// </summary>
        public int CurrentStack
        {
            get => _currentStack;
            set
            {
                int oldStack = _currentStack;
                int newStackClamped = value;

                // MaxStack が 0 または 1 の場合はスタックしないアイテムとして扱う (例: ツール)
                // ただし、MaxStack > 0 の場合にのみクランプ処理を行う
                if (MaxStack > 0 && newStackClamped > MaxStack)
                {
                    newStackClamped = MaxStack;
                }

                if (newStackClamped <= 0)
                {
                    _currentStack = 0;
                    // oldStack > 0 をチェックして、実際に0になった場合のみイベントを発行
                    if (oldStack > 0)
                    {
                        OnStateChanged?.Invoke(this, true); // isDestroyed フラグを立てる
                    }
                }
                else
                {
                    _currentStack = newStackClamped;
                    if (oldStack != _currentStack)
                    {
                        OnStateChanged?.Invoke(this, false);
                    }
                }
            }
        }


        /// <summary>
        /// アイテムの状態が変化したときのイベント
        /// bool: Destroyされたか
        /// </summary>
        public event Action<ItemObject, bool> OnStateChanged;

        /// <summary>
        /// アイテムをインタラクトしたときのイベント
        /// </summary>
        public event Action<ItemObject> OnInteract;

        /// <summary>
        /// アイテムの使用
        /// ItemTypeがToolの場合は使用中呼び出される
        /// </summary>
        public virtual void UseItem(PlayerObject owner, PlayerInteract user)
        {
            Debug.Log("このアイテムは使用時の効果がない");
        }

        /// <summary>
        /// アイテムをドロップするときのオブジェクトを取得する
        /// </summary>
        /// <param name="isAll">全てドロップする場合はtrue(Toolの場合は必ずAll)</param>
        /// <returns></returns>
        public virtual ItemObject GetDropItem(bool isAll)
        {
            if (isAll)
                return this;

            if (_currentStack == 1)
                return this;

            if (ItemType == ItemType.Tool)
                return this;

            ItemObject dropItem = Instantiate(this);
            dropItem._currentStack = 1;

            CurrentStack--;
            return dropItem;
        }

        /// <summary>
        /// アイテムの耐久がなくなったか、個数が0になったときに呼び出される
        /// </summary>
        public virtual void DestroyItem()
        {
            Destroy(gameObject);
        }

        /// <summary>
        /// アイテムをスタックする
        /// </summary>
        /// <param name="item">スタックしようとするアイテム</param>
        /// <returns>スタック操作が一部でも成功したか</returns>
        public virtual bool StackItem(ItemObject item)
        {
            if (item.ItemId != ItemId || ItemType != item.ItemType) // アイテムIDとタイプが一致しない場合はスタックしない
                return false;

            if (ItemType == ItemType.Tool) // ツールはスタックできない
                return false;

            if (CurrentStack >= MaxStack) // 既に最大スタック数に達している場合はスタックしない
                return false;

            int spaceAvailable = MaxStack - CurrentStack;
            int amountToStack = Mathf.Min(spaceAvailable, item.CurrentStack);

            if (amountToStack <= 0) // スタックできるスペースがない、または相手のアイテムがない
                return false;

            CurrentStack += amountToStack;
            item.CurrentStack -= amountToStack;

            if (item.CurrentStack <= 0)
            {
                // itemが空になったので破棄
                // OnStateChanged は item.CurrentStack のセッター内で呼び出されるはず
                Destroy(item.gameObject);
            }
            else
            {
                // item にスタックしきれなかった分が残っている
                // item の OnStateChanged は item.CurrentStack のセッター内で呼び出されるはず
            }

            // CurrentStack のセッターで OnStateChanged(this, false) が呼ばれる
            return true;
        }

        public void Interact(PlayerInteract interact)
        {
            OnInteract?.Invoke(this);
        }

        public void OnFocus() { }
    }

    /// <summary>
    /// アイテムの種類
    /// </summary>
    public enum ItemType
    {
        Utility,
        Tool,
    }
}