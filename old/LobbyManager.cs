//using System.Collections.Generic;
//using Unity.Services.Authentication;
//using Unity.Services.Core;
//using Unity.Services.Lobbies;
//using Unity.Services.Lobbies.Models;
//using UnityEngine;

//public class LobbyManager : MonoBehaviour
//{
//    [SerializeField] private RelayControl relay_;
//    private string playerName;

//    private float heartbeatTimer;
//    private float heatbeatInterval = 15f;

//    private bool isHost = false;
//    private Lobby joinedLobby;
//    // ロビー内で情報を共有する
//    public const string KEY_RELAY_CODE = "RelayCode";

//    // pollingを一定時間ごとに行う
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

//        LobbyListView.OnRefreshLobbyListRequest += (sender, e) =>
//        {
//            RefreshLobbies();
//        };
//        LobbyListView.OnGameStartRequest += (sender, e) =>
//        {
//            StartGame();
//        };

//        LobbyBanner.OnJoinLobby += (sender, lobby) =>
//        {
//            Debug.Log("JoinLobby LobbyID=" + lobby.Id.ToString());
//            JoinLobby(lobby);
//        };
//    }




//    public async void CreateLobby()
//    {
//        try
//        {
//            string lobbyName = "TestLobby";
//            int maxPlayers = 4;
//            CreateLobbyOptions createLobbyOptions = new CreateLobbyOptions()
//            {
//                IsPrivate = false,
//                Player = new Player(AuthenticationService.Instance.PlayerId)
//                {
//                    Data = new Dictionary<string, PlayerDataObject>(){
//                        {"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName)}
//                    }
//                },
//                Data = new Dictionary<string, DataObject>(){
//                    {KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, "0")}
//                }
//            };

//            isHost = true;
//            joinedLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, maxPlayers, createLobbyOptions);
//            Debug.Log("Lobby created:" + joinedLobby.LobbyCode);
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }

//    public bool IsLobbyHost()
//    {
//        return isHost;
//    }

//    public async void StartGame()
//    {
//        if (IsLobbyHost())
//        {
//            try
//            {
//                Debug.Log("StartGame");
//                // ここ、エラーが出ます。RelayTest更新までは右辺を"test";とかにしておいても良し
//                string relayCode = await relayTest.CreateRelayButton();


//                Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions
//                {
//                    Data = new Dictionary<string, DataObject>{
//                        {KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, relayCode)}
//                    }
//                });
//                Debug.Log("Lobby started: " + joinedLobby.Id);
//            }
//            catch (LobbyServiceException e)
//            {
//                Debug.Log("Error starting lobby: " + e.Message);
//            }
//        }
//    }

//    private async void HandleLobbyPolling()
//    {
//        if (joinedLobby == null)
//        {
//            return;
//        }

//        pollingTimer += Time.deltaTime;
//        if (pollingTimer < 1f)
//        {
//            return;
//        }
//        pollingTimer = 0f;

//        joinedLobby = await LobbyService.Instance.GetLobbyAsync(joinedLobby.Id);

//        if (!isHost)
//        {
//            if (joinedLobby.Data[KEY_RELAY_CODE].Value != "0")
//            {
//                Debug.Log("StartGame");
//                string relayCode = joinedLobby.Data[KEY_RELAY_CODE].Value;

//                relayTest.JoinRelay(relayCode);
//                joinedLobby = null;
//            }
//            ;
//        }
//    }

//    private void Update()
//    {
//        if (Input.GetKeyDown(KeyCode.C))
//        {
//            if (joinedLobby == null)
//            {
//                CreateLobby();
//            }
//        }
//        RefreshLobbyHeatbeat();
//        HandleLobbyPolling();
//    }




//    private async void RefreshLobbyHeatbeat()
//    {
//        if (joinedLobby != null)
//        {
//            heartbeatTimer += Time.deltaTime;
//            if (heartbeatTimer > heatbeatInterval)
//            {
//                heartbeatTimer = 0.0f;
//                await LobbyService.Instance.SendHeartbeatPingAsync(joinedLobby.Id);
//            }
//        }
//    }

//    private async void RefreshLobbies()
//    {
//        try
//        {
//            QueryResponse queryResponse = await Lobbies.Instance.QueryLobbiesAsync();
//            Debug.Log("Lobbies Count:" + queryResponse.Results.Count);
//            foreach (var lobby in queryResponse.Results)
//            {
//                Debug.Log($"Lobby:name {lobby.Name} id {lobby.Id} code {lobby.LobbyCode} maxPlayers {lobby.MaxPlayers}");
//            }
//            lobbyListView.Refresh(queryResponse.Results);
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }


//    public async void JoinLobby(Lobby lobby)
//    {
//        try
//        {
//            JoinLobbyByIdOptions options = new JoinLobbyByIdOptions()
//            {
//                Player = new Player(AuthenticationService.Instance.PlayerId)
//                {
//                    Data = new Dictionary<string, PlayerDataObject>(){
//                        {"PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public,playerName)}
//                    }
//                },
//            };
//            joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id, options);
//            Debug.Log("Lobby joined:" + joinedLobby.Id);
//        }
//        catch (LobbyServiceException e)
//        {
//            Debug.Log("Exception:" + e.Message);
//        }
//    }
//}