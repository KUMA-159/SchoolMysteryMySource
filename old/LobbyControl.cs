//using System.Collections.Generic;
//using TMPro;
//using Unity.Services.Authentication;
//using Unity.Services.Core;
//using Unity.Services.Lobbies;
//using Unity.Services.Lobbies.Models;
//using UnityEngine;
//using UnityEngine.SceneManagement;

//public class LobbyControl : MonoBehaviour
//{
//    const int MAX_PLAYERS = 4;
//    const string KEY_RELAY_CODE = "RelayCode";

//    [SerializeField] private RelayControl relay_;
//    [SerializeField] private TMP_InputField join_code_;
//    [SerializeField] private bool isHost = false;
//    private Lobby lobby_;
//    //private bool isHost = false;
//    private string playerName;
//    private float heartbeatTimer;
//    private float heatbeatInterval = 15f;
//    private float pollingTimer = 0f;


//    private async void Start()
//    {
//        playerName = "PlayerName" + Random.Range(0, 1000).ToString();
//        InitializationOptions initializationOptions = new InitializationOptions();
//        initializationOptions.SetProfile(playerName);

//        await UnityServices.InitializeAsync(initializationOptions);

//        AuthenticationService.Instance.SignedIn += () =>
//        {
//            Debug.Log("Signed in:" + AuthenticationService.Instance.PlayerId);
//        };
//        await AuthenticationService.Instance.SignInAnonymouslyAsync();


//        if (lobby_ == null) Create();
//    }

//    private void Update()
//    {
//        LobbyHeatbeat();
//        HandleLobbyPolling();
//    }



//    public async void Create()
//    {
//        try
//        {
//            string lobbyName = "TestLobby";


//            CreateLobbyOptions createLobbyOptions = new CreateLobbyOptions()
//            {
//                IsPrivate = false,
//                Player = new Player(AuthenticationService.Instance.PlayerId)
//                {
//                    Data = new Dictionary<string, PlayerDataObject>(){
//                        //{"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,playerName)}
//                        {"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,"Player1")}
//                    }
//                },
//                Data = new Dictionary<string, DataObject>()
//                {
//                    {KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, "0")}
//                }
//            };

//            isHost = true;
//            lobby_ = await LobbyService.Instance.CreateLobbyAsync(lobbyName, MAX_PLAYERS, createLobbyOptions);

//            Debug.Log("Lobby created:" + lobby_.LobbyCode);
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }


//    private async void LobbyHeatbeat()
//    {
//        if (lobby_ != null)
//        {
//            heartbeatTimer += Time.deltaTime;
//            if (heartbeatTimer > heatbeatInterval)
//            {
//                heartbeatTimer = 0.0f;
//                await LobbyService.Instance.SendHeartbeatPingAsync(lobby_.Id);
//            }
//        }
//    }

//    public async void StartGame()
//    {
//        if (isHost)
//        {
//            try
//            {
//                Debug.Log("StartGame");
//                // ここ、エラーが出ます。RelayTest更新までは右辺を"test";とかにしておいても良し
//                string relayCode = await relay_.CreateRelay();


//                Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(lobby_.Id, new UpdateLobbyOptions
//                {
//                    Data = new Dictionary<string, DataObject>{
//                        {KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, relayCode)}
//                    }
//                });
//                Debug.Log("Lobby started: " + lobby_.Id);
//                Debug.Log("OKOKOKOK");

//                //SceneManager.LoadScene("Lobby");

//            }
//            catch (LobbyServiceException e)
//            {
//                Debug.Log("Error starting lobby: " + e.Message);
//            }
//        }
//    }

//    public async void EnterLobby()
//    {
//        try
//        {
//            JoinLobbyByIdOptions options = new JoinLobbyByIdOptions()
//            {
//                Player = new Player(AuthenticationService.Instance.PlayerId)
//                {
//                    Data = new Dictionary<string, PlayerDataObject>()
//                    {
//                        {
//                            "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,"Player2")
//                        }
//                    }
//                },
//            };
//            lobby_ = await LobbyService.Instance.JoinLobbyByIdAsync(join_code_.text, options);
//            Debug.Log("Lobby joined:" + lobby_.Id);

//            SceneManager.LoadScene("Lobby");
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }

//    private async void HandleLobbyPolling()
//    {
//        if (lobby_ == null)
//        {
//            return;
//        }

//        pollingTimer += Time.deltaTime;
//        if (pollingTimer < 1f)
//        {
//            return;
//        }
//        pollingTimer = 0f;

//        lobby_ = await LobbyService.Instance.GetLobbyAsync(lobby_.Id);

//        if (!isHost)
//        {
//            if (lobby_.Data[KEY_RELAY_CODE].Value != "0")
//            {
//                Debug.Log("StartGame");
//                string relayCode = lobby_.Data[KEY_RELAY_CODE].Value;

//                relay_.JoinRelay(relayCode);
//                lobby_ = null;
//            }
//        }
//    }
//}
