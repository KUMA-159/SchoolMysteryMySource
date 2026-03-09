using SchoolMystery.NetWork;
using Stage;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using SchoolMystery.Item; // 追加: インベントリ内のアイテムを参照



namespace SchoolMystery.Player
{
    public class PlayerMoveController : NetworkBehaviour
    {
        /// <summary> Openアニメーションの再生</summary>
        private static readonly int ANIMATION_WALK_HASH = Animator.StringToHash("PlayerA_Rig|Walk");
        /// <summary> 爆破（ダメージ）アニメーションの再生</summary>
        private static readonly int ANIMATION_RUN_HASH = Animator.StringToHash("PlayerA_Rig|Run");
        /// <summary> 爆破（ダメージ）アニメーションの再生</summary>
        private static readonly int ANIMATION_JUMP_HASH = Animator.StringToHash("PlayerA_Rig|Jump");


        /// <summary> プレイヤーの基本データ </summary>
        private PlayerObject player_object_;
        /// <summary> プレイヤーの子オブジェクトにアタッチされたカメラ </summary>
        private Camera player_camera_;
        /// <summary> キャラクターの移動や衝突を処理するコンポーネント </summary>
        private CharacterController character_controller_;
        /// <summary> デフォルトの移動速度 </summary>
        private float default_move_speed_ = 0f;
        /// <summary> カメラのX軸回転角度 </summary>
        private float rotationX_ = 0f;
        /// <summary> Y軸方向の移動速度</summary>
        private float move_velocityY = 0f;    // move_velocityY_ からリネーム

        /// <summary> 現在のスタミナ値 </summary>
        private float current_stamina_; // スタミナの実値を管理

        /// <summary> プレイヤーの頭部トランスフォーム </summary>
        [SerializeField]
        private Transform playerHead;
        private Animator animator_;

        public float CurrentStamina
        {
            get => current_stamina_;
            set
            {
                current_stamina_ = Mathf.Clamp(value, 0, player_object_.MaxStamina);
            }
        }

        [SerializeField]
        private float moveSpeed = 5f;
        [SerializeField]
        private float runSpeed = 8f;
        [SerializeField]
        private float crouchSpeed = 2.5f;
        [SerializeField]
        private float mouseSensitivity = 2f;
        [SerializeField]
        private float jumpPower = 5f;
        [SerializeField]
        private float headRotationLimit = 60f; // 頭部の回転制限角度

        // インベントリに特定IDがあるとき減速設定
        [Header("Inventory Speed Debuff")]
        [SerializeField]
        private bool enableInventorySpeedDebuff = true;
        [SerializeField, Tooltip("インベントリに含まれていると減速させるアイテムID群")]
        private int[] slowItemIds = new int[0];
        [SerializeField, Tooltip("1個あたりの減速倍率（0〜1）。0.9で1つにつき10%低下")]
        [Range(0.1f, 1f)]
        private float slowMultiplierPerItem = 0.9f;
        [SerializeField, Tooltip("減速の下限（基礎速度に対する倍率）。例えば0.3なら30%未満にはならない")]
        [Range(0.05f, 1f)]
        private float minSpeedMultiplier = 0.3f;

        // 状態管理用変数
        /// <summary> 現在の移動入力値 </summary>
        private Vector2 _currentMoveInput;
        /// <summary> 現在の視点操作入力値 </summary>
        private Vector2 _currentLookInput;
        /// <summary> しゃがみ状態かどうか </summary>
        private bool _isCrouching = false;
        /// <summary> スプリント状態かどうか </summary>
        private bool _isSprinting = false;
        /// <summary> ジャンプが要求されたかどうか </summary>
        private bool _jumpRequested = false;
        /// <summary> 現在の実際の移動速度 </summary>
        private float _currentSpeed;



        /// <summary>
        /// 初期化します。
        /// </summary>
        /// <param name="playerObject">プレイヤーの基本データ</param>
        public void Initialize(PlayerObject playerObject)
        {
            player_object_ = playerObject;
            character_controller_ = GetComponent<CharacterController>();
            if (character_controller_ == null)
            {
                Debug.LogError("CharacterController がアタッチされていません。PlayerMoveController は正しく動作しません。");
                enabled = false;
                return;
            }

            // プレイヤーの子カメラを取得
            player_camera_ = GetComponentInChildren<Camera>();
            if (player_camera_ == null)
            {
                Debug.LogError("プレイヤーの子カメラが見つかりません。カメラ関連の機能が正しく動作しない可能性があります。");
            }

            // プレイヤーの頭部が設定されていない場合はログ出力
            if (playerHead == null)
            {
                Debug.LogWarning("プレイヤーの頭部が設定されていません。プレイヤーの顔の回転が適用されません。");
            }

            // 初期化処理
            default_move_speed_ = moveSpeed;
            _currentSpeed = default_move_speed_;
            CurrentStamina = player_object_.MaxStamina;

            Debug.Log("PlayerMoveControllerが初期化されました。");
        }

        void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            animator_ = transform.GetChild(2).GetComponent<Animator>();
        }


        void Update()
        {
            if ((LobbyTransition.GameMode != GameMode.Solo && !IsOwner) || player_object_ == null) return;

            HandleStamina();
            ApplyGravity();
            ProcessMovement();
            ProcessRotation();

            // ジャンプ処理は ApplyGravity と ProcessMovement の後が良い場合がある
            if (_jumpRequested)
            {
                PerformJump();
                _jumpRequested = false;
            }
        }

        private void LateUpdate()
        {
            // アニメーションに干渉しないように
            // プレイヤーの頭部も上下に回転させる（Eulerで直接指定）
            if (playerHead != null)
            {
                // rotationX_ は上下の入力角度（ピッチ）。制限をかけてEular角として適用
                float headRotationX = Mathf.Clamp(rotationX_, -headRotationLimit, headRotationLimit);
                Vector3 euler = playerHead.localEulerAngles; // 原点＝頭部でのローカル回転
                euler.x = headRotationX;
                euler.y = 0f; // 必要なら左右も別途加味
                euler.z = 0f;
                playerHead.localEulerAngles = euler;
            }
        }



        // --- Public Methods for PlayerBrain ---

        /// <summary>
        /// 移動入力を設定
        /// </summary>
        /// <param name="moveInput">移動入力ベクトル。</param>
        public void SetMoveInput(Vector2 moveInput)
        {
            _currentMoveInput = moveInput;
        }

        /// <summary>
        /// 視点操作入力を設定
        /// </summary>
        /// <param name="lookInput">視点操作入力ベクトル。</param>
        public void SetLookInput(Vector2 lookInput)
        {
            _currentLookInput = lookInput;
        }

        /// <summary>
        /// ジャンプを要求
        /// </summary>
        public void RequestJump()
        {
            if (character_controller_.isGrounded) // 地面にいるときだけジャンプ要求を受け付ける
            {
                _jumpRequested = true;
            }
        }

        /// <summary>
        /// しゃがみ状態を設定
        /// </summary>
        /// <param name="crouch">trueの場合しゃがみ、falseの場合立ち上がり。</param>
        public void SetCrouch(bool crouch)
        {
            _isCrouching = crouch;
            if (_isCrouching)
            {
                character_controller_.height = 0.7f;
                _currentSpeed = crouchSpeed;
            }
            else
            {
                character_controller_.height = 1.5f; // 元の高さに戻す
                // スプリント状態などを考慮して速度を再設定
                _currentSpeed = _isSprinting ? runSpeed : default_move_speed_;
            }
        }

        /// <summary>
        /// スプリント状態を設定
        /// </summary>
        /// <param name="sprint">trueの場合スプリント、falseの場合通常移動。</param>
        public void SetSprint(bool sprint)
        {
            _isSprinting = sprint;
            if (!_isCrouching) // しゃがみ中はスプリント不可
            {
                _currentSpeed = _isSprinting ? runSpeed : default_move_speed_;
            }
        }

        // --- Internal Logic ---

        /// <summary>
        /// 減速対象アイテムの総個数（ユーティリティはスタック数、ツールは1）
        /// </summary>
        private int CountSlowItemsInInventory()
        {
            if (!enableInventorySpeedDebuff || player_object_ == null || player_object_.InventorySystem == null || slowItemIds == null || slowItemIds.Length == 0)
                return 0;

            var items = player_object_.InventorySystem.Items;
            if (items == null) return 0;
            int count = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it == null) continue;
                for (int j = 0; j < slowItemIds.Length; j++)
                {
                    if (it.ItemId == slowItemIds[j])
                    {
                        // ユーティリティはスタック数、ツールは1として加算
                        count += (it.ItemType == ItemType.Utility) ? Mathf.Max(1, it.CurrentStack) : 1;
                        break;
                    }
                }
            }
            return count;
        }

        /// <summary>
        /// スタミナ管理
        /// </summary>
        private void HandleStamina()
        {
            // スタミナ回復ロジック
            if (!_isSprinting && CurrentStamina < player_object_.MaxStamina)
            {
                // 回復処理（例: 時間経過で回復）
                CurrentStamina += 10f * Time.deltaTime; // 仮の回復量
            }

            // スプリント中のスタミナ消費
            if (_isSprinting && (_currentMoveInput.x != 0 || _currentMoveInput.y != 0)) // 移動している場合のみ消費
            {
                if (CurrentStamina > 0)
                {
                    CurrentStamina -= 20f * Time.deltaTime; // 仮の消費量
                    if (CurrentStamina <= 0)
                    {
                        CurrentStamina = 0;
                        SetSprint(false); // スタミナ切れでスプリント解除
                        Debug.Log("スタミナが尽きました。スプリントを解除します。");
                    }
                }
                else
                {
                    SetSprint(false); // スタミナがなければスプリント解除
                }
            }
        }

        /// <summary>
        /// プレイヤーに重力を適用
        /// </summary>
        private void ApplyGravity()
        {
            if (character_controller_.isGrounded && move_velocityY < 0)
            {
                move_velocityY = -0.5f; // 接地時の安定化
            }
            move_velocityY += Physics.gravity.y * Time.deltaTime;
        }

        /// <summary>
        /// ジャンプを実行
        /// </summary>
        private void PerformJump()
        {
            move_velocityY = jumpPower;
        }

        /// <summary>
        /// プレイヤーの移動処理
        /// </summary>
        private void ProcessMovement()
        {
            Vector3 moveDirection = transform.right * _currentMoveInput.x + transform.forward * _currentMoveInput.y;

            // 現在の基礎速度（しゃがみ/スプリントの状態から決定されている）
            float effectiveSpeed = _currentSpeed;

            // インベントリによる減速を個数に応じて適用
            int slowCount = CountSlowItemsInInventory();
            if (slowCount > 0)
            {
                float multiplier = Mathf.Pow(slowMultiplierPerItem, slowCount);
                float clamped = Mathf.Max(minSpeedMultiplier, multiplier);
                effectiveSpeed *= clamped;
            }

            Vector3 motion = moveDirection.normalized * effectiveSpeed * Time.deltaTime; // normalized を追加して斜め移動の速度を調整
            motion.y = move_velocityY * Time.deltaTime; // Y方向の移動は重力とジャンプから

            character_controller_.Move(motion);

            if (_currentSpeed == runSpeed &&
                moveDirection != Vector3.zero)
            {
                animator_.PlayAnimation(ANIMATION_RUN_HASH, false);
            }
            else
            {
                animator_.PlayAnimation(ANIMATION_WALK_HASH, false);
            }
        }

        /// <summary>
        /// プレイヤーの視点回転処理
        /// </summary>
        private void ProcessRotation()
        {
            // カメラの上下回転 (X軸回転)
            rotationX_ -= _currentLookInput.y * mouseSensitivity;
            rotationX_ = Mathf.Clamp(rotationX_, -90f, 90f);

            // プレイヤーの子カメラのローカルなX軸回転のみを変更する
            if (player_camera_ != null)
            {
                player_camera_.transform.localRotation = Quaternion.Euler(rotationX_, 0, 0);
            }
            else
            {
                Debug.LogWarning("メインカメラが見つかりません。シーンに \"MainCamera\" タグが付いたカメラが存在するか確認してください。");
            }

            // プレイヤー本体の左右回転 (Y軸回転)
            transform.Rotate(Vector3.up * _currentLookInput.x * mouseSensitivity);
            _currentLookInput = Vector2.zero; // 毎フレームリセット（performed で値が来るため）
        }

        /// <summary>
        /// シーンがロードされたときに呼ばれるメソッド
        /// </summary>
        /// <param name="scene">ロードされたシーン</param>
        /// <param name="mode">シーンのロードモード</param>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "StageScene2")
            {
                if (character_controller_ != null)
                {
                    character_controller_.enabled = false; // CharacterControllerを一時的に無効化
                                                           // TODO : とりあえずプレイヤー地震にで座標生成
                    StageInfo floor = StageManager.Instance.StageModel.StageInfos[0];

                    // 現状固定
                    Vector3 pos = floor.Stairs[0].MinigameDesk.transform.position;
                    pos.x += 6.0f;
                    transform.position = pos;
                    character_controller_.enabled = true;  // CharacterControllerを再度有効化
                    move_velocityY = 0f; // 落下速度をリセットしておくと良い場合がある
                }
                else
                {
                    Debug.LogWarning("CharacterController is null in OnSceneLoaded. Cannot set player position.");
                }
            }
        }
    }
}
