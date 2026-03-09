using SchoolMystery.Item;
using Stage;
using System.Linq;
using UnityEngine;

// TODO : 特別なアイテム以外は使えないようにする
// TODO : MedicinesMinigameをMedicineItemで取得できるように（後で仕様に変更を加える）
// TODO : アイテムが使った後に消えない

namespace SchoolMystery.Minigame
{
    public class MedicinesMinigame : AbstractMinigameInfo
    {
        [Header("アイテム生成")]
        [Tooltip("生成するフラスコ")]
        [SerializeField]
        private ItemObject[] Flask;

        [Tooltip("情報アイテム")]
        [SerializeField]
        private MedicineInfoItem InfoItem;

        [Tooltip("醸造アイテム")]
        [SerializeField]
        private FlaskObject BrewingItem;



        private void Start()
        {
            SelectRandomFlasks();
        }

        public override void StartMinigame()
        {
            SelectRandomFlasks();
        }

        public void CompleteMinigame()
        {
            InvokeMinigameComplete();
        }


        /// <summary>
        /// FlaskItemからランダムに3つのItemIdを選択して、正解の組み合わせを決定します。
        /// </summary>
        private void SelectRandomFlasks()
        {
            if (Flask == null || Flask.Length < 3)
            {
                Debug.LogError("FlaskItemには、少なくとも3つの異なるフラスコアイテムを設定してください。");
                return;
            }

            // Linqを使用してフラスコをランダムにシャッフルし、最初の3つを取得
            var random = new System.Random();
            var selectedFlasks = Flask
                .OrderBy(x => random.Next())
                .Take(3)
                .ToList();


            // MedicineInfoItem に ID と名前を送信
            if (InfoItem != null)
            {
                InfoItem.SetRequiredFlasks(selectedFlasks);
            }
            // MedicineInfoItem に ID と名前を送信
            if (BrewingItem != null)
            {
                BrewingItem.SetRequiredFlasks(selectedFlasks, Flask);
            }
        }
    }
}