using UnityEngine;
using UnityEngine.SceneManagement;



namespace SchoolMystery.NetWork
{
    public class LobbyTransition : MonoBehaviour
    {
        public static GameMode GameMode { get; private set; }



        /// <summary>
        /// ソロモード
        /// </summary>
        public void GoSoloButton()
        {
            GameMode = GameMode.Solo;
            SceneManager.LoadScene("StageScene2");
        }

        /// <summary>
        /// ホストモード
        /// </summary>
        public void GoHostButton()
        {
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                GameMode = GameMode.Host;
                SceneManager.LoadScene("Lobby");
            }
            else
            {
                Debug.Log("No internet connection");
            }
        }

        /// <summary>
        /// クライアントモード
        /// </summary>
        public void GoClientButton()
        {
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                GameMode = GameMode.Client;
                SceneManager.LoadScene("Client");
            }
            else
            {
                // 後でテキスト等に切り替える
                Debug.Log("No internet connection");
            }
        }
    }
}