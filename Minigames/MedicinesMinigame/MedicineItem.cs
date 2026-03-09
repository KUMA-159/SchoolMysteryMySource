using SchoolMystery.Minigame;
using SchoolMystery.Player;
using System.Linq;
using UnityEngine;

namespace SchoolMystery.Item
{
    /// <summary>
    /// 使用するとHPを回復するアイテムのクラス。
    /// </summary>
    public class MedicineItem : ItemObject
    {
        [Header("回復設定")]
        [Tooltip("このアイテムを使用したときに回復するHPの量。")]
        [SerializeField]
        private int _healingAmount = 30;

        /// <summary>
        /// アイテムを使用したときの処理をオーバーライドします。
        /// </summary>
        /// <param name="owner">アイテムを所有しているプレイヤー。</param>
        /// <param name="user">アイテムを使用したプレイヤーのインタラクションコンポーネント。</param>
        public override void UseItem(PlayerObject owner, PlayerInteract user)
        {
            if (owner == null)
            {
                Debug.LogError("プレイヤーが見つかりません。回復処理を中断します。");
                return;
            }

            // プレイヤーのHPを回復
            owner.Health += _healingAmount;
            Debug.Log($"{owner.name} のHPが {_healingAmount} 回復しました。現在のHP: {owner.Health}");

            // 近傍の MedicinesMinigame を検索して完了を通知（名前のランダム化に依存しない）
            var minigame = FindNearestMedicinesMinigame(owner);
            if (minigame != null)
            {
                minigame.CompleteMinigame();
            }
            else
            {
                Debug.LogWarning("MedicinesMinigame が見つかりませんでした。完了通知はスキップされました。");
            }

            // 使用したアイテムをインベントリから消費
            var inv = user != null ? user.PlayerObject?.InventorySystem : owner.InventorySystem;
            if (inv != null && inv.SelectedItemIndex != -1)
            {
                // ユーティリティなら1つだけ、その他は全て削除
                bool isUtility = ItemType == ItemType.Utility;
                inv.DestroyItem(inv.SelectedItemIndex, isAll: !isUtility);
            }
        }

        private MedicinesMinigame FindNearestMedicinesMinigame(PlayerObject owner)
        {
            var all = Object.FindObjectsOfType<MedicinesMinigame>();
            if (all == null || all.Length == 0) return null;
            var pos = owner.transform.position;
            return all
                .OrderBy(g => Vector3.SqrMagnitude(g.transform.position - pos))
                .FirstOrDefault();
        }
    }
}
