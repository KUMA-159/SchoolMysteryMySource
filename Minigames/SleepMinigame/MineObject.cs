using SchoolMystery.Player;
using UnityEngine;



namespace SchoolMystery.Item
{
    public class MineObject : ItemObject
    {
        [SerializeField]
        private MineObject MineObj;

        private static void EnableWorldPhysics(ItemObject item)
        {
            if (item == null) return;
            var rb = item.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;          // 物理演算を有効化
                rb.useGravity = true;             // 重力を有効化
                rb.detectCollisions = true;       // 衝突判定を有効化
                rb.linearVelocity = Vector3.zero;       // 速度をリセット
                rb.angularVelocity = Vector3.zero;// 角速度をリセット
                rb.WakeUp();                      // スリープ解除
            }
            var col = item.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = true;
            }
        }

        /// <summary>
        /// アイテムを使用したときの処理をオーバーライドします。
        /// </summary>
        /// <param name="owner">アイテムを所有しているプレイヤー。</param>
        /// <param name="user">アイテムを使用したプレイヤーのインタラクションコンポーネント。</param>
        public override void UseItem(PlayerObject owner, PlayerInteract user)
        {
            // 使用したアイテムを床に落としてからインベントリから消費
            var inv = user != null ? user.PlayerObject?.InventorySystem : owner?.InventorySystem;

            if (inv != null && inv.SelectedItemIndex != -1)
            {
                // ドロップ位置を決定（itemDropPoint優先、無ければプレイヤー前方）
                var dropPos = (user != null && user.itemDropPoint != null)
                    ? user.itemDropPoint.position
                    : owner.transform.position + owner.transform.forward * 0.75f + UnityEngine.Vector3.up * 0.5f;

                // ユーティリティなら1つだけ、その他は全てドロップ（=インベントリから削除）
                bool isUtility = ItemType == ItemType.Utility;
                var dropped = inv.RemoveItem(inv.SelectedItemIndex, dropPos, isAll: !isUtility);

                // 念のため物理を有効化（RemoveItem側でも有効化しているが二重適用は問題なし）
                if (dropped != null)
                {
                    EnableWorldPhysics(dropped);
                }
            }
        }
    }
}