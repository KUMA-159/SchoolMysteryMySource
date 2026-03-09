using SchoolMystery.NetWork;
using Stage;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;



namespace SchoolMystery.Player
{
    public class PlayerObject : NetworkBehaviour
    {
        /// <summary> 最大体力値 </summary>
        [SerializeField]
        private int MaxHealth = 100;
        /// <summary> 最大スタミナ値 </summary>
        public float MaxStamina = 100f; // public に変更し、PlayerMoveControllerから参照可能に

        [Header("サブシステム")]
        /// <summary> プレイヤーの移動を制御するコンポーネント </summary>
        [SerializeField]
        private PlayerMoveController _moveController;
        /// <summary> プレイヤーのインタラクションを制御するコンポーネント </summary>
        [SerializeField]
        private PlayerInteract _interact;
        /// <summary> プレイヤーのインベントリシステムを制御するコンポーネント </summary>
        [SerializeField]
        private InventorySystem _inventorySystem;

        public PlayerMoveController MoveController => _moveController;
        public PlayerInteract Interact => _interact;
        public InventorySystem InventorySystem => _inventorySystem;

        [Header("PlayerObjectの情報")]
        public int Health
        {
            get => _health;
            set => OnHealthChanged(value);
        }
        public float Stamina
        {
            get => _moveController.CurrentStamina;
            set => _moveController.CurrentStamina = value;
        }

        public bool IsAlive => Health > 0;

        /// <summary> 体力値 </summary>
        private int _health;



        private void Awake()
        {
            // サブシステムの初期化（インスペクターからの設定を前提とする）
            // 初期化できなければPlayerObjectを無効化
            if (_moveController == null)
            {
                Debug.LogError("PlayerMoveController がインスペクターで設定されていません。ゲームを開始できません。");
                enabled = false; // 
                return;
            }
            _moveController.Initialize(this);

            if (_interact == null)
            {
                Debug.LogError("PlayerInteract がインスペクターで設定されていません。ゲームを開始できません。");
                enabled = false;
                return;
            }
            _interact.Initialize(this);

            if (_inventorySystem == null)
            {
                Debug.LogError("InventorySystem がインスペクターで設定されていません。ゲームを開始できません。");
                enabled = false;
                return;
            }
            _inventorySystem.Initialize(this);

            // Healthの初期化
            _health = MaxHealth;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// ネットワーク上でオブジェクトがスポーンされた際に呼び出される

        /// </summary>
        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            // 他プレイヤーの入力を受け付けない
            if (LobbyTransition.GameMode != GameMode.Solo && !IsOwner) return;

            // hostならServerに指定
            if (IsHost)
            {
                SwitchToServerServerRpc();
            }

            if (transform.childCount > 0)
            {
                Camera playerCamera = transform.GetChild(0).GetComponent<Camera>();
                if (playerCamera != null)
                {
                    playerCamera.gameObject.SetActive(true);
                    Debug.Log("プレイヤーカメラを有効化しました。");
                }
                else
                {
                    Debug.LogWarning("プレイヤーオブジェクトの子にカメラが見つかりませんでしたが、GetChild(0)にCameraコンポーネントがありません。");
                }
            }
        }



        /// <summary>
        /// サーバーオーソリティモードに切り替えるためのサーバーRPC。
        /// </summary>
        [ServerRpc]
        private void SwitchToServerServerRpc()
        {
            if (GetComponent<NetworkTransform>() != null)
            {
                GetComponent<NetworkTransform>().AuthorityMode = NetworkTransform.AuthorityModes.Server;
            }
        }


        /// <summary>
        /// 体力値が変更されたときに呼び出される内部メソッド。サーバーサイドでのみ処理
        /// </summary>
        /// <param name="newHealth">新しい体力値。</param>
        private void OnHealthChanged(int newHealth)
        {
            if (LobbyTransition.GameMode != GameMode.Solo && !IsServer) return;

            _health = newHealth;
            if (_health <= 0)
            {
                // プレイヤーが死亡した場合の処理
                Debug.Log("Player is dead.");
            }
        }
    }
}