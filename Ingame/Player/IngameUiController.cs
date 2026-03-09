using SchoolMystery.Item;
using SchoolMystery.Minigame;
using TMPro;
using UnityEngine;
using static SchoolMystery.Minigame.MinigameDeliveryBox;

namespace SchoolMystery.Player
{
    public class IngameUiController : MonoBehaviour
    {
        [Header("プレイヤー参照")]
        [SerializeField]
        private PlayerObject _playerObject;

        [Header("インベントリアイコン")]
        [SerializeField]
        private ItemIcon[] _itemIconSlots; // Changed from Image[] and Image[] to ItemIcon[]

        [Header("アイテム説明")]
        [SerializeField]
        private TextMeshProUGUI _itemDescription;

        [Header("インタラクションプロンプト")]
        [SerializeField]
        private TextMeshProUGUI _interactionText;

        [Header("日本語フォント")]
        [SerializeField]
        private TMP_FontAsset _japaneseFontAsset;

        [Header("インタラクションテキスト定義")]
        // InteractActionType enum の値の順序に合わせて定義
        [SerializeField]
        private string[] _interactActionTexts;
        [SerializeField]
        private string _interactionItemFull;
        [SerializeField]
        private string _interactionChange;

        private InventorySystem _inventorySystem;
        private PlayerInteract _playerInteract;

        // DeliveryBoxへの参照をキャッシュするためのフィールド
        private GameObject _cachedDeliveryBoxObj;
        private MinigameDeliveryBox _cachedDeliveryBox;

        private void Start()
        {
            if (_playerObject == null)
            {
                Debug.LogError("PlayerObject が設定されていません。IngameUiController は動作できません。");
                enabled = false;
                return;
            }

            _inventorySystem = _playerObject.InventorySystem;
            _playerInteract = _playerObject.Interact;

            if (_inventorySystem == null)
            {
                Debug.LogError("InventorySystem が PlayerObject に見つかりません。");
                enabled = false;
                return;
            }

            if (_playerInteract == null)
            {
                Debug.LogError("PlayerInteract が PlayerObject に見つかりません。");
                enabled = false;
                return;
            }

            // 日本語フォントの設定
            SetupJapaneseFont();

            _inventorySystem.OnInventoryChanged += UpdateInventoryIcons;
            _inventorySystem.OnSelectedItemChanged += OnSelectedItemChanged;

            UpdateInventoryIcons();
            UpdateSelectedItemDescription();
            if (_interactionText != null) _interactionText.text = string.Empty;
        }

        /// <summary>
        /// 日本語フォントを設定します。
        /// </summary>
        private void SetupJapaneseFont()
        {
            if (_japaneseFontAsset != null)
            {
                if (_interactionText != null)
                {
                    _interactionText.font = _japaneseFontAsset;
                }

                if (_itemDescription != null)
                {
                    _itemDescription.font = _japaneseFontAsset;
                }

                Debug.Log("日本語フォントを設定しました: " + _japaneseFontAsset.name);
            }
            else
            {
                Debug.LogWarning("日本語フォントアセットが設定されていません。インスペクターで設定してください。");

                // フォールバック: TextMeshProの「Auto Size」機能をオンにして対応
                if (_interactionText != null)
                {
                    _interactionText.enableAutoSizing = true;
                }
                if (_itemDescription != null)
                {
                    _itemDescription.enableAutoSizing = true;
                }
            }
        }

        private void OnDestroy()
        {
            if (_inventorySystem != null)
            {
                _inventorySystem.OnInventoryChanged -= UpdateInventoryIcons;
                _inventorySystem.OnSelectedItemChanged -= OnSelectedItemChanged;
            }

            // キャッシュのクリア
            _cachedDeliveryBoxObj = null;
            _cachedDeliveryBox = null;
        }

        private void Update()
        {
            // インタラクションプロンプトはターゲット変更時以外にも動的に変わる可能性があるため、
            // ターゲットが存在する場合のみ毎フレーム更新する
            if (_playerInteract != null && _playerInteract.CurrentTarget != null)
            {
                IInteractable currentInteractable = _playerInteract.CurrentTarget;
                if (currentInteractable != null)
                {
                    UpdateInteractionPrompt(currentInteractable);
                }
                else
                {
                    UpdateInteractionPrompt(null); // ターゲットはあるがIInteractableではない場合
                }
            }
            else if (_playerInteract != null && _playerInteract.CurrentTarget == null && !string.IsNullOrEmpty(_interactionText.text))
            {
                // ターゲットがnullになったらプロンプトを消す (TargetLostイベントでも処理されるが念のため)
                UpdateInteractionPrompt(null);
            }
        }

        /// <summary>
        /// インベントリアイコンとフレームを更新します。
        /// </summary>
        private void UpdateInventoryIcons()
        {
            if (_inventorySystem == null || _itemIconSlots == null) return;

            for (int i = 0; i < InventorySystem.MaxSlots; i++)
            {
                if (i < _itemIconSlots.Length && _itemIconSlots[i] != null)
                {
                    ItemObject item = (i < _inventorySystem.Items.Count) ? _inventorySystem.Items[i] : null;
                    _itemIconSlots[i].SetItem(item);
                    _itemIconSlots[i].SetHighLight(i == _inventorySystem.SelectedItemIndex);
                }
            }
        }

        /// <summary>
        /// 選択されているアイテムが変更されたときの処理。
        /// </summary>
        private void OnSelectedItemChanged(ItemObject selectedItem)
        {
            UpdateInventoryIcons(); // アイコンとフレームの更新のために呼び出す
            UpdateSelectedItemDescription();
        }

        /// <summary>
        /// 選択されているアイテムの説明を更新します。
        /// </summary>
        private void UpdateSelectedItemDescription()
        {
            if (_inventorySystem == null || _itemDescription == null) return;

            ItemObject selectedItem = _inventorySystem.SelectedItem;
            if (selectedItem != null)
            {
                _itemDescription.text = selectedItem.ItemDescription; // ItemName は ItemDescription に含まれる前提
            }
            else
            {
                _itemDescription.text = string.Empty;
            }
        }

        /// <summary>
        /// DeliveryBoxの参照を取得します。キャッシュがある場合はキャッシュから、なければ検索します。
        /// </summary>
        /// <returns>MinigameDeliveryBoxコンポーネント（見つからない場合はnull）</returns>
        private MinigameDeliveryBox GetDeliveryBox()
        {
            // キャッシュがnullもしくはオブジェクトが破棄されている場合のみ検索
            if (_cachedDeliveryBox == null || _cachedDeliveryBoxObj == null)
            {
                _cachedDeliveryBoxObj = GameObject.Find("DeliveryBox");
                if (_cachedDeliveryBoxObj != null)
                {
                    _cachedDeliveryBox = _cachedDeliveryBoxObj.GetComponent<MinigameDeliveryBox>();
                    if (_cachedDeliveryBox == null)
                    {
                        Debug.LogWarning("DeliveryBoxオブジェクトにMinigameDeliveryBoxコンポーネントが見つかりません");
                    }
                }
                else
                {
                    Debug.LogWarning("DeliveryBoxオブジェクトが見つかりません");
                    _cachedDeliveryBox = null;
                }
            }

            return _cachedDeliveryBox;
        }

        /// <summary>
        /// インタラクションプロンプトのテキストを更新します。
        /// </summary>
        private void UpdateInteractionPrompt(IInteractable target)
        {
            if (_playerInteract == null)
                return;

            if (target == null)
            {
                _interactionText.text = string.Empty; // ターゲットがない場合は空にする
                return;
            }

            InteractActionType actionType = target.ActionType; // GetActionType を ActionType プロパティに変更
            string actionText = _playerInteract.CurrentState switch
            {
                InteractState.ItemFull => _interactionItemFull,
                InteractState.ItemChangeble => _interactionChange,
                _ => _interactActionTexts[(int)actionType]
            };

            if (target.ActionType == InteractActionType.DeliveryValidItem)
            {
                // キャッシュから取得または検索して取得
                MinigameDeliveryBox deliveryBox = GetDeliveryBox();

                if (deliveryBox != null && deliveryBox.DeliveryTargets != null &&
                    deliveryBox.DeliveryTargets.Length > 0 && _playerObject != null &&
                    _playerObject.InventorySystem != null && _playerObject.InventorySystem.SelectedItem != null)
                {
                    // 選択中のアイテムIDに対応するDeliveryTargetを見つける
                    int selectedItemId = _playerObject.InventorySystem.SelectedItem.ItemId;
                    DeliveryTarget matchingTarget = null;

                    foreach (var deliveryTarget in deliveryBox.DeliveryTargets)
                    {
                        if (deliveryTarget.ItemId == selectedItemId)
                        {
                            matchingTarget = deliveryTarget;
                            break;
                        }
                    }

                    if (matchingTarget != null)
                    {
                        var itemName = _playerObject.InventorySystem.SelectedItem.ItemName;
                        actionText = $"{itemName}を置く({matchingTarget.CurrentCount}/{matchingTarget.RequiredCount}個)";
                    }
                    else
                    {
                        // 対応するDeliveryTargetが見つからなかった場合
                        var itemName = _playerObject.InventorySystem.SelectedItem.ItemName;
                        actionText = $"{itemName}を置く";
                        Debug.LogWarning("対応するDeliveryTargetが見つかりません: ItemId=" + selectedItemId);
                    }
                }
                else
                {
                    // 基本情報が不足している場合
                    if (_playerObject != null && _playerObject.InventorySystem != null && _playerObject.InventorySystem.SelectedItem != null)
                    {
                        var itemName = _playerObject.InventorySystem.SelectedItem.ItemName;
                        actionText = $"{itemName}を置く";
                    }
                    Debug.LogWarning("DeliveryBoxまたは必要な情報が欠けています");
                }
            }

            if (!string.IsNullOrEmpty(actionText))
            {
                // アイテムオブジェクトの場合は名前も表示
                if (target is ItemObject itemObject && !string.IsNullOrEmpty(itemObject.ItemName))
                {
                    string itemName = $"<b>{itemObject.ItemName}</b>";
                    _interactionText.text = $"{actionText}: {itemName}";
                }
                else
                {
                    _interactionText.text = actionText;
                }
            }
            else
            {
                _interactionText.text = string.Empty; // アクションがない場合は空
            }
        }


        /// <summary>
        /// インタラクションプロンプトのテキストを更新します。
        /// </summary>
        public void UpdateText(string Text)
        {
            if (_playerInteract == null)
                return;


            if (!string.IsNullOrEmpty(Text))
            {
                _interactionText.text = Text;
            }
        }
    }
}