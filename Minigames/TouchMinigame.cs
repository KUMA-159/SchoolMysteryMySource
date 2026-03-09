using Stage;
using UnityEngine;

namespace Stage
{
    public class TouchMinigame : AbstractMinigameInfo
    {
        [SerializeField]
        private TriggerHandler _touchTarget;

        public override void StartMinigame()
        {
            Debug.Log("TouchMinigame Start");
            IsMinigameStarted = true;

            _touchTarget.OnTriggerEnterEvent += collider =>
            {
                if (collider.CompareTag("Player"))
                {
                    // プレイヤーが触れたらミニゲームをクリア
                    InvokeMinigameComplete();
                }
            };
        }
    }
}