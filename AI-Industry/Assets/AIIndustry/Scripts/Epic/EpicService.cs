using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.Lobby;
using Epic.OnlineServices.Logging;
using Epic.OnlineServices.P2P;
using Epic.OnlineServices.Platform;
using Attribute = Epic.OnlineServices.Lobby.Attribute;

namespace AIIndustry.Epic
{
    /// <summary>
    /// Epic Online Services : connexion anonyme liée à l'ordinateur, salons publics ou sur code, liaisons par relais.
    /// Le même système qu'Experiment 09, avec des salons à part.
    /// </summary>
    public sealed class EpicService : IOnlineService
    {
        /// <summary>Sépare nos salons de ceux des autres jeux qui partagent le même produit Epic. À changer si le protocole change.</summary>
        private const string Bucket = "ai-industry-v1";
        private const string BucketKey = "bucket", CodeKey = "code", NameKey = "name", VersionKey = "version", OpenKey = "open", Yes = "1", No = "0";
        private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"; // sans I, L, O, 0 et 1, qu'on confond
        private const int CodeLength = 6, MaxFound = 50;
        private const double ConnectSeconds = 25;

        private static bool s_isInitialized;

        private readonly string _version, _device;
        private readonly bool _forceRelays;
        private readonly EpicKeys _keys;
        private readonly Action<string> _log;
        private readonly List<EpicTransport> _transports = new List<EpicTransport>();
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private PlatformInterface _platform;
        private ConnectInterface _connect;
        private LobbyInterface _lobby;
        private P2PInterface _p2p;
        private EpicRoom _room;
        private Action<bool> _connected;
        private string _playerName = "Joueur";
        private double _connectingFor;

        /// <param name="forceRelays">Cache l'adresse internet des joueurs entre eux. Faux seulement pour les essais.</param>
        public EpicService(EpicKeys keys, string version, string device, Action<string> log, bool forceRelays = true)
        {
            _keys = keys;
            _version = version;
            _device = device;
            _log = log;
            _forceRelays = forceRelays;
        }

        public OnlineState State { get; private set; }
        internal ProductUserId Me { get; private set; }

        // ---------- Connexion ----------

        public void Connect(string playerName, Action<bool> done)
        {
            _playerName = playerName;
            if (State == OnlineState.Ready)
            {
                done(true);
                return;
            }
            _connected += done;
            if (State == OnlineState.Connecting) return;
            State = OnlineState.Connecting;
            _connectingFor = 0;
            if (!CreatePlatform())
            {
                FinishConnecting(false);
                return;
            }
            var options = new CreateDeviceIdOptions { DeviceModel = _device };
            _connect.CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo info) =>
            {
                if (info.ResultCode == Result.Success || info.ResultCode == Result.DuplicateNotAllowed) Login();
                else if (Common.IsOperationComplete(info.ResultCode)) Fail("identifiant de l'ordinateur", info.ResultCode);
            });
        }

        private bool CreatePlatform()
        {
            if (_platform != null) return true;
            if (!s_isInitialized)
            {
                var initialize = new InitializeOptions { ProductName = "AI Industry", ProductVersion = _version };
                Result result = PlatformInterface.Initialize(ref initialize);
                if (result != Result.Success && result != Result.AlreadyConfigured)
                {
                    _log($"Epic ne démarre pas : {result}");
                    return false;
                }
                s_isInitialized = true;
                LoggingInterface.SetLogLevel(LogCategory.AllCategories, System.Environment.GetEnvironmentVariable("EPIC_BAVARD") == null ? LogLevel.Warning : LogLevel.VeryVerbose);
                LoggingInterface.SetCallback(OnLog);
            }
            s_log = _log;
            var options = new Options
            {
                ProductId = _keys.Product, SandboxId = _keys.Sandbox, DeploymentId = _keys.Deployment,
                ClientCredentials = new ClientCredentials { ClientId = _keys.Client, ClientSecret = _keys.Secret },
                Flags = PlatformFlags.DisableOverlay | PlatformFlags.DisableSocialOverlay, IsServer = false, TickBudgetInMilliseconds = 0
            };
            _platform = PlatformInterface.Create(ref options);
            if (_platform == null)
            {
                _log("Epic refuse la configuration du jeu.");
                return false;
            }
            _connect = _platform.GetConnectInterface();
            _lobby = _platform.GetLobbyInterface();
            _p2p = _platform.GetP2PInterface();

            var relays = new SetRelayControlOptions { RelayControl = _forceRelays ? RelayControl.ForceRelays : RelayControl.AllowRelays };
            _p2p.SetRelayControl(ref relays);
            var member = new AddNotifyLobbyMemberStatusReceivedOptions();
            _lobby.AddNotifyLobbyMemberStatusReceived(ref member, null, (ref LobbyMemberStatusReceivedCallbackInfo info) =>
            {
                if (_room != null && _room.LobbyId == info.LobbyId) _room.OnMember(info.TargetUserId, info.CurrentStatus);
            });
            var update = new AddNotifyLobbyUpdateReceivedOptions();
            _lobby.AddNotifyLobbyUpdateReceived(ref update, null, (ref LobbyUpdateReceivedCallbackInfo info) =>
            {
                if (_room != null && _room.LobbyId == info.LobbyId) _room.Refresh();
            });
            var expiration = new AddNotifyAuthExpirationOptions();
            _connect.AddNotifyAuthExpiration(ref expiration, null, (ref AuthExpirationCallbackInfo info) => Login());
            return true;
        }

        private static Action<string> s_log;

        private static void OnLog(ref LogMessage message) => s_log?.Invoke($"[Epic {message.Category}] {message.Message}");

        private void Login()
        {
            var options = new LoginOptions
            {
                Credentials = new Credentials { Type = ExternalCredentialType.DeviceidAccessToken },
                UserLoginInfo = new UserLoginInfo { DisplayName = _playerName.Length > 0 ? _playerName : "Joueur" }
            };
            _connect.Login(ref options, null, (ref LoginCallbackInfo info) =>
            {
                if (info.ResultCode == Result.Success) LoggedIn(info.LocalUserId);
                else if (info.ResultCode == Result.InvalidUser)
                {
                    var create = new CreateUserOptions { ContinuanceToken = info.ContinuanceToken };
                    _connect.CreateUser(ref create, null, (ref CreateUserCallbackInfo created) =>
                    {
                        if (created.ResultCode == Result.Success) LoggedIn(created.LocalUserId);
                        else if (Common.IsOperationComplete(created.ResultCode)) Fail("création du joueur", created.ResultCode);
                    });
                }
                else if (Common.IsOperationComplete(info.ResultCode)) Fail("connexion", info.ResultCode);
            });
        }

        private void LoggedIn(ProductUserId user)
        {
            Me = user;
            State = OnlineState.Ready;
            FinishConnecting(true);
        }

        private void Fail(string step, Result result)
        {
            _log($"Epic, {step} : {result}");
            if (State == OnlineState.Connecting) FinishConnecting(false); // une reconnexion ratée ne coupe pas la partie en cours
        }

        private void FinishConnecting(bool isReady)
        {
            State = isReady ? OnlineState.Ready : OnlineState.Failed;
            Action<bool> connected = _connected;
            _connected = null;
            connected?.Invoke(isReady);
        }

        // ---------- Recherche ----------

        public void Find(Action<IReadOnlyList<OnlineGame>> done) => Search(new[] { (OpenKey, Yes), (VersionKey, _version) }, found =>
            done(found?.OrderByDescending(game => game.HasRoom).ThenByDescending(game => game.Players).ToList()));

        public void FindCode(string code, Action<OnlineGame> done) => Search(new[] { (CodeKey, Normalize(code)) }, found => done(found?.FirstOrDefault()));

        /// <summary>« epic-ab3 cd9 » et « AB3CD9 » désignent le même salon.</summary>
        public static string Normalize(string code)
        {
            string text = new string((code ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
            return text.StartsWith("EPIC") && text.Length > CodeLength ? text.Substring(4) : text;
        }

        private readonly Dictionary<string, LobbyDetails> _found = new Dictionary<string, LobbyDetails>();

        private void Search((string Key, string Value)[] filters, Action<List<OnlineGame>> done)
        {
            var options = new CreateLobbySearchOptions { MaxResults = MaxFound };
            if (State != OnlineState.Ready || _lobby.CreateLobbySearch(ref options, out LobbySearch search) != Result.Success)
            {
                done(null);
                return;
            }
            foreach ((string key, string value) in filters.Append((BucketKey, Bucket)))
            {
                var parameter = new LobbySearchSetParameterOptions { ComparisonOp = ComparisonOp.Equal, Parameter = new AttributeData { Key = key, Value = value } };
                search.SetParameter(ref parameter);
            }
            var find = new LobbySearchFindOptions { LocalUserId = Me };
            search.Find(ref find, null, (ref LobbySearchFindCallbackInfo info) =>
            {
                if (!Common.IsOperationComplete(info.ResultCode)) return;
                List<OnlineGame> games = info.ResultCode == Result.Success ? ReadResults(search) : info.ResultCode == Result.NotFound ? new List<OnlineGame>() : null;
                if (games == null) _log($"Epic, recherche : {info.ResultCode}");
                search.Release();
                done(games);
            });
        }

        private List<OnlineGame> ReadResults(LobbySearch search)
        {
            foreach (LobbyDetails old in _found.Values) old.Release();
            _found.Clear();
            var games = new List<OnlineGame>();
            var count = new LobbySearchGetSearchResultCountOptions();
            for (uint i = 0; i < search.GetSearchResultCount(ref count); i++)
            {
                var copy = new LobbySearchCopySearchResultByIndexOptions { LobbyIndex = i };
                if (search.CopySearchResultByIndex(ref copy, out LobbyDetails details) != Result.Success) continue;
                var infoOptions = new LobbyDetailsCopyInfoOptions();
                if (details.CopyInfo(ref infoOptions, out LobbyDetailsInfo? info) != Result.Success || !info.HasValue)
                {
                    details.Release();
                    continue;
                }
                var game = new OnlineGame
                {
                    Id = info.Value.LobbyId, Code = Read(details, CodeKey), Name = Protocol.Clean(Read(details, NameKey), Protocol.MaxName), Version = Read(details, VersionKey),
                    MaxPlayers = (int)info.Value.MaxMembers, Players = (int)(info.Value.MaxMembers - info.Value.AvailableSlots)
                };
                if (_found.ContainsKey(game.Id) || game.Players == 0)
                {
                    details.Release();
                    continue;
                }
                _found[game.Id] = details;
                games.Add(game);
            }
            return games;
        }

        private static string Read(LobbyDetails details, string key)
        {
            var options = new LobbyDetailsCopyAttributeByKeyOptions { AttrKey = key };
            return details.CopyAttributeByKey(ref options, out Attribute? found) == Result.Success && found?.Data != null ? (string)found.Value.Data.Value.Value.AsUtf8 ?? "" : "";
        }

        // ---------- Salons ----------

        public void Open(string name, bool isPublic, int maxPlayers, Action<IOnlineRoom> done)
        {
            if (State != OnlineState.Ready || _room != null)
            {
                done(null);
                return;
            }
            string code = NewCode();
            var options = new CreateLobbyOptions
            {
                LocalUserId = Me, MaxLobbyMembers = (uint)maxPlayers, PermissionLevel = LobbyPermissionLevel.Publicadvertised, BucketId = Bucket,
                AllowInvites = false, PresenceEnabled = false, DisableHostMigration = false, EnableRTCRoom = false, EnableJoinById = false, RejoinAfterKickRequiresInvite = true
            };
            _lobby.CreateLobby(ref options, null, (ref CreateLobbyCallbackInfo info) =>
            {
                if (!Common.IsOperationComplete(info.ResultCode)) return;
                if (info.ResultCode != Result.Success)
                {
                    _log($"Epic, ouverture du salon : {info.ResultCode}");
                    done(null);
                    return;
                }
                var room = new EpicRoom(this, info.LobbyId, code, name);
                Write(info.LobbyId, new[] { (CodeKey, code), (NameKey, name), (VersionKey, _version), (OpenKey, isPublic ? Yes : No) }, isWritten =>
                {
                    if (isWritten) _room = room;
                    else room.Dispose();
                    done(isWritten ? room : null);
                });
            });
        }

        public void Enter(OnlineGame game, Action<IOnlineRoom> done)
        {
            if (State != OnlineState.Ready || _room != null || !_found.TryGetValue(game.Id, out LobbyDetails details))
            {
                done(null);
                return;
            }
            var options = new JoinLobbyOptions { LobbyDetailsHandle = details, LocalUserId = Me, PresenceEnabled = false };
            string code = game.Code;
            _lobby.JoinLobby(ref options, null, (ref JoinLobbyCallbackInfo info) =>
            {
                if (!Common.IsOperationComplete(info.ResultCode)) return;
                if (info.ResultCode != Result.Success) _log($"Epic, entrée dans le salon : {info.ResultCode}");
                else _room = new EpicRoom(this, info.LobbyId, code, _playerName);
                done(info.ResultCode == Result.Success ? _room : null);
            });
        }

        internal void Leave(EpicRoom room)
        {
            if (_room == room) _room = null;
            var options = new LeaveLobbyOptions { LocalUserId = Me, LobbyId = room.LobbyId };
            _lobby.LeaveLobby(ref options, null, (ref LeaveLobbyCallbackInfo info) => { });
        }

        internal void Kick(string lobby, ProductUserId user)
        {
            var options = new KickMemberOptions { LocalUserId = Me, LobbyId = lobby, TargetUserId = user };
            _lobby.KickMember(ref options, null, (ref KickMemberCallbackInfo info) => { });
        }

        /// <summary>La partie porte le nom de celui qui la fait tourner.</summary>
        internal void Rename(string lobby, string name) => Write(lobby, new[] { (NameKey, name) }, _ => { });

        private void Write(string lobby, (string Key, string Value)[] values, Action<bool> done)
        {
            var options = new UpdateLobbyModificationOptions { LocalUserId = Me, LobbyId = lobby };
            if (_lobby.UpdateLobbyModification(ref options, out LobbyModification modification) != Result.Success)
            {
                done(false);
                return;
            }
            foreach ((string key, string value) in values)
            {
                var add = new LobbyModificationAddAttributeOptions { Attribute = new AttributeData { Key = key, Value = value }, Visibility = LobbyAttributeVisibility.Public };
                modification.AddAttribute(ref add);
            }
            var update = new UpdateLobbyOptions { LobbyModificationHandle = modification };
            _lobby.UpdateLobby(ref update, null, (ref UpdateLobbyCallbackInfo info) =>
            {
                if (!Common.IsOperationComplete(info.ResultCode)) return;
                bool isWritten = info.ResultCode == Result.Success || info.ResultCode == Result.NoChange;
                if (!isWritten) _log($"Epic, description du salon : {info.ResultCode}");
                done(isWritten);
            });
            modification.Release();
        }

        private T Look<T>(string lobby, Func<LobbyDetails, T> read)
        {
            var options = new CopyLobbyDetailsHandleOptions { LobbyId = lobby, LocalUserId = Me };
            if (_lobby.CopyLobbyDetailsHandle(ref options, out LobbyDetails details) != Result.Success) return default;
            T value = read(details);
            details.Release();
            return value;
        }

        internal ProductUserId OwnerOf(string lobby) => Look(lobby, details =>
        {
            var options = new LobbyDetailsGetLobbyOwnerOptions();
            return details.GetLobbyOwner(ref options);
        });

        internal bool IsMember(string lobby, ProductUserId user) => Look(lobby, details =>
        {
            var count = new LobbyDetailsGetMemberCountOptions();
            for (uint i = 0; i < details.GetMemberCount(ref count); i++)
            {
                var options = new LobbyDetailsGetMemberByIndexOptions { MemberIndex = i };
                if (details.GetMemberByIndex(ref options)?.ToString() == user.ToString()) return true;
            }
            return false;
        });

        internal EpicTransport CreateTransport(ProductUserId host, string socket, Func<ProductUserId, bool> isMember)
        {
            var transport = new EpicTransport(_p2p, Me, host, socket, isMember);
            _transports.Add(transport);
            return transport;
        }

        private static string NewCode()
        {
            var random = new byte[CodeLength];
            using (var source = System.Security.Cryptography.RandomNumberGenerator.Create()) source.GetBytes(random);
            return new string(Array.ConvertAll(random, value => CodeLetters[value % CodeLetters.Length]));
        }

        // ---------- Vie du service ----------

        public void Tick()
        {
            double seconds = _clock.Elapsed.TotalSeconds;
            _clock.Restart();
            if (_platform == null) return;
            _platform.Tick();
            foreach (EpicTransport transport in _transports.ToArray()) transport.Advance(seconds);
            _transports.RemoveAll(transport => transport.IsOver);
            if (State == OnlineState.Connecting && (_connectingFor += seconds) > ConnectSeconds)
            {
                _log("Epic ne répond pas.");
                FinishConnecting(false);
            }
        }

        /// <summary>À la fermeture du jeu : laisse une seconde aux adieux et au départ du salon.</summary>
        public void Dispose()
        {
            if (_platform == null) return;
            _room?.Dispose();
            for (int i = 0; i < 50 && (_transports.Count > 0 || i < 15); i++)
            {
                Tick();
                System.Threading.Thread.Sleep(20);
            }
            foreach (EpicTransport transport in _transports) transport.Release();
            _transports.Clear();
            _platform.Release();
            _platform = null;
            State = OnlineState.Off;
            // PlatformInterface.Shutdown n'est pas appelé : Epic ne sait pas redémarrer dans le même programme (l'éditeur Unity en relance plusieurs).
        }
    }
}
