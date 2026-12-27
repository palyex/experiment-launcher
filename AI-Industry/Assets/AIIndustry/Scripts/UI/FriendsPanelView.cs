using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>
    /// Panneau « Jouer avec des amis ». En solo, il ouvre sa partie ou entre dans celle d'un ami ; à plusieurs, il montre
    /// les joueurs, les visites, les cadeaux et le tchat.
    /// </summary>
    internal sealed class FriendsPanelView
    {
        private static readonly long[] GiftEuros = { 100, 1000, 10000 };

        private sealed class Row
        {
            public PlayerId Id;
            public Label Detail, Income;
            public VisualElement Gifts;
            public readonly List<Button> Amounts = new List<Button>();
            public Button Offer;
        }

        private readonly GameBootstrap _bootstrap;
        private readonly LocalGame _game;
        private readonly Action _close;
        private readonly VisualElement _panel;
        private readonly Multiplayer _shared;
        private readonly List<Row> _rows = new List<Row>();

        // En solo
        private TextField _name, _address, _code;
        private Button _open, _join;
        private Label _problem;
        private VisualElement _found;
        private LanDiscovery _discovery;

        // À plusieurs
        private Label _count;
        private VisualElement _players;
        private ScrollView _chat;
        private TextField _message;
        private int _shownMessages;

        public FriendsPanelView(VisualElement root, GameBootstrap bootstrap, Action close)
        {
            _bootstrap = bootstrap;
            _game = bootstrap.Game;
            _close = close;
            _shared = Multiplayer.Current;
            _panel = root.Q("amis");
            _panel.Clear();
            VisualElement sheet = _panel.Box("feuille feuille--amis");
            VisualElement header = sheet.Box("feuille__entete");
            header.Text(_shared == null ? "Jouer avec des amis" : _shared.IsHost ? "Votre partie" : $"Partie de {_shared.Game.NameOf(HostServer.HostId)}", "feuille__titre");
            _count = header.Text("", "feuille__info");
            header.IconButton("x", "", "feuille__fermer", close).Named("amis-fermer");
            VisualElement body = sheet.Box("amis__corps");
            if (_shared == null) BuildAlone(body);
            else BuildTogether(body);
            _panel.schedule.Execute(Tick).Every(400);
        }

        public bool IsOpen { get; private set; }

        public void Dispose()
        {
            _discovery?.Dispose();
            if (_shared == null) return;
            _shared.PlayersChanged -= ShowPlayers;
            _shared.ChatReceived -= OnChat;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            _panel.EnableInClassList("voile--visible", open);
            if (_shared == null)
            {
                _discovery?.Dispose();
                _discovery = open ? LanDiscovery.Listen() : null;
                if (open) ShowFoundGames();
                else PlayerPrefs.Save();
                return;
            }
            if (!open) return;
            Tick();
            // Un peu plus tard : sinon la touche qui ouvre le panneau s'écrit dans le message.
            _message.schedule.Execute(() => _message.Focus()).ExecuteLater(120);
        }

        private void Tick()
        {
            if (!IsOpen) return;
            if (_shared != null) RefreshPlayers();
            else if (_discovery != null && _discovery.Refresh(Time.unscaledTime)) ShowFoundGames();
        }

        // ---------- En solo ----------

        private void BuildAlone(VisualElement body)
        {
            VisualElement me = body.Box("amis__moi");
            me.Text("Votre nom dans la partie", "amis__libelle");
            _name = Field(me, "amis-nom", 20, _game.Preferences.PlayerName);
            _name.RegisterValueChangedCallback(change => _game.Preferences.PlayerName = change.newValue.Trim());

            VisualElement columns = body.Box("amis__colonnes");
            VisualElement host = columns.Box("amis__carte");
            host.Text("Inviter chez vous", "amis__titre");
            host.Text("Votre partie continue où vous en êtes. Vos amis entrent avec un code de cinq lettres, et chacun reçoit sa propre rue, avec son argent et son local.", "amis__texte");
            host.Text("Vous pourrez vous rendre visite, vous écrire et vous offrir de l'argent. Leur progression est gardée ici pour la prochaine fois.", "amis__texte");
            host.Box("amis__vide");
            _open = host.IconButton("users", "Ouvrir ma partie", "bouton bouton--principal bouton--grand", Open).Named("amis-ouvrir");

            VisualElement guest = columns.Box("amis__carte amis__carte--suite");
            guest.Text("Rejoindre un ami", "amis__titre");
            _found = guest.Box("amis__trouvees").Named("amis-trouvees");
            VisualElement fields = guest.Box("amis__champs");
            VisualElement address = fields.Box("amis__champ amis__champ--large");
            address.Text("Adresse", "amis__libelle");
            _address = Field(address, "amis-adresse", 80, "");
            VisualElement code = fields.Box("amis__champ");
            code.Text("Code", "amis__libelle");
            _code = Field(code, "amis-code", 5, "");
            _code.AddToClassList("champ--code");
            _code.RegisterValueChangedCallback(change => _code.SetValueWithoutNotify(change.newValue.ToUpperInvariant()));
            _code.RegisterCallback<KeyDownEvent>(evt => OnEnter(evt, Join), TrickleDown.TrickleDown);
            guest.Box("amis__vide");
            _join = guest.IconButton("house", "Rejoindre", "bouton bouton--principal bouton--grand", Join).Named("amis-rejoindre");

            _problem = body.Text("", "amis__probleme");
            _problem.name = "amis-probleme";
            ShowFoundGames();
        }

        private void ShowFoundGames()
        {
            _found.Clear();
            IReadOnlyList<FoundGame> games = _discovery != null ? _discovery.Games : Array.Empty<FoundGame>();
            if (games.Count == 0)
            {
                _found.Text("Les parties ouvertes sur votre réseau apparaissent ici. Pour un ami plus loin, entrez l'adresse qu'il vous donne.", "amis__texte");
                return;
            }
            foreach (FoundGame game in games)
            {
                Button row = _found.Button("", "partie", () =>
                {
                    _address.value = game.Port == TcpTransport.DefaultPort ? game.Address : game.Address + ":" + game.Port;
                    _code.Focus();
                });
                row.Icon("house", "partie__ico");
                row.Text($"Chez {game.HostName}", "partie__nom");
                row.Text($"{game.Players} sur {SharedGame.MaxPlayers}", "partie__places");
            }
        }

        private bool HasName()
        {
            if (_game.Preferences.PlayerName.Trim().Length > 0) return true;
            _problem.text = "Choisissez d'abord votre nom.";
            _name.Focus();
            return false;
        }

        private void Open()
        {
            if (!HasName()) return;
            if (!_bootstrap.OpenToFriends()) _problem.text = "Votre partie n'a pas pu s'ouvrir. Vérifiez votre connexion réseau, ou qu'une autre partie n'est pas déjà ouverte sur ce PC.";
        }

        private void Join()
        {
            if (!HasName()) return;
            if (!TcpTransport.TryParse(_address.value, out string address, out int port))
            {
                _problem.text = "Entrez l'adresse de votre ami, par exemple 192.168.1.20.";
                return;
            }
            if (_code.value.Trim().Length != 5)
            {
                _problem.text = "Le code fait cinq lettres ou chiffres.";
                return;
            }
            SetWaiting(true);
            _problem.text = "Connexion à votre ami…";
            _bootstrap.JoinFriend(address, port, _code.value.Trim(), reason =>
            {
                SetWaiting(false);
                _problem.text = FriendTexts.For(reason);
            });
        }

        private void SetWaiting(bool waiting)
        {
            _open.SetEnabled(!waiting);
            _join.SetEnabled(!waiting);
        }

        // ---------- À plusieurs ----------

        private void BuildTogether(VisualElement body)
        {
            if (_shared.IsHost)
            {
                VisualElement share = body.Box("partage");
                VisualElement code = share.Box("partage__bloc");
                code.Text("Code", "amis__libelle");
                code.Text(_shared.Code, "partage__code").Named("amis-code-partie");
                VisualElement address = share.Box("partage__bloc");
                address.Text("Adresse", "amis__libelle");
                address.Text(_shared.Address, "partage__adresse");
                share.Text("Sur le même réseau, vos amis voient votre partie et n'ont besoin que du code.", "partage__aide");
                Button copy = null;
                copy = share.IconButton("copy", "Copier", "bouton bouton--sombre", () =>
                {
                    GUIUtility.systemCopyBuffer = $"Rejoins ma partie AI Industry. Adresse : {_shared.Address}  Code : {_shared.Code}";
                    copy.Q<Label>().text = "Copié";
                });
            }
            VisualElement columns = body.Box("amis__colonnes");
            _players = columns.Scroll("amis__joueurs").Named("amis-joueurs");
            VisualElement talk = columns.Box("tchat");
            _chat = talk.Scroll("tchat__messages");
            talk.Text("Écrire à tout le monde", "amis__libelle");
            _message = Field(talk, "amis-message", 160, "");
            _message.RegisterCallback<KeyDownEvent>(evt => OnEnter(evt, Send), TrickleDown.TrickleDown);

            VisualElement foot = body.Box("amis__bas");
            _problem = foot.Text("", "amis__probleme");
            _problem.name = "amis-probleme";
            foot.IconButton("log-out", _shared.IsHost ? "Fermer la partie" : "Quitter la partie", "bouton bouton--sombre", _bootstrap.LeaveFriends).Named("amis-quitter");

            foreach (string line in _shared.Chat) AddMessage(line);
            if (_shared.Chat.Count == 0) _chat.Text("Personne n'a encore écrit.", "tchat__vide");
            _shared.PlayersChanged += ShowPlayers;
            _shared.ChatReceived += OnChat;
            ShowPlayers();
        }

        private void ShowPlayers()
        {
            _players.Clear();
            _rows.Clear();
            _count.text = $"{FriendTexts.Players(_shared.Game.Players.Count)} sur {SharedGame.MaxPlayers}";
            foreach (PlayerId id in _shared.Game.Players) AddPlayer(id);
            RefreshPlayers();
        }

        private void AddPlayer(PlayerId id)
        {
            string name = _shared.Game.NameOf(id);
            bool isMe = id == _shared.LocalPlayer, isHere = id == _shared.Street;
            var row = new Row { Id = id };
            VisualElement card = _players.Box("joueur").Named("joueur-" + id.Value);
            VisualElement line = card.Box("joueur__ligne");
            line.Text(name.Substring(0, 1).ToUpperInvariant(), "joueur__pastille joueur--" + FriendView.RankOf(id));
            VisualElement texts = line.Box("joueur__textes");
            texts.Text(isMe ? $"{name} (vous)" : name, "joueur__nom");
            row.Detail = texts.Text("", "joueur__detail");
            row.Income = line.Text("", "joueur__gain");
            VisualElement actions = card.Box("joueur__actions");
            if (isMe && !isHere) actions.IconButton("house", "Rentrer chez vous", "bouton bouton--principal", () => _shared.Visit(id)).Named("amis-rentrer");
            if (!isMe)
            {
                if (isHere) actions.Text($"Vous êtes chez {name}.", "joueur__ici");
                else actions.IconButton("house", "Rendre visite", "bouton bouton--principal", () => Visit(id)).Named("visiter-" + id.Value);
                row.Offer = actions.IconButton("gift", "Offrir", "bouton bouton--sombre", () => row.Gifts.Show(row.Gifts.style.display == DisplayStyle.None)).Named("offrir-" + id.Value);
                if (_shared.IsHost) actions.IconButton("user-x", "Exclure", "bouton bouton--sombre", () => _shared.Kick(id)).Named("exclure-" + id.Value);
                row.Gifts = card.Box("joueur__cadeaux");
                row.Gifts.Show(false);
                foreach (long euros in GiftEuros)
                {
                    Money amount = Money.FromEuros(euros);
                    row.Amounts.Add(row.Gifts.Button(amount.ToString(), "bouton bouton--sombre", () => Give(row, amount)).Named($"cadeau-{euros}-{id.Value}"));
                }
            }
            actions.Show(actions.childCount > 0);
            _rows.Add(row);
        }

        private void RefreshPlayers()
        {
            _game.Gateway.TryGetProfile(_shared.LocalPlayer, out IReadOnlyPlayerProfile mine);
            foreach (Row row in _rows)
            {
                if (!_game.Gateway.TryGetProfile(row.Id, out IReadOnlyPlayerProfile profile)) continue;
                row.Detail.text = $"Niveau {profile.Progress.Level}, {HardwareTexts.Name(profile.Progress.Premises).ToLowerInvariant()}";
                Money income = profile.Lab.IncomePerMinute;
                row.Income.text = income.IsPositive ? $"+{income} par min" : "Rien ne tourne";
                row.Income.EnableInClassList("joueur__gain--actif", income.IsPositive);
                for (int i = 0; i < row.Amounts.Count; i++) row.Amounts[i].SetEnabled(mine != null && mine.Wallet.Balance >= Money.FromEuros(GiftEuros[i]));
            }
        }

        private void Visit(PlayerId id)
        {
            if (_game.Gateway.TryGetProfile(_shared.LocalPlayer, out IReadOnlyPlayerProfile mine) && mine.Hardware.Hands != HandsContent.Empty)
            {
                _problem.text = "Posez d'abord ce que vous tenez.";
                return;
            }
            _shared.Visit(id);
        }

        private void Give(Row row, Money amount)
        {
            if (_game.Gateway.TryGetProfile(_shared.LocalPlayer, out IReadOnlyPlayerProfile mine) && mine.Progress.Level < GiveMoneyCommand.RequiredLevel)
            {
                _problem.text = $"Vous pourrez offrir de l'argent à partir du niveau {GiveMoneyCommand.RequiredLevel}.";
                return;
            }
            _game.Gateway.Send(new GiveMoneyCommand(row.Id, amount));
            row.Gifts.Show(false);
        }

        private void Send()
        {
            if (_message.value.Trim().Length == 0) return;
            _shared.Say(_message.value);
            _message.value = "";
            _message.schedule.Execute(() => _message.Focus());
        }

        private void OnChat(PlayerId id, string text)
        {
            if (_shownMessages == 0) _chat.Clear();
            AddMessage($"{_shared.Game.NameOf(id)} : {text}");
        }

        private void AddMessage(string line)
        {
            _shownMessages++;
            Label last = _chat.Text(line, "tchat__ligne");
            _chat.schedule.Execute(() => _chat.ScrollTo(last)).ExecuteLater(30);
        }

        // ---------- Outils ----------

        private static TextField Field(VisualElement parent, string name, int maxLength, string value)
        {
            var field = new TextField { name = name, maxLength = maxLength, value = value };
            field.AddToClassList("champ");
            parent.Add(field);
            return field;
        }

        private static void OnEnter(KeyDownEvent evt, Action action)
        {
            if (evt.keyCode != KeyCode.Return && evt.keyCode != KeyCode.KeypadEnter && evt.character != '\n') return;
            evt.StopPropagation();
            if (evt.character != '\n') action(); // Unity envoie deux événements par touche
        }
    }
}
