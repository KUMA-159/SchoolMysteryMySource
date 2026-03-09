using Stage;
using UnityEngine;

namespace SchoolMystery.Minigame
{
    public class SurpriseBoxMinigame : AbstractMinigameInfo
    {
        [SerializeField]
        private MinigameDeliveryBox _deliveryBox;

        void Start()
        {
            _deliveryBox.OnCompleted += _ => InvokeMinigameComplete();
        }
        public override void StartMinigame()
        {
        }
        

       
    }
}