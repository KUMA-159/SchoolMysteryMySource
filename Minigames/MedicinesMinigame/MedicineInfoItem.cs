namespace SchoolMystery.Item
{
    using System.Collections.Generic;

    public class MedicineInfoItem : ItemObject
    {
        private List<int> requiredItemIds = new List<int>();
        private List<string> requiredItemNames = new List<string>();



        /// <summary>
        /// ランダム選出されたフラスコ群（IDと名前）を設定
        /// </summary>
        public void SetRequiredFlasks(IEnumerable<ItemObject> flasks)
        {
            requiredItemIds.Clear();
            requiredItemNames.Clear();
            if (flasks != null)
            {
                foreach (var f in flasks)
                {
                    if (f == null) continue;
                    requiredItemIds.Add(f.ItemId);
                    requiredItemNames.Add(string.IsNullOrEmpty(f.ItemName) ? "Unnamed" : f.ItemName);
                }
            }
            UpdateDescription();
        }

        private void UpdateDescription()
        {
            if (requiredItemIds.Count > 0)
            {
                var ids = string.Join(", ", requiredItemIds);
                var names = requiredItemNames.Count > 0 ? string.Join(", ", requiredItemNames) : "(名称なし)";
                ItemDescription = $"正しいフラスコ\n{names}";
            }
            else
            {
                ItemDescription = "必要なフラスコが未設定です。";
            }
        }

        private void Start()
        {
            if (string.IsNullOrEmpty(ItemDescription))
            {
                UpdateDescription();
            }
        }
    }
}