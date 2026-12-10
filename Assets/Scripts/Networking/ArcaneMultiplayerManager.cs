using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneRush
{
    public sealed class ArcaneMultiplayerManager : MonoBehaviour
    {
        private const string RelayCodeKey = "relayCode";
        private const string PasswordSaltKey = "passwordSalt";
        private const string PasswordHashKey = "passwordHash";
        private const string BuildKey = "build";
        private const string ConnectionType = "dtls";

        public static ArcaneMultiplayerManager Instance { get; private set; }
        public event Action<string> StatusChanged;

        private NetworkManager networkManager;
        private UnityTransport transport;
        private Lobby currentLobby;
        private bool isHost;
        private bool servicesReady;
        private Task servicesInitializationTask;

        public static ArcaneMultiplayerManager EnsureExists()
        {
            if (Instance != null) return Instance;
            GameObject root = new GameObject("ARCANE RUSH | Multiplayer Services");
            return root.AddComponent<ArcaneMultiplayerManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;

            networkManager = GetComponent<NetworkManager>();
            transport = GetComponent<UnityTransport>();
            if (networkManager != null)
            {
                if (networkManager.NetworkConfig.NetworkTransport == null && transport != null)
                    networkManager.NetworkConfig.NetworkTransport = transport;
                if (networkManager.NetworkConfig.PlayerPrefab == null)
                    networkManager.NetworkConfig.PlayerPrefab = Resources.Load<GameObject>("NetworkWizard");
            }
            else
            {
                EnsureNetworkManager();
            }
        }

        private void EnsureNetworkManager()
        {
            if (NetworkManager.Singleton != null)
            {
                networkManager = NetworkManager.Singleton;
                transport = networkManager.GetComponent<UnityTransport>();
                if (transport == null)
                    transport = networkManager.gameObject.AddComponent<UnityTransport>();
                if (networkManager.NetworkConfig.NetworkTransport == null)
                    networkManager.NetworkConfig.NetworkTransport = transport;
                if (networkManager.NetworkConfig.PlayerPrefab == null)
                    networkManager.NetworkConfig.PlayerPrefab = Resources.Load<GameObject>("NetworkWizard");
                return;
            }

            GameObject root = new GameObject("ARCANE RUSH | Network Manager");
            DontDestroyOnLoad(root);
            transport = root.AddComponent<UnityTransport>();
            networkManager = root.AddComponent<NetworkManager>();
            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.EnableSceneManagement = true;
            GameObject playerPrefab = Resources.Load<GameObject>("NetworkWizard");
            if (playerPrefab == null)
            {
                Debug.LogError("ARCANE RUSH multiplayer: Resources/NetworkWizard.prefab is missing.");
                SetStatus("Brak prefabu gracza sieciowego. Wymagany nowy build.");
                return;
            }
            networkManager.NetworkConfig.PlayerPrefab = playerPrefab;
        }

        private void EnsureNetworkReady()
        {
            if (networkManager == null || transport == null || networkManager.NetworkConfig.PlayerPrefab == null)
                throw new InvalidOperationException("Brak konfiguracji sieciowej gracza. Zainstaluj najnowszy build gry.");
        }

        private async Task InitializeServices()
        {
            if (servicesReady) return;

            // Unity Gaming Services cannot initialize without the Cloud Project ID
            // embedded by linking this Unity project in the Editor.
            if (string.IsNullOrWhiteSpace(Application.cloudProjectId))
                throw new InvalidOperationException(
                    "Brak Unity Cloud Project ID. Otwórz projekt w Unity Hub, wejdź w Edit > Project Settings > Services i połącz go z projektem Unity Cloud. Następnie w Unity Dashboard włącz Authentication, Lobby i Relay.");

            if (servicesInitializationTask == null)
                servicesInitializationTask = InitializeServicesInternal();

            try
            {
                await servicesInitializationTask;
                servicesReady = true;
            }
            catch
            {
                servicesInitializationTask = null;
                throw;
            }
        }

        private static async Task InitializeServicesInternal()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public async void CreateRoom(string roomName, string password, int maxPlayers)
        {
            roomName = (roomName ?? string.Empty).Trim();
            password = password ?? string.Empty;
            maxPlayers = Mathf.Clamp(maxPlayers, 2, 8);

            if (roomName.Length < 3 || roomName.Length > 32)
            {
                SetStatus("Nazwa pokoju musi mieć od 3 do 32 znaków.");
                return;
            }
            if (password.Length < 4 || password.Length > 64)
            {
                SetStatus("Hasło musi mieć od 4 do 64 znaków.");
                return;
            }

            try
            {
                EnsureNetworkManager();
                EnsureNetworkReady();
                SetStatus("Łączenie z usługami multiplayer...");
                await InitializeServices();

                SetStatus("Tworzenie serwera na twoim komputerze...");
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);
                string relayCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                string salt;
                string hash = HashPassword(password, out salt);

                var data = new Dictionary<string, DataObject>
                {
                    { RelayCodeKey, new DataObject(DataObject.VisibilityOptions.Public, relayCode) },
                    { PasswordSaltKey, new DataObject(DataObject.VisibilityOptions.Public, salt) },
                    { PasswordHashKey, new DataObject(DataObject.VisibilityOptions.Public, hash) },
                    { BuildKey, new DataObject(DataObject.VisibilityOptions.Public, GetBuildVersion()) }
                };

                currentLobby = await LobbyService.Instance.CreateLobbyAsync(
                    roomName,
                    maxPlayers,
                    new CreateLobbyOptions { IsPrivate = false, Data = data });
                isHost = true;

                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, ConnectionType));
                if (!networkManager.StartHost())
                    throw new Exception("Nie udało się uruchomić hosta sieciowego.");

                InvokeRepeating(nameof(Heartbeat), 15f, 15f);
                SetStatus("Pokój utworzony. Serwer działa na twoim komputerze. Oczekiwanie na graczy...");
                networkManager.SceneManager.LoadScene("PrototypeArena", LoadSceneMode.Single);
            }
            catch (Exception exception)
            {
                Debug.LogError("ARCANE RUSH UGS diagnostics: CloudProjectId=" +
                    (string.IsNullOrWhiteSpace(Application.cloudProjectId) ? "<missing>" : Application.cloudProjectId) +
                    ", ServicesState=" + UnityServices.State);
                Debug.LogException(exception);
                if (networkManager != null && networkManager.IsListening) networkManager.Shutdown();
                SetStatus("Nie udało się utworzyć pokoju: " + GetFriendlyError(exception));
                await CleanupLobby();
            }
        }

        public async void JoinRoom(string roomName, string password)
        {
            roomName = (roomName ?? string.Empty).Trim();
            password = password ?? string.Empty;
            if (roomName.Length < 3 || password.Length < 4)
            {
                SetStatus("Wpisz poprawną nazwę pokoju i hasło.");
                return;
            }

            try
            {
                EnsureNetworkManager();
                EnsureNetworkReady();
                SetStatus("Wyszukiwanie pokoju...");
                await InitializeServices();

                QueryResponse response = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions
                {
                    Count = 50,
                    Filters = new List<QueryFilter>
                    {
                        new QueryFilter(QueryFilter.FieldOptions.Name, roomName, QueryFilter.OpOptions.EQ)
                    }
                });

                Lobby match = null;
                foreach (Lobby candidate in response.Results)
                {
                    if (candidate.Data == null ||
                        !candidate.Data.ContainsKey(PasswordSaltKey) ||
                        !candidate.Data.ContainsKey(PasswordHashKey) ||
                        !candidate.Data.ContainsKey(RelayCodeKey) ||
                        !candidate.Data.ContainsKey(BuildKey)) continue;

                    if (candidate.Data[BuildKey].Value != GetBuildVersion()) continue;
                    string candidateHash = HashPassword(password, candidate.Data[PasswordSaltKey].Value);
                    if (ConstantTimeEquals(candidateHash, candidate.Data[PasswordHashKey].Value))
                    {
                        match = candidate;
                        break;
                    }
                }

                if (match == null)
                {
                    SetStatus("Nie znaleziono pokoju. Sprawdź nazwę, hasło i wersję gry.");
                    return;
                }

                SetStatus("Dołączanie do pokoju...");
                currentLobby = await LobbyService.Instance.JoinLobbyByIdAsync(match.Id);
                string relayCode = match.Data[RelayCodeKey].Value;
                JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(relayCode);
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, ConnectionType));

                if (!networkManager.StartClient())
                    throw new Exception("Nie udało się połączyć z hostem.");

                isHost = false;
                SetStatus("Połączono. Wczytywanie areny...");
            }
            catch (Exception exception)
            {
                Debug.LogError("ARCANE RUSH UGS diagnostics: CloudProjectId=" +
                    (string.IsNullOrWhiteSpace(Application.cloudProjectId) ? "<missing>" : Application.cloudProjectId) +
                    ", ServicesState=" + UnityServices.State);
                Debug.LogException(exception);
                if (networkManager != null && networkManager.IsListening) networkManager.Shutdown();
                SetStatus("Nie udało się dołączyć: " + GetFriendlyError(exception));
                await CleanupLobby();
            }
        }

        private void Heartbeat()
        {
            if (!isHost || currentLobby == null) return;
            _ = SendHeartbeat();
        }

        private async Task SendHeartbeat()
        {
            try
            {
                await LobbyService.Instance.SendHeartbeatPingAsync(currentLobby.Id);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("ARCANE RUSH lobby heartbeat failed: " + exception.Message);
            }
        }

        public async void LeaveSession()
        {
            CancelInvoke(nameof(Heartbeat));
            if (networkManager != null && networkManager.IsListening)
                networkManager.Shutdown();
            await CleanupLobby();
            SetStatus("Rozłączono z pokojem.");
        }

        private async Task CleanupLobby()
        {
            CancelInvoke(nameof(Heartbeat));
            if (currentLobby != null && servicesReady)
            {
                try
                {
                    if (isHost) await LobbyService.Instance.DeleteLobbyAsync(currentLobby.Id);
                    else await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationService.Instance.PlayerId);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("ARCANE RUSH lobby cleanup: " + exception.Message);
                }
            }
            currentLobby = null;
            isHost = false;
        }

        private static string GetBuildVersion()
        {
            TextAsset version = Resources.Load<TextAsset>("BuildVersion");
            return version != null ? version.text.Trim() : Application.version;
        }

        private static string HashPassword(string password, out string salt)
        {
            byte[] saltBytes = new byte[16];
            using (RandomNumberGenerator random = RandomNumberGenerator.Create())
                random.GetBytes(saltBytes);
            salt = Convert.ToBase64String(saltBytes);
            return HashPassword(password, salt);
        }

        private static string HashPassword(string password, string salt)
        {
            byte[] saltBytes = Convert.FromBase64String(salt);
            using (var derive = new Rfc2898DeriveBytes(password, saltBytes, 100000, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(derive.GetBytes(32));
        }

        private static bool ConstantTimeEquals(string first, string second)
        {
            if (first == null || second == null) return false;
            byte[] a = Encoding.UTF8.GetBytes(first);
            byte[] b = Encoding.UTF8.GetBytes(second);
            int difference = a.Length ^ b.Length;
            int length = Math.Min(a.Length, b.Length);
            for (int i = 0; i < length; i++) difference |= a[i] ^ b[i];
            return difference == 0;
        }

        private static string GetFriendlyError(Exception exception)
        {
            if (string.IsNullOrWhiteSpace(Application.cloudProjectId))
                return "Brak połączenia projektu z Unity Cloud. W Unity Editorze otwórz Edit > Project Settings > Services, połącz projekt z Unity Cloud, a następnie w Dashboard włącz Authentication, Lobby i Relay.";

            StringBuilder details = new StringBuilder();
            Exception current = exception;
            int depth = 0;
            while (current != null && depth < 6)
            {
                if (depth > 0) details.Append(" -> ");
                details.Append(current.GetType().Name).Append(": ").Append(current.Message);
                current = current.InnerException;
                depth++;
            }

            return details.ToString();
        }

        private void SetStatus(string message)
        {
            Debug.Log("ARCANE RUSH multiplayer: " + message);
            StatusChanged?.Invoke(message);
        }

        private void OnApplicationQuit()
        {
            if (networkManager != null && networkManager.IsListening)
                networkManager.Shutdown();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            CancelInvoke();
            Instance = null;
        }
    }
}
