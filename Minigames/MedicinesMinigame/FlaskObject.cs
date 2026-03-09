using SchoolMystery.Item;
using SchoolMystery.Player;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace SchoolMystery.Minigame
{
    /// <summary>
    /// フラスコアイテムの処理を行うクラス
    /// </summary>
    public class FlaskObject : MonoBehaviour, IInteractable
    {
        public TargetType TargetType => TargetType.Action;
        public InteractActionType ActionType { get; private set; } = InteractActionType.DropOff;

        [Header("混合結果設定")]
        [SerializeField]
        private ItemObject _successItemPrefab; // 正しい組み合わせの場合に生成するアイテム
        [SerializeField]
        private ItemObject _failureItemPrefab; // 間違った組み合わせの場合に生成するアイテム

        private List<int> _requiredItemIds = new List<int>();
        private List<string> _requiredItemNames = new List<string>();
        private List<int> _containedItemIds = new List<int>(); // 投入されたフラスコを記録
        private bool _isProcessing = false;

        // 使用許可リスト（MedicinesMinigame で登録された Flask の ItemId）
        private readonly HashSet<int> _allowedFlaskIdSet = new HashSet<int>();

        /// <summary>
        /// Minigame から選ばれた必要フラスコ（IDと名前）を受け取る
        /// </summary>
        public void SetRequiredFlasks(IEnumerable<ItemObject> selected, ItemObject[] AllFlask)
        {
            _requiredItemIds.Clear();
            _requiredItemNames.Clear();
            if (selected != null)
            {
                foreach (var f in selected)
                {
                    if (f == null) continue;
                    _requiredItemIds.Add(f.ItemId);
                    _requiredItemNames.Add(string.IsNullOrEmpty(f.ItemName) ? "Unnamed" : f.ItemName);
                }
            }

            _allowedFlaskIdSet.Clear();
            if (AllFlask != null)
            {
                foreach (var f in AllFlask)
                {
                    if (f == null) continue;
                    _allowedFlaskIdSet.Add(f.ItemId);
                }
            }
        }

        private string GetNameById(int id)
        {
            int idx = _requiredItemIds.IndexOf(id);
            if (idx >= 0 && idx < _requiredItemNames.Count)
            {
                return _requiredItemNames[idx];
            }
            return $"ID:{id}";
        }

        /// <summary>
        /// プレイヤーがこのオブジェクトとインタラクトしたときに呼び出されます。
        /// </summary>
        public void Interact(PlayerInteract playerInteract)
        {
            if (_isProcessing) return;

            var inventorySystem = playerInteract.PlayerObject.InventorySystem;
            if (inventorySystem == null)
            {
                Debug.LogError("インベントリシステムが見つかりません。");
                return;
            }

            // インベントリ内のすべてのアイテムIDを取得
            var inventoryItemIds = inventorySystem.Items
                .Where(item => item != null)
                .Select(item => item.ItemId)
                .ToList();

            // 材料が何もない場合は何もしない
            if (inventoryItemIds.Count == 0)
            {
                Debug.Log("インベントリにアイテムがありません。");
                return;
            }

            ItemObject selectedItem = inventorySystem.SelectedItem;

            if (selectedItem == null || !(selectedItem is ItemObject))
            {
                Debug.Log("フラスコが選択されていません。");
                return;
            }

            // Minigameで登録されていないアイテムは使用不可
            if (_allowedFlaskIdSet.Count > 0 && !_allowedFlaskIdSet.Contains(selectedItem.ItemId))
            {
                Debug.LogWarning($"このアイテム(ID:{selectedItem.ItemId})はこのミニゲームでは使用できません。");
                return;
            }

            // アイテムを格納し、成否を判定
            StartCoroutine(ProcessMixing(inventorySystem, selectedItem));
        }

        private System.Collections.IEnumerator ProcessMixing(InventorySystem inventorySystem, ItemObject itemToAdd)
        {
            _isProcessing = true;

            // 許可されていないIDならここでも早期リターン
            if (_allowedFlaskIdSet.Count > 0 && !_allowedFlaskIdSet.Contains(itemToAdd.ItemId))
            {
                Debug.LogWarning($"このアイテム(ID:{itemToAdd.ItemId})はこのミニゲームでは使用できません。");
                _isProcessing = false;
                yield break;
            }

            // アイテムを内部リストに追加し、インベントリから削除
            _containedItemIds.Add(itemToAdd.ItemId);
            inventorySystem.DestroyItem(inventorySystem.SelectedItemIndex, true);

            // アニメーションやエフェクトの待機時間（ダミー）
            yield return new WaitForSeconds(1.0f);

            var requiredSet = new HashSet<int>(_requiredItemIds);
            var containedSet = new HashSet<int>(_containedItemIds);

            // 失敗条件：不正なアイテムが含まれている
            if (_containedItemIds.Any(id => !requiredSet.Contains(id)))
            {
                // 失敗処理
                HandleMixingResult(inventorySystem, false);
            }
            // 成功条件：必要なアイテムがすべて揃っている
            else if (requiredSet.SetEquals(containedSet))
            {
                // 成功処理
                HandleMixingResult(inventorySystem, true);
            }
            // 途中経過
            else
            {
                var containedItemNames = _containedItemIds
                    .Select(id => GetNameById(id))
                    .ToList();
                Debug.Log($"フラスコを投入しました。現在の内容: {string.Join(", ", containedItemNames)}");
            }

            _isProcessing = false;
        }

        private static void EnsureInventorySlots(InventorySystem inventorySystem)
        {
            if (inventorySystem?.Items == null) return;
            if (inventorySystem.Items.Count < InventorySystem.MaxSlots)
            {
                for (int i = inventorySystem.Items.Count; i < InventorySystem.MaxSlots; i++)
                {
                    inventorySystem.Items.Add(null);
                }
            }
        }

        private void HandleMixingResult(InventorySystem inventorySystem, bool isCorrect)
        {
            // 結果アイテムを生成
            ItemObject resultPrefab = isCorrect ? _successItemPrefab : _failureItemPrefab;
            if (resultPrefab == null)
            {
                Debug.LogWarning("結果プレハブが設定されていません。");
                return;
            }

            ItemObject resultItem = Instantiate(resultPrefab);

            // 念のためインベントリのスロットを初期化しておく（未初期化環境対策）
            EnsureInventorySlots(inventorySystem);

            // 追加を試行
            bool added = inventorySystem.AddItem(resultItem);
            if (!added)
            {
                // 手動で空きスロットに格納を試みる
                int emptyIndex = -1;
                for (int i = 0; i < InventorySystem.MaxSlots; i++)
                {
                    if (inventorySystem.Items[i] == null)
                    {
                        emptyIndex = i;
                        break;
                    }
                }

                if (emptyIndex != -1)
                {
                    inventorySystem.Items[emptyIndex] = resultItem;
                    resultItem.Owner = inventorySystem.GetComponent<PlayerObject>();
                    resultItem.transform.SetParent(inventorySystem.transform);
                    resultItem.gameObject.SetActive(false);
                    Debug.Log($"結果アイテムをスロット {emptyIndex} に手動で追加しました。");
                    // 選択が未設定なら選択してUI更新を発火
                    if (inventorySystem.SelectedItemIndex == -1)
                    {
                        inventorySystem.SelectItemByIndex(emptyIndex);
                    }
                    else
                    {
                        // OnInventoryChanged を発火できないため、ログのみ
                    }
                    return;
                }

                Debug.LogWarning("結果アイテムをインベントリに追加できませんでした（満杯か設定不備の可能性）。ワールドにドロップします。");
                // フォールバック: 目の前にドロップ
                resultItem.Owner = null;
                resultItem.transform.SetParent(null);
                var baseTransform = inventorySystem.transform;
                resultItem.transform.position = baseTransform.position + baseTransform.forward * 0.75f + Vector3.up * 0.5f;
                resultItem.gameObject.SetActive(true);
            }
        }

        public void OnFocus() { }
    }
}