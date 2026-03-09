using UnityEngine;
using UnityEngine.InputSystem;
using SchoolMystery.Player;
using Unity.VisualScripting;



namespace SchoolMystery.Player
{
    [RequireComponent(typeof(PlayerObject))]
    public class PlayerBrain : MonoBehaviour
    {
        /// <summary> プレイヤーのコア機能を提供するPlayerObjectの参照 </summary>
        private PlayerObject player_object_;
        /// <summary> Unity Input Systemのアクションマップ </summary>
        private PlayerInputActions input_actions_;



        private void Awake()
        {
            player_object_ = GetComponent<PlayerObject>();
            if (player_object_ == null)
            {
                Debug.LogError("PlayerObject がアタッチされていません。PlayerBrain は動作できません。");
                enabled = false;
                return;
            }

            input_actions_ = new PlayerInputActions();
        }

        private void OnEnable()
        {
            // // カメラ有効化とカーソルロック (仮実装)
            // // TODO: 将来的には専用のカメラ制御スクリプトに移行する
            // if (player_object_ != null && player_object_.transform.childCount > 0)
            // {
            //     Camera playerCamera = player_object_.transform.GetChild(0).GetComponent<Camera>();
            //     if (playerCamera != null)
            //     {
            //         playerCamera.gameObject.SetActive(true);
            //         Debug.Log("プレイヤーカメラを有効化しました。");
            //     }
            //     else
            //     {
            //         Debug.LogWarning("プレイヤーオブジェクトの子にカメラが見つかりませんでしたが、GetChild(0)にCameraコンポーネントがありません。");
            //     }
            // }
            // else if (player_object_ != null)
            // {
            //     Debug.LogWarning("プレイヤーオブジェクトに子オブジェクトが存在しません。カメラの有効化ができませんでした。");
            // }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false; // カーソルを非表示にする
            Debug.Log("カーソルをロックし、非表示にしました。");

            input_actions_.Player.Enable();

            // --- Player Action Map ---
            input_actions_.Player.Move.performed += OnMove;
            input_actions_.Player.Move.canceled += OnMove;

            input_actions_.Player.Look.performed += OnLook;

            input_actions_.Player.Interact.performed += OnInteract;
            // input_actions_.Player.Crouch.performed += OnCrouch; // performed と canceled で処理
            input_actions_.Player.Crouch.performed += OnCrouch;
            input_actions_.Player.Crouch.canceled += OnCrouch; // しゃがみ解除用
            input_actions_.Player.Jump.performed += OnJump;

            input_actions_.Player.Sprint.performed += OnSprint;
            input_actions_.Player.Sprint.canceled += OnSprint;

            input_actions_.Player.UseItem.performed += OnUseItem;
            input_actions_.Player.DropItem.performed += OnDropItemPerformed; // メソッド名を変更

            input_actions_.Player.SelectSlot1.performed += OnSelectSlot1;
            input_actions_.Player.SelectSlot2.performed += OnSelectSlot2;
            input_actions_.Player.SelectSlot3.performed += OnSelectSlot3;
            input_actions_.Player.SelectSlot4.performed += OnSelectSlot4;
            input_actions_.Player.SelectSlot5.performed += OnSelectSlot5;
            input_actions_.Player.SelectSlot6.performed += OnSelectSlot6;

            input_actions_.Player.Previous.performed += OnPrevious;
            input_actions_.Player.Next.performed += OnNext;

            // Previous/Next はインベントリ操作として PlayerInteract 側で MouseWheel と共に処理される想定
            // もし個別の入力として必要であればコールバックを追加
            // input_actions_.Player.Previous.performed += OnPreviousItem;
            // input_actions_.Player.Next.performed += OnNextItem;
        }

        private void OnDisable()
        {
            input_actions_.Player.Disable();

            input_actions_.Player.Move.performed -= OnMove;
            input_actions_.Player.Move.canceled -= OnMove;

            input_actions_.Player.Look.performed -= OnLook;

            input_actions_.Player.Interact.performed -= OnInteract;
            // input_actions_.Player.Crouch.performed -= OnCrouch;
            input_actions_.Player.Crouch.performed -= OnCrouch;
            input_actions_.Player.Crouch.canceled -= OnCrouch;
            input_actions_.Player.Jump.performed -= OnJump;

            input_actions_.Player.Sprint.performed -= OnSprint;
            input_actions_.Player.Sprint.canceled -= OnSprint;

            input_actions_.Player.UseItem.performed -= OnUseItem;
            input_actions_.Player.DropItem.performed -= OnDropItemPerformed;

            input_actions_.Player.SelectSlot1.performed -= OnSelectSlot1;
            input_actions_.Player.SelectSlot2.performed -= OnSelectSlot2;
            input_actions_.Player.SelectSlot3.performed -= OnSelectSlot3;
            input_actions_.Player.SelectSlot4.performed -= OnSelectSlot4;
            input_actions_.Player.SelectSlot5.performed -= OnSelectSlot5;
            input_actions_.Player.SelectSlot6.performed -= OnSelectSlot6;

            input_actions_.Player.Previous.performed -= OnPrevious;
            input_actions_.Player.Next.performed -= OnNext;
        }

        private void OnDestroy()
        {

            input_actions_?.Dispose();
        }



        // --- 入力コールバックメソッド ---

        /// <summary>
        /// 移動入力が検出されたときに呼び出される
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnMove(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.MoveController == null) return;
            Vector2 moveInput = context.ReadValue<Vector2>();
            player_object_.MoveController.SetMoveInput(moveInput);
            // Debug.Log($"移動入力: {moveInput}"); // 確認後コメントアウト推奨
        }

        /// <summary>
        /// 視点操作入力が検出されたときに呼び出される
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnLook(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.MoveController == null) return;
            Vector2 lookInput = context.ReadValue<Vector2>();
            player_object_.MoveController.SetLookInput(lookInput);
            // Debug.Log($"視点入力: {lookInput}"); // 確認後コメントアウト推奨
        }

        /// <summary>
        /// インタラクト入力が検出されたときに呼び出される
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnInteract(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.Interact == null) return;
            player_object_.Interact.ProcessInteraction();
            Debug.Log("インタラクト入力");
        }

        /// <summary>
        /// しゃがみ入力が検出されたときに呼び出される
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnCrouch(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.MoveController == null) return;
            // しゃがみはトグル式かホールド式かで挙動が変わる
            // ここでは performed で SetCrouch(true), canceled で SetCrouch(false) を呼び出す想定 (ホールド式)
            // もしトグル式にしたい場合は、PlayerMoveController側で状態を反転させるメソッドを用意する
            bool isCrouching = context.ReadValueAsButton(); // performed で true, canceled で false (Hold Interactionの場合)
            player_object_.MoveController.SetCrouch(isCrouching);
            // Debug.Log($"しゃがむ入力: {isCrouching}");
        }

        /// <summary>
        /// ジャンプ入力が検出されたときに呼び出される
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnJump(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.MoveController == null) return;
            if (context.performed) // ジャンプは performed のみで判定
            {
                player_object_.MoveController.RequestJump();
                // Debug.Log("ジャンプ入力");
            }
        }

        /// <summary>
        /// スプリント入力が検出されたときに呼び出される
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSprint(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.MoveController == null) return;
            bool isSprinting = context.ReadValueAsButton(); // performed で true, canceled で false
            player_object_.MoveController.SetSprint(isSprinting);
            // Debug.Log($"スプリント入力: {isSprinting}");
        }

        /// <summary>
        /// アイテム使用入力が検出されたときに呼び出される
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnUseItem(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.Interact == null) return;
            player_object_.Interact.ProcessUseItem();
            Debug.Log("アイテム使用入力");
        }

        // OnDropItem メソッドを OnDropItemPerformed に変更し、内容を修正
        /// <summary>
        /// アイテムドロップ入力が検出されたときに呼び出される。ホールド時間によって全ドロップか一部ドロップかを判定。
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnDropItemPerformed(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.Interact == null) return;

            bool dropAll = false; // デフォルトはタップ操作（一部ドロップ）

            // context.interaction を調べて、どのインタラクションがトリガーされたかを確認
            // UnityEngine.InputSystem.Interactions.HoldInteraction を完全修飾名で指定
            if (context.interaction is UnityEngine.InputSystem.Interactions.HoldInteraction)
            {
                dropAll = true; // HoldInteraction によってトリガーされた場合は全てドロップ
            }
            // TapInteraction によってトリガーされた場合は、dropAll は false のまま

            player_object_.Interact.ProcessDropItem(dropAll);
            // デバッグログにインタラクションのタイプも表示すると問題解決に役立ちます
            string interactionType = context.interaction != null ? context.interaction.GetType().Name : "null";
            Debug.Log($"アイテムドロップ入力 (全て: {dropAll}, interaction: {interactionType})");
        }

        /// <summary>
        /// スロット1選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSelectSlot1(InputAction.CallbackContext context) => SelectSlot(0);
        /// <summary>
        /// スロット2選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSelectSlot2(InputAction.CallbackContext context) => SelectSlot(1);
        /// <summary>
        /// スロット3選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSelectSlot3(InputAction.CallbackContext context) => SelectSlot(2);
        /// <summary>
        /// スロット4選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSelectSlot4(InputAction.CallbackContext context) => SelectSlot(3);
        /// <summary>
        /// スロット5選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSelectSlot5(InputAction.CallbackContext context) => SelectSlot(4);
        /// <summary>
        /// スロット6選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnSelectSlot6(InputAction.CallbackContext context) => SelectSlot(5);

        /// <summary>
        /// 指定されたインベントリスロットを選択
        /// </summary>
        /// <param name="slotIndex">選択するスロットのインデックス。</param>
        private void SelectSlot(int slotIndex)
        {
            if (player_object_ == null || player_object_.Interact == null) return;
            player_object_.InventorySystem.SelectItemByIndex(slotIndex);
            Debug.Log($"スロット {slotIndex + 1} 選択入力");
        }

        /// <summary>
        /// 前のアイテムスロット選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnPrevious(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.Interact == null) return;
            float inputValue = context.ReadValue<float>();
            Debug.Log($"前のアイテム スロット入力: {inputValue}");
            if (inputValue < 0) // 正の値の時のみ実行
            {
                player_object_.InventorySystem.SelectPreviousItem();
                Debug.Log("前のアイテム スロット入力");
            }
        }

        /// <summary>
        /// 次のアイテムスロット選択入力
        /// </summary>
        /// <param name="context">入力アクションのコールバックコンテキスト。</param>
        private void OnNext(InputAction.CallbackContext context)
        {
            if (player_object_ == null || player_object_.Interact == null) return;
            float inputValue = context.ReadValue<float>();
            Debug.Log($"次のアイテム スロット入力: {inputValue}");
            if (inputValue > 0) // 負の値の時のみ実行
            {
                player_object_.InventorySystem.SelectNextItem();
                Debug.Log("次のアイテム スロット入力");
            }
        }
    }
}
