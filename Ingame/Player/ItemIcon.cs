using SchoolMystery.Item;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolMystery.Player
{
    public class ItemIcon : MonoBehaviour
    {
        [SerializeField]
        private Image _iconFrame;
        [SerializeField]
        private Sprite _iconFrameNormal;
        [SerializeField]
        private Sprite _iconFrameHighLight;
        [SerializeField]
        private Image _iconImage;
        [SerializeField]
        private Sprite _iconImageDefault; 
        [SerializeField]
        private TextMeshProUGUI _iconNumber;
        [SerializeField]
        private Slider _iconSlider;

        private ItemObject _currentItem;

        void Start()
        {
            SetItem(null); // 初期状態ではアイテムを設定しない
        }

        private void OnEnable()
        {
            if (_currentItem != null)
            {
                _currentItem.OnStateChanged += HandleItemStateChanged;
            }
        }

        private void OnDisable()
        {
            if (_currentItem != null)
            {
                _currentItem.OnStateChanged -= HandleItemStateChanged;
            }
        }

        public void SetItem(ItemObject item)
        {
            if (_currentItem != null)
            {
                _currentItem.OnStateChanged -= HandleItemStateChanged;
            }

            _currentItem = item;

            if (_currentItem != null)
            {
                _currentItem.OnStateChanged += HandleItemStateChanged;
                UpdateIconDisplay(); // Set initial state
            }
            else
            {
                ClearIconDisplay();
            }
        }

        private void HandleItemStateChanged(ItemObject item, bool isDestroyed)
        {
            if (isDestroyed)
            {
                ClearIconDisplay();
            }
            else
            {
                UpdateIconDisplay();
            }
        }

        private void UpdateIconDisplay()
        {
            if (_currentItem == null)
            {
                ClearIconDisplay();
                return;
            }

            _iconImage.sprite = _currentItem.ItemIcon;
            _iconImage.enabled = true; 

            if (_currentItem.ItemType == ItemType.Utility)
            {
                _iconNumber.text = _currentItem.CurrentStack.ToString();
                _iconSlider.gameObject.SetActive(false);
            }
            else if (_currentItem.ItemType == ItemType.Tool)
            {
                _iconNumber.text = "";
                _iconSlider.gameObject.SetActive(true);
                if (_currentItem.MaxDurability > 0) // Prevent division by zero
                {
                    _iconSlider.value = _currentItem.CurrentDurability / _currentItem.MaxDurability;
                }
                else
                {
                    _iconSlider.value = 0;
                }
            }
        }

        private void ClearIconDisplay()
        {
            _iconImage.sprite = _iconImageDefault;
            _iconImage.enabled = true; // Default image should be visible
            _iconNumber.text = "";
            _iconSlider.gameObject.SetActive(false);
            _currentItem = null; // Clear current item reference as it's gone or null
        }

        public void SetHighLight(bool isHighLight)
        {
            _iconFrame.sprite = isHighLight ? _iconFrameHighLight : _iconFrameNormal;
        }
    }
}