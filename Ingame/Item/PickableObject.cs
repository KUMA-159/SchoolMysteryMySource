using SchoolMystery.Player;
using UnityEngine;

namespace SchoolMystery.Item
{
    /// <summary>
    /// プレイヤーが拾って保持できるオブジェクトの基底クラス。
    /// インベントリには格納されません。
    /// </summary>
    public class PickableObject : MonoBehaviour, IInteractable
    {
        public TargetType TargetType => TargetType.Pickable;


        public InteractActionType ActionType { get => _actionType; set => _actionType = value; }

        [SerializeField]
        private InteractActionType _actionType = InteractActionType.PickUp;

        /// <summary>
        /// プレイヤーによって保持されているかどうかを示します。
        /// </summary>
        public bool IsPickedUp { get; protected set; } = false;

        /// <summary>
        /// このオブジェクトを保持しているキャラクターのTransform。
        /// </summary>
        protected Transform HolderTransform;

        /// <summary>
        /// プレイヤーがこのオブジェクトとインタラクトした際のデフォルト処理。
        /// 通常、PlayerInteractスクリプトからPickUpメソッドが呼び出されます。
        /// </summary>
        public virtual void Interact(PlayerInteract interact)
        {
            Debug.Log($"インタラクトしました。PlayerInteract側でPickUp/Drop処理を呼び出してください。");
        }

        public void OnFocus() { }

        /// <summary>
        /// このオブジェクトを拾い上げる処理。
        /// </summary>
        /// <param name="holder">このオブジェクトを保持するキャラクターのTransform。</param>
        public virtual void PickUp(Transform holder)
        {
            if (IsPickedUp) return;

            IsPickedUp = true;
            HolderTransform = holder;

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true; // 物理挙動を無効化
            }
            transform.SetParent(holder); // 指定されたholderの子オブジェクトになる
            // 必要に応じて、holderに対する相対位置・回転をここで調整
            //例: transform.localPosition = new Vector3(0, 0, 1f); 
            //    transform.localRotation = Quaternion.Euler(0, 90, 0);
            Debug.Log($"拾った。");
        }

        /// <summary>
        /// このオブジェクトを離す処理。
        /// </summary>
        public virtual void Drop()
        {
            if (!IsPickedUp) return;

            IsPickedUp = false;
            transform.SetParent(null); // 親オブジェクトとの親子関係を解除

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false; // 物理挙動を再度有効化
                // 必要に応じて、離した際の力やトルクをここで加える
                //例: rb.AddForce(HolderTransform.forward * 5f, ForceMode.Impulse);
            }
            HolderTransform = null;
            Debug.Log($"離した。");
        }

        /// <summary>
        /// このオブジェクトを使用する際の処理。
        /// 継承先で具体的な使用方法を実装します。
        /// </summary>
        /// <param name="user">このオブジェクトを使用するプレイヤーのPlayerInteractコンポーネント。</param>
        public virtual void Use(PlayerInteract user)
        {
            Debug.Log($"使用しようとしましたが、具体的な使用方法が実装されていません。");
        }

        /// <summary>
        /// 保持されている間の毎フレームの更新処理。
        /// PickUp時に親オブジェクトが設定されていれば、追従処理は不要な場合があります。
        /// </summary>
        protected virtual void Update()
        {
            if (IsPickedUp && HolderTransform != null)
            {
                // 例: 特定のオフセットを保って追従する場合など、追加の処理があればここに記述
                // transform.position = HolderTransform.position + HolderTransform.forward * 1.0f;
            }
        }
    }
}
