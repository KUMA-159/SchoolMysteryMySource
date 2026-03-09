using SchoolMystery.Item;
using UnityEngine;

namespace SchoolMystery.Player // ネームスペースを SchoolMystery.Player に変更
{
    public class PlayerInteract : MonoBehaviour
    {
        public PlayerObject PlayerObject => _playerObject;
        /// <summary>
        /// 現在のターゲット
        /// </summary>
        public IInteractable CurrentTarget => _currentTarget;
        /// <summary>
        /// ターゲットのタイプ
        /// </summary>
        public TargetType CurrentTargetType => _currentTargetType;
        /// <summary>
        /// ターゲットが特殊な状態にあるかどうか
        /// </summary>
        public InteractState CurrentState => _currentState;
        private IInteractable _currentTarget;
        private TargetType _currentTargetType;
        private InteractState _currentState;
        private IInteractable _previousTarget; // 前フレームのターゲットを記録

        [Header("インタラクション設定")]
        public float interactDistance = 3f;
        public LayerMask interactableLayer;
        public Transform playerCameraTransform;

        [Header("インベントリ関連")]
        public Transform itemDropPoint;

        [Header("ピックアップ関連")]
        public Transform holdPoint;
        private PickableObject _heldObject;
        private int _previousSelectedItemIndex = -1;
        private InventorySystem inventorySystem;
        private PlayerObject _playerObject; // PlayerObject への参照を追加

        /// <summary>
        /// 初期化処理。
        /// </summary>
        /// <param name="playerObject">プレイヤーオブジェクトの参照。</param>
        public void Initialize(PlayerObject playerObject)
        {
            _playerObject = playerObject;
            inventorySystem = playerObject.InventorySystem; // PlayerObject から InventorySystem を取得 
            if (playerCameraTransform == null)
            {
                playerCameraTransform = Camera.main.transform;
                if (playerCameraTransform == null)
                {
                    Debug.LogError("プレイヤーカメラが設定されていません。");
                    enabled = false;
                    return;
                }
            }

            if (itemDropPoint == null)
            {
                itemDropPoint = transform;
            }
            if (holdPoint == null)
            {
                holdPoint = playerCameraTransform;
            }
            Debug.Log("PlayerInteractが初期化されました。");
        }

        private void Update()
        {
            DetectInteractable();
        }

        /// <summary>
        /// プレイヤーの視線方向にあるインタラクト可能なオブジェクトを検出します。
        /// </summary>
        private void DetectInteractable()
        {
            RaycastHit hit;

            // レイキャストでインタラクト可能なオブジェクトを検出
            if (Physics.Raycast(playerCameraTransform.position, playerCameraTransform.forward, out hit, interactDistance, interactableLayer))
            {
                // 現在のターゲットとヒットしたオブジェクトが同じ場合
                var currentMono = _currentTarget as MonoBehaviour;
                if (currentMono != null && hit.collider.gameObject == currentMono.gameObject)
                {
                    // 同じターゲットに対して毎フレームOnFocusを呼び出す
                    _currentTarget.OnFocus();
                    return;
                }

                // 新しいインタラクト対象を検出
                IInteractable interactable = hit.collider.GetComponent<IInteractable>();

                // 前のターゲットと異なる場合は更新
                if (interactable != _currentTarget)
                {
                    // 前のターゲットを保存してから新しいターゲットを設定
                    _previousTarget = _currentTarget;
                    _currentTarget = interactable;

                    if (interactable != null)
                    {
                        _currentTargetType = interactable.TargetType;
                        UpdateState(interactable);

                        // 新しいターゲットにフォーカスした通知
                        interactable.OnFocus();
                    }
                    else
                    {
                        ClearInteractTarget();
                    }
                }
            }
            else
            {
                // レイキャストがヒットしなかった場合はターゲットをクリア
                if (_currentTarget != null)
                {
                    ClearInteractTarget();
                }
            }
        }

        private void UpdateState(IInteractable interactable)
        {
            if (interactable == null)
            {
                _currentState = InteractState.None;
                return;
            }

            switch (interactable.TargetType)
            {
                case TargetType.Item:
                    ItemObject itemObject = interactable as ItemObject;
                    if (itemObject == null || inventorySystem == null)
                    {
                        _currentState = InteractState.None;
                        return;
                    }

                    if (inventorySystem.IsUtilityItemStackFull(itemObject.ItemId) && itemObject.ItemType == ItemType.Utility)
                    {
                        _currentState = InteractState.ItemFull;
                    }
                    else if (inventorySystem.IsFull())
                    {
                        if (inventorySystem.SelectedItem != null)
                        {
                            _currentState = InteractState.ItemChangeble;
                        }
                        else
                        {
                            // インベントリがフルで、何も選択していない場合は拾えない
                            _currentState = InteractState.ItemFull;
                        }
                    }
                    else
                    {
                        _currentState = InteractState.None;
                    }
                    break;

                case TargetType.Pickable:
                    if (_heldObject == null)
                    {
                        _currentState = InteractState.None; // 何も持っていないので拾える
                    }
                    else
                    {
                        _currentState = InteractState.ItemChangeble; // 何か持っているので交換になる
                    }
                    break;

                default:
                    _currentState = InteractState.None;
                    break;
            }
        }

        /// <summary>
        /// インタラクト対象がなくなった場合の処理
        /// </summary>
        private void ClearInteractTarget()
        {
            // 現在のターゲットを保存してからクリア
            _previousTarget = _currentTarget;
            _currentTarget = null;
            _currentTargetType = default;
            _currentState = InteractState.None; // 状態をリセット
        }

        /// <summary>
        /// 現在のターゲットに対してインタラクション処理を実行します。
        /// </summary>
        public void ProcessInteraction()
        {
            if (_currentTarget == null) return;

            IInteractable interactable = _currentTarget;
            if (interactable != null)
            {
                Debug.Log($"とインタラクトしようとしています。タイプ: {interactable.TargetType}");
                interactable.Interact(this);

                switch (interactable.TargetType)
                {
                    case TargetType.Action:
                        Debug.Log("アクションを実行しました。");
                        break;
                    case TargetType.Item:
                        HandleItemInteraction(interactable as ItemObject);
                        break;
                    case TargetType.Pickable:
                        HandlePickableInteraction(interactable as PickableObject);
                        break;
                }
            }
        }

        /// <summary>
        /// ItemObjectとのインタラクションを処理します。アイテムの取得や交換を行います。
        /// </summary>
        /// <param name="itemObject">インタラクト対象のItemObject</param>
        private void HandleItemInteraction(ItemObject itemObject)
        {
            if (itemObject == null || inventorySystem == null) return;


            if (inventorySystem.IsUtilityItemStackFull(itemObject.ItemId) && itemObject.ItemType == ItemType.Utility)
            {
                return;
            }

            if (inventorySystem.AddItem(itemObject))
            {
                Debug.Log($"{itemObject.ItemName} をインベントリに追加しました。");
            }
            else if (inventorySystem.IsFull())
            {
                if (inventorySystem.SelectedItem != null)
                {
                    inventorySystem.SwapItem(inventorySystem.SelectedItemIndex, itemObject, itemDropPoint.position);
                }
            }
        }

        /// <summary>
        /// PickableObjectとのインタラクションを処理します。オブジェクトの保持・ドロップを行います。
        /// </summary>
        /// <param name="pickableObject">
        private void HandlePickableInteraction(PickableObject pickableObject)
        {
            if (pickableObject == null) return;

            if (_heldObject != null) // 何か持っている場合
            {
                if (_heldObject == pickableObject) // 持っているものと同じものにインタラクトした場合
                {
                    DropHeldObject(); // この中で PickableObjectDropped イベントが発行される
                }
                else // 持っているものと違うものにインタラクトした場合
                {
                    DropHeldObject();
                    PickUpObject(pickableObject); // この中で PickableObjectPickedUp イベントが発行される
                }
            }
            else //何も持っていない場合
            {
                PickUpObject(pickableObject); // この中で PickableObjectPickedUp イベントが発行される
            }
        }

        /// <summary>
        /// 指定されたPickableObjectを拾い上げ、保持状態にします。
        /// </summary>
        /// <param name="pickableObject">拾い上げるPickableObject</param>
        private void PickUpObject(PickableObject pickableObject)
        {
            if (pickableObject.IsPickedUp) return;

            _heldObject = pickableObject;
            pickableObject.PickUp(holdPoint);

            // 何か物を持ったら、インベントリの選択を解除し、元の選択を覚えておく
            if (inventorySystem != null && inventorySystem.SelectedItem != null)
            {
                _previousSelectedItemIndex = inventorySystem.SelectedItemIndex;
                inventorySystem.DeselectItem();
            }
            else
            {
                _previousSelectedItemIndex = -1;
            }
        }

        /// <summary>
        /// 現在保持しているPickableObjectを離します。
        /// </summary>
        private void DropHeldObject()
        {
            if (_heldObject == null) return;

            PickableObject droppedObject = _heldObject; // イベントに渡すために保持
            _heldObject.Drop();
            _heldObject = null;

            // 物を離したら、覚えておいたインベントリの選択に戻す
            if (inventorySystem != null && _previousSelectedItemIndex != -1)
            {
                inventorySystem.SelectItemByIndex(_previousSelectedItemIndex);
                _previousSelectedItemIndex = -1;
            }
        }

        /// <summary>
        /// 現在保持しているオブジェクト、またはインベントリで選択されているアイテムを使用します。
        /// </summary>
        public void ProcessUseItem()
        {
            if (_heldObject != null)
            {
                _heldObject.Use(this); // PickableObjectのUseメソッドを呼び出す
            }
            else if (inventorySystem != null && inventorySystem.SelectedItem != null)
            {
                inventorySystem.UseSelectedItem(this); // PlayerInteractのインスタンスを渡す
            }
            else
            {
                Debug.Log("使用するアイテムがありません。");
            }
        }

        /// <summary>
        /// 現在保持しているオブジェクト、またはインベントリで選択されているアイテムをドロップします。
        /// </summary>
        /// <param name="isAll">スタック可能なアイテムの場合、すべてドロップするかどうか。</param>
        public void ProcessDropItem(bool isAll = false)
        {
            if (_heldObject != null)
            {
                DropHeldObject(); // この中でイベント発行
            }
            else if (inventorySystem != null && inventorySystem.SelectedItem != null)
            {
                ItemObject selectedItem = inventorySystem.SelectedItem; // イベントに渡すために保持
                ItemObject droppedItem = inventorySystem.RemoveItem(inventorySystem.SelectedItemIndex, itemDropPoint.position, isAll);
            }
        }


    }

    /// <summary>
    /// 触れる対象の種類
    /// </summary>
    public enum TargetType
    {
        /// <summary>
        /// インテラクトすると何かしらのアクションを起こす
        /// </summary>
        Action,
        /// <summary>
        /// インベントリに格納できるアイテム類
        /// </summary>
        Item,
        /// <summary>
        /// インベントリに格納しない一時的に保持可能なアイテム
        /// </summary>
        Pickable,
    }

    /// <summary>
    /// インタラクト可能なオブジェクトのインターフェース
    /// 必ずタグに"Interactable"を付けること
    /// </summary>
    public interface IInteractable
    {
        TargetType TargetType { get; }
        InteractActionType ActionType { get; }
        void Interact(PlayerInteract playerInteract);

        /// <summary>
        /// プレイヤーがこのオブジェクトにカーソルを合わせたときに呼び出されるメソッド
        /// </summary>
        void OnFocus();
        int GetMaxCount() => 0;
    }

    /// <summary>
    /// IInteractableなオブジェクトに対してどのようなアクションを行えるか定義したenum
    /// </summary>
    public enum InteractActionType
    {
        None,      // アクションなし
        PickUp,    // 拾う
        DropOff,   // 置く
        Open,      // 開く
        Close,     // 閉じる
        Use,       // 使う (汎用的)
        DeliveryCompleted,      // 納品ボックスの完了
        DeliveryValidItem,      // 納品ボックスの有効なアイテム
        DeliveryInValidItem,    // 納品ボックスの無効なアイテム
        DeliveryNone            // 納品するアイテムを持っていない
    }

    public enum InteractState
    {
        None, // 特に状態なし
        ItemFull, //アイテムがいっぱいで拾えない
        ItemChangeble, //インベントリがいっぱいだが、交換できる

    }
}