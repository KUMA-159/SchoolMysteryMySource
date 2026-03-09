using SchoolMystery.Player; // PlayerObject を使用するために追加
using UnityEngine;
using System.Collections.Generic;
using System;
using SchoolMystery.Item; // ItemObject と ItemType を使用するために追加

namespace SchoolMystery.Player // ネームスペースを SchoolMystery.Player に変更
{
    /// <summary>
    /// インベントリシステム。アイテムの管理を行います。
    /// </summary>
    public class InventorySystem : MonoBehaviour
    {
        /// <summary>
        /// インベントリの最大スロット数。
        /// </summary>
        public const int MaxSlots = 6;

        /// <summary>
        /// 現在のインベントリアイテムのリスト。
        /// </summary>
        public List<ItemObject> Items { get; private set; } = new List<ItemObject>(MaxSlots);

        /// <summary>
        /// 現在選択されているアイテムのインデックス。何も選択されていない場合は -1。
        /// </summary>
        public int SelectedItemIndex { get; private set; } = -1;

        /// <summary>
        /// 現在選択されているアイテム。
        /// </summary>
        public ItemObject SelectedItem => IsValidIndex(SelectedItemIndex) ? Items[SelectedItemIndex] : null;

        /// <summary>
        /// インベントリの内容が変更されたときに発行されるイベント。
        /// </summary>
        public event Action OnInventoryChanged;

        /// <summary>
        /// 選択されているアイテムが変更されたときに発行されるイベント。
        /// </summary>
        public event Action<ItemObject> OnSelectedItemChanged;

        private PlayerObject _playerObject; // PlayerObject への参照を追加

        //private void Awake()
        //{
        //    // インベントリリストを固定サイズのnullで満たされたリストとして初期化します。
        //    for (int i = 0; i < MaxSlots; i++)
        //    {
        //        Items.Add(null);
        //    }
        //}

        /// <summary>
        /// 初期化処理。
        /// </summary>
        /// <param name="playerObject">プレイヤーオブジェクトの参照。</param>
        public void Initialize(PlayerObject playerObject)
        {
            _playerObject = playerObject;
            // インベントリリストを固定サイズのnullで満たされたリストとして初期化します。
            if (Items.Count == 0) // 初期化がまだの場合のみ実行
            {
                for (int i = 0; i < MaxSlots; i++)
                {
                    Items.Add(null);
                }
            }
            Debug.Log("InventorySystemが初期化されました。");
        }

        /// <summary>
        /// 指定されたインデックスがインベントリスロットの有効な範囲内にあるかどうかを確認します。
        /// </summary>
        /// <param name="index">確認するインデックス。</param>
        /// <returns>インデックスが有効な場合はtrue、そうでない場合はfalse。</returns>
        private bool IsValidIndex(int index)
        {
            return index >= 0 && index < MaxSlots;
        }

        /// <summary>
        /// アイテムをインベントリに追加しようと試みます。
        /// ユーティリティアイテムの場合はスタックを試み、それ以外またはスタックできない場合は空きスロットに追加します。
        /// </summary>
        /// <param name="itemToAdd">追加するアイテム。</param>
        /// <returns>追加に成功した場合はtrue、そうでない場合はfalse。</returns>
        public bool AddItem(ItemObject itemToAdd)
        {
            if (itemToAdd == null)
            {
                Debug.LogWarning("追加しようとしたアイテムがnullです。");
                return false;
            }

            // アイテム追加時に CurrentStack が0以下なら1に設定
            if (itemToAdd.CurrentStack <= 0)
            {
                itemToAdd.CurrentStack = 1;
            }

            // 同じ種類のユーティリティアイテムを探してスタックする
            if (itemToAdd.ItemType == ItemType.Utility)
            {
                int existingUtilitySlot = -1;
                for (int i = 0; i < MaxSlots; i++)
                {
                    if (Items[i] != null && Items[i].ItemId == itemToAdd.ItemId && Items[i].ItemType == ItemType.Utility)
                    {
                        existingUtilitySlot = i;
                        break; // 同じ種類のユーティリティアイテムが既にある
                    }
                }

                if (existingUtilitySlot != -1) // 同じ種類のユーティリティアイテムが既に存在する
                {
                    if (Items[existingUtilitySlot].CurrentStack < Items[existingUtilitySlot].MaxStack)
                    {
                        if (Items[existingUtilitySlot].StackItem(itemToAdd))
                        {
                            // StackItem内で新しいアイテムのOwnerが設定されるか、
                            // またはitemToAddが消費されるため、ここでは既存アイテムのOwnerは変更しない。
                            // StackItemが成功した場合、itemToAddは実質的に既存アイテムの一部となる。
                            // もしitemToAddのOwnerを設定する必要があるなら、StackItemの内部で行うべき。
                            // ここでは、既存スロットのアイテムのOwnerが既にプレイヤーであることを前提とする。
                            // Items[existingUtilitySlot].Owner = _playerObject; // 必要に応じてコメント解除またはStackItem内で処理
                            Debug.Log($"{itemToAdd.ItemName} を既存のスロット {existingUtilitySlot} にスタックしました。現在のスタック数: {Items[existingUtilitySlot].CurrentStack}");
                            OnInventoryChanged?.Invoke();
                            return true;
                        }
                        else
                        {
                            // スタックに失敗した場合（通常は起こらないはずだが、念のため）
                            Debug.LogWarning($"{itemToAdd.ItemName} の既存スロットへのスタックに失敗しました。");
                            return false;
                        }
                    }
                    else
                    {
                        // 既に存在するユーティリティアイテムのスタックが満杯
                        Debug.Log($"{itemToAdd.ItemName} は既にインベントリに存在し、スタックが満杯のため追加できませんでした。");
                        return false; // 新しいスロットには追加しない
                    }
                }
                // 同じ種類のユーティリティアイテムが存在しない場合は、通常の空きスロットへの追加処理に進む
            }

            // 空きスロットを探して追加する (ツールアイテム、または新規のユーティリティアイテムの場合)
            for (int i = 0; i < MaxSlots; i++)
            {
                if (Items[i] == null)
                {
                    Items[i] = itemToAdd;
                    itemToAdd.Owner = _playerObject; // アイテムの所有者を設定
                    itemToAdd.transform.SetParent(transform); // インベントリの子オブジェクトとして管理
                    itemToAdd.gameObject.SetActive(false);    // ワールドからは非表示
                    Debug.Log($"{itemToAdd.ItemName} をスロット {i} に追加しました。");
                    OnInventoryChanged?.Invoke();
                    if (SelectedItemIndex == -1) // 何も選択されていなければ、追加したアイテムを選択する
                    {
                        SelectItemByIndex(i);
                    }
                    return true;
                }
            }

            Debug.Log($"インベントリに空きがありません。{itemToAdd.ItemName} を追加できませんでした。");
            return false;
        }

        /// <summary>
        /// 指定されたインデックスのアイテムをインベントリから削除（ドロップ）します。
        /// ユーティリティアイテムでisAllがfalseの場合、1つだけドロップします。
        /// </summary>
        /// <param name="index">削除するアイテムのインデックス。</param>
        /// <param name="dropPosition">アイテムをドロップするワールド座標。</param>
        /// <param name="isAll">ユーティリティアイテムの場合、スタック全体をドロップするかどうか。</param>
        /// <returns>ドロップされたItemObject。ドロップに失敗した場合はnull。</returns>
        public ItemObject RemoveItem(int index, Vector3 dropPosition, bool isAll = false)
        {
            if (!IsValidIndex(index) || Items[index] == null)
            {
                Debug.LogWarning($"インデックス {index} には削除できるアイテムが存在しません。");
                return null;
            }

            ItemObject itemToProcess = Items[index];

            if (itemToProcess.ItemType == ItemType.Utility && !isAll && itemToProcess.CurrentStack > 1)
            {
                // スタックから1つだけ分離してドロップ
                ItemObject droppedInstance = itemToProcess.GetDropItem(false); // 1つ分の新しいインスタンスを取得
                if (droppedInstance != null)
                {
                    droppedInstance.Owner = null; // ドロップされたアイテムの所有者を解除
                    droppedInstance.transform.SetParent(null);
                    droppedInstance.transform.position = dropPosition;
                    droppedInstance.gameObject.SetActive(true);
                    Debug.Log($"{itemToProcess.ItemName} を1つドロップしました。残りスタック数: {itemToProcess.CurrentStack}");
                    // itemToProcess (インベントリに残るアイテム) のOwnerは変更しない
                    
                    // スタックが0になったらアイテムをインベントリから削除
                    if (itemToProcess.CurrentStack <= 0)
                    {
                        Items[index] = null;
                        if (SelectedItemIndex == index)
                        {
                            DeselectItem();
                        }
                    }
                    OnInventoryChanged?.Invoke();
                    return droppedInstance;
                }
                Debug.LogError($"{itemToProcess.ItemName} の一部ドロップに失敗しました。");
                return null;
            }
            else
            {
                // アイテム全体をドロップ (ツールアイテム、またはスタック全体)
                Items[index] = null; // スロットを空にする
                itemToProcess.Owner = null; // ドロップされたアイテムの所有者を解除
                itemToProcess.transform.SetParent(null);
                itemToProcess.transform.position = dropPosition;
                itemToProcess.gameObject.SetActive(true);
                Debug.Log($"{itemToProcess.ItemName} をスロット {index} から全てドロップしました。");
                OnInventoryChanged?.Invoke();

                if (SelectedItemIndex == index)
                {
                    DeselectItem(); // 選択されていたアイテムがドロップされたので選択解除
                }
                return itemToProcess;
            }
        }

        /// <summary>
        /// 指定されたインデックスのアイテムをインベントリから削除し、破棄します。
        /// ユーティリティアイテムでisAllがfalseの場合、1つだけ削除します。
        /// </summary>
        /// <param name="index">削除するアイテムのインデックス。</param>
        /// <param name="isAll">ユーティリティアイテムの場合、スタック全体を削除するかどうか。</param>
        /// <returns>削除が成功した場合はtrue、そうでない場合はfalse。</returns>
        public bool DestroyItem(int index, bool isAll = false)
        {
            if (!IsValidIndex(index) || Items[index] == null)
            {
                Debug.LogWarning($"インデックス {index} には削除できるアイテムが存在しません。");
                return false;
            }

            ItemObject itemToProcess = Items[index];

            if (itemToProcess.ItemType == ItemType.Utility && !isAll && itemToProcess.CurrentStack > 1)
            {
                // スタックから1つだけ削除
                itemToProcess.CurrentStack--;
                Debug.Log($"{itemToProcess.ItemName} を1つ削除しました。残りスタック数: {itemToProcess.CurrentStack}");
                
                // スタックが0になったらアイテムをインベントリから削除
                if (itemToProcess.CurrentStack <= 0)
                {
                    Items[index] = null;
                    Destroy(itemToProcess.gameObject);
                    
                    if (SelectedItemIndex == index)
                    {
                        DeselectItem();
                    }
                }
                OnInventoryChanged?.Invoke();
                return true;
            }
            else
            {
                // アイテム全体を削除 (ツールアイテム、またはスタック全体)
                Items[index] = null; // スロットを空にする
                
                // アイテムをUnityシーンから削除
                Destroy(itemToProcess.gameObject);
                
                Debug.Log($"{itemToProcess.ItemName} をスロット {index} から削除しました。");
                OnInventoryChanged?.Invoke();

                if (SelectedItemIndex == index)
                {
                    DeselectItem(); // 選択されていたアイテムが削除されたので選択解除
                }
                return true;
            }
        }

        /// <summary>
        /// 指定されたインデックスのスロットのアイテムを、新しいアイテムと交換します。
        /// 元のアイテムは指定された位置にドロップされます。
        /// </summary>
        /// <param name="indexToReplace">交換対象のインベントリスロットのインデックス。</param>
        /// <param name="newItem">新しくインベントリに入れるアイテム。</param>
        /// <param name="dropPosition">交換で押し出されるアイテムのドロップ位置。</param>
        /// <returns>ドロップされた古いアイテム。交換が行われなかった場合はnull。</returns>
        public ItemObject SwapItem(int indexToReplace, ItemObject newItem, Vector3 dropPosition)
        {
            if (!IsValidIndex(indexToReplace))
            {
                Debug.LogWarning($"インデックス {indexToReplace} は無効なため、アイテム交換できません。");
                if (newItem != null)
                {
                    newItem.Owner = null; // シーンに残留する可能性があるので念のため
                    Destroy(newItem.gameObject);
                }
                return null;
            }
            if (newItem == null)
            {
                Debug.LogWarning("交換する新しいアイテムがnullのため、アイテム交換できません。");
                return null;
            }

            ItemObject oldItem = Items[indexToReplace]; // 元々スロットにあったアイテム

            Items[indexToReplace] = newItem; // 新しいアイテムをスロットに設定
            newItem.Owner = _playerObject; // 新しいアイテムの所有者を設定
            newItem.transform.SetParent(transform);
            newItem.gameObject.SetActive(false);
            Debug.Log($"{newItem.ItemName} をスロット {indexToReplace} にセットしました。");

            if (oldItem != null) // 元のアイテムがあればドロップ処理
            {
                oldItem.Owner = null; // ドロップされる古いアイテムの所有者を解除
                oldItem.transform.SetParent(null);
                oldItem.transform.position = dropPosition;
                oldItem.gameObject.SetActive(true);
                Debug.Log($"{oldItem.ItemName} をインベントリからドロップしました（交換）。");
            }

            OnInventoryChanged?.Invoke();
            // 交換後、新しいアイテムを選択状態にするか、またはインベントリが空だった場合は最初のアイテムを選択
            if (SelectedItemIndex == indexToReplace || SelectedItemIndex == -1 || Items[SelectedItemIndex] == null)
            {
                SelectItemByIndex(indexToReplace);
            }
            return oldItem;
        }


        /// <summary>
        /// 指定されたインデックスのアイテムを選択します。
        /// </summary>
        /// <param name="index">選択するアイテムのインデックス。</param>
        public void SelectItemByIndex(int index)
        {
            if (!IsValidIndex(index) || Items[index] == null)
            {
                // 無効なインデックスや空のスロットを指定された場合は何もしないか、選択解除を検討
                // Debug.LogWarning($"インデックス {index} のアイテムは選択できません。");
                return;
            }

            if (SelectedItemIndex == index) return; // 既に選択されている場合は何もしない

            SelectedItemIndex = index;
            Debug.Log($"{Items[SelectedItemIndex].ItemName} (スロット {index}) を選択しました。");
            OnSelectedItemChanged?.Invoke(SelectedItem);
            OnInventoryChanged?.Invoke(); // 選択状態の変更もUIに影響する可能性があるため通知
        }

        /// <summary>
        /// アイテムの選択を解除します。
        /// </summary>
        public void DeselectItem()
        {
            if (SelectedItemIndex != -1)
            {
                SelectedItemIndex = -1;
                Debug.Log("アイテムの選択を解除しました。");
                OnSelectedItemChanged?.Invoke(null);
                OnInventoryChanged?.Invoke();
            }
        }

        /// <summary>
        /// 次の有効なアイテムを選択します（インデックス増加方向、末尾の次は先頭へループ）。
        /// </summary>
        public void SelectNextItem()
        {
            if (Items.TrueForAll(item => item == null)) return; // アイテムが一つもなければ何もしない

            int startIndex = SelectedItemIndex == -1 ? 0 : SelectedItemIndex; // 未選択時は0から
            int newIndex = startIndex;
            do
            {
                newIndex = (newIndex + 1) % MaxSlots;
                if (Items[newIndex] != null)
                {
                    SelectItemByIndex(newIndex);
                    return;
                }
            } while (newIndex != startIndex); // 一周しても見つからなければ何もしない
        }

        /// <summary>
        /// 前の有効なアイテムを選択します（インデックス減少方向、先頭の前は末尾へループ）。
        /// </summary>
        public void SelectPreviousItem()
        {
            if (Items.TrueForAll(item => item == null)) return; // アイテムが一つもなければ何もしない

            int startIndex = SelectedItemIndex == -1 ? MaxSlots -1 : SelectedItemIndex; // 未選択時は最後から
            int newIndex = startIndex;
            do
            {
                newIndex = (newIndex - 1 + MaxSlots) % MaxSlots;
                if (Items[newIndex] != null)
                {
                    SelectItemByIndex(newIndex);
                    return;
                }
            } while (newIndex != startIndex); // 一周しても見つからなければ何もしない
        }

        /// <summary>
        /// 現在選択されているアイテムを使用します。
        /// </summary>
        /// <param name="playerInteract">アイテム使用の起点となるPlayerInteractのインスタンス。</param>
        public void UseSelectedItem(Player.PlayerInteract playerInteract)
        {
            if (SelectedItem != null)
            {
                Debug.Log($"{SelectedItem.ItemName} を使用します。");
                SelectedItem.UseItem(_playerObject, playerInteract); // ItemObjectのUseItemを呼び出す

                // アイテム使用後にスタックが0になったか確認し、必要であれば削除
                // SelectedItemがUseItem内で変更される可能性を考慮し、インデックスでアクセス
                int usedItemIndex = SelectedItemIndex;
                if (IsValidIndex(usedItemIndex) && Items[usedItemIndex] != null && Items[usedItemIndex].CurrentStack <= 0)
                {
                    ItemObject usedItem = Items[usedItemIndex]; // デバッグ用に保持
                    Items[usedItemIndex] = null;
                    Debug.Log($"{usedItem.ItemName} のスタックが0になったため、インベントリから削除しました。");
                    DeselectItem(); // アイテムがなくなったので選択解除 (内部でOnSelectedItemChangedとOnInventoryChangedが呼ばれる)
                }
                else
                {
                    // スタックが残っている場合でも、UI更新のためにイベントを呼ぶ
                    OnInventoryChanged?.Invoke(); 
                }
            }
            else
            {
                Debug.Log("使用できるアイテムが選択されていません。");
            }
        }

        /// <summary>
        /// インベントリが満杯かどうかを確認します。
        /// </summary>
        /// <returns>インベントリに空きスロットがない場合はtrue、そうでない場合はfalse。</returns>
        public bool IsFull()
        {
            for (int i = 0; i < MaxSlots; i++)
            {
                if (Items[i] == null)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 指定されたアイテムIDのユーティリティアイテムが、これ以上スタックできない状態か確認します。
        /// </summary>
        public bool IsUtilityItemStackFull(int itemId)
        {
            for (int i = 0; i < MaxSlots; i++)
            {
                if (Items[i] != null && Items[i].ItemId == itemId && Items[i].ItemType == ItemType.Utility)
                {
                    if (Items[i].CurrentStack < Items[i].MaxStack)
                        return false; // まだスタックできるスロットがある
                }
            }
            // スタックできるスロットがないか、該当アイテムがそもそもない場合
            // ここでは「これ以上拾えない」の判定なので、該当アイテムがあって全てスタックMAXの場合にtrueを返したい
            bool foundItem = false;
            bool allStacksFull = true;
            for (int i = 0; i < MaxSlots; i++)
            {
                if (Items[i] != null && Items[i].ItemId == itemId && Items[i].ItemType == ItemType.Utility)
                {
                    foundItem = true;
                    if (Items[i].CurrentStack < Items[i].MaxStack)
                    {
                        allStacksFull = false;
                        break;
                    }
                }
            }
            return foundItem && allStacksFull;
        }
    }
}
