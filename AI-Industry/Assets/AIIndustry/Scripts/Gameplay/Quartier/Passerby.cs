using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Habitant qui se promène sur les trottoirs, traverse aux passages piétons et répond quand on lui parle.</summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Passerby : Interactable
    {
        private const float StepsPerMeter = 2.5f, KeepRight = 0.24f, TalkSeconds = 4f, PatienceSeconds = 3f;

        private static readonly string[] s_names = { "Léa", "Noé", "Inès", "Hugo", "Jade", "Milo", "Zoé", "Sacha", "Lina", "Tom", "Anouk", "Basile" };
        private static readonly string[] s_words =
        {
            "Belle journée pour monter un PC, non ?", "Ton IA, elle sait faire les devoirs ? C'est pour un ami.", "Le magasin Fil Rouge a de nouvelles tenues, au bout de l'avenue.",
            "Un gros PC chauffe vite. Mon ventilateur m'a sauvé l'été dernier.", "Il paraît qu'il y a une caisse à ouvrir chaque jour dans l'application Bonus.", "J'ai fait sauter le courant hier. Trois PC sur la même prise…",
            "Un quad, c'est moins cher qu'une voiture, et ça passe partout.", "Mon rêve ? Un centre de données avec vue sur la montagne.", "Range bien tes câbles, on se prend les pieds dedans.",
            "Tes contrats, livre-les à temps. Les clients se passent le mot.", "On voit la neige sur les sommets, ce matin.", "Je promène mes idées. Elles en avaient besoin."
        };

        private static readonly string[] s_winterNames = { "Maud", "Armand", "Céleste", "Bruno", "Elsa", "Gaspard", "Odile", "Rémi", "Salomé", "Théo", "Yvonne", "Loup" };
        private static readonly string[] s_winterWords =
        {
            "Avec ce froid, plus besoin de ventilateur. Les PC adorent la montagne.", "Prends le chocolat chaud du marché, à côté de la fontaine. Fais-moi confiance.", "Si un client attend sa commande, regarde la lumière devant sa porte.",
            "En colimaçon, freine avant le virage. Pas dedans.", "Des pneus neige, ça change la vie. Et ça évite le torrent.", "La déneigeuse passe toujours. Il faut juste être patient.", "Le tunnel mène tout droit à la ville. Là-bas, il paraît qu'on voit le bitume.",
            "J'ai porté mon PC à pied jusqu'au plateau. Plus jamais, je charge le coffre maintenant.", "Tu as vu la vue depuis le Belvédère ? On dirait une carte postale.", "Mes doigts sont trop gelés pour taper mon mot de passe.", "La chenillette passe partout. Le portefeuille, un peu moins.",
            "On m'a livré mon PC hier, encore tiède. J'ai mis les mains dessus une heure."
        };
        private static readonly string[] s_beachNames = { "Moana", "Tevita", "Leilani", "Manoa", "Heiva", "Teiki", "Vaea", "Kalani", "Nohea", "Ariki", "Hina", "Keanu" };
        private static readonly string[] s_beachWords =
        {
            "Le bateau, c'est la seule route vers les petites îles.", "En mer, garde les balises rouges d'un côté et les vertes de l'autre.", "Un choc sur la coque et le PC dans le coffre le sent passer. Doucement sur les vagues !",
            "Les mini PC ? Trois dans une barque, facile. Le portefeuille, lui, s'en souvient.", "Tu vois la fumée, au large ? Un volcanologue y attend son PC.", "Livre plusieurs clients à la suite : une tournée, ça rapporte plus.",
            "Le ferry part du bout de la rue. En ville, il pleut encore, il paraît.", "Ici la chaleur ne pardonne pas. Ventile bien tes machines.", "Ne t'approche pas trop vite de la plage : ta coque va racler.", "J'ai laissé tomber mon téléphone dans le lagon. Les poissons ont ma messagerie.",
            "Au phare, on voit toutes les îles d'un coup.", "Le soir, on allume le feu sur la plage. Viens quand ton IA s'entraîne."
        };
        private static readonly string[] s_stormWords = { "Rentre vite, on n'y voit plus rien !", "Quand ça souffle comme ça, la route ferme. Attends la déneigeuse.", "Tempête ! Accroche ton bonnet." };

        [SerializeField] private AvatarView avatar;

        private readonly Dictionary<AvatarSlot, AvatarItem> _clothes = new Dictionary<AvatarSlot, AvatarItem>();
        private TownLife _town;
        private NotificationChannel _notifications;
        private System.Random _random;
        private Vector3 _from, _to;
        private FootPaths _paths;
        private int _node, _walk = -1, _crossing = -1;
        private float _pace, _place, _length, _step, _swing, _talk, _wait, _wave;
        private string _name;
        private bool _isCrossing;

        public override string DisplayName => _name;
        public override string ActionText => "Parler";
        public override bool IsAvailable => !_isCrossing;

        /// <summary>Passage piéton où il attend ou qu'il traverse, ou -1.</summary>
        public int Crossing => _crossing;
        public bool IsOnRoad => _isCrossing;

        public void Initialize(TownLife town, NotificationChannel notifications, int seed)
        {
            _town = town;
            _notifications = notifications;
            _random = new System.Random(seed);
            _paths = town.Plan.Paths;
            _name = _paths.IsBeach ? s_beachNames[seed % s_beachNames.Length] : _paths.IsWinter ? s_winterNames[seed % s_winterNames.Length] : s_names[seed % s_names.Length];
            _pace = Mathf.Lerp(1.05f, 1.55f, (float)_random.NextDouble());
            foreach (AvatarSlot slot in System.Enum.GetValues(typeof(AvatarSlot)))
            {
                AvatarItem[] items = AvatarCatalog.All.Where(item => item.Slot == slot && item.RequiredLevel < 9 && item.Id != "pieds-palmes").ToArray();
                bool isBare = (slot == AvatarSlot.Hat || slot == AvatarSlot.Glasses || slot == AvatarSlot.Back) && _random.Next(100) < 55;
                bool isDressed = slot == AvatarSlot.Top || slot == AvatarSlot.Bottom || slot == AvatarSlot.Shoes || slot == AvatarSlot.Hair;
                _clothes[slot] = isBare ? items[0] : items[_random.Next(isDressed ? 1 : 0, items.Length)];
            }
            if (_paths.IsWinter) WrapUp();
            if (_paths.IsBeach) DressLightly();
            avatar.Dress(slot => _clothes[slot]);
            SetHighlightRenderers(avatar.GetComponentsInChildren<Renderer>().Where(item => item.gameObject.activeInHierarchy && item.transform != avatar.Skull).ToArray());
            do _node = _random.Next(_paths.Corners.Length);
            while (_paths.From(_node).Count == 0); // un coin sans chemin ne mène nulle part
            Choose();
            if (_crossing >= 0) Choose();
            _place = _length * (_crossing >= 0 ? 0f : (float)_random.NextDouble());
            Move();
            transform.rotation = Facing();
        }

        public override void Interact(IGameGateway gateway)
        {
            _talk = TalkSeconds;
            _notifications.Post($"{_name} : « {Say()} »");
        }

        private string Say()
        {
            string[] words = _paths.IsBeach ? s_beachWords : !_paths.IsWinter ? s_words : _town.Snow != null && _town.Snow.IsClosed ? s_stormWords : s_winterWords;
            return words[_random.Next(words.Length)];
        }

        /// <summary>Tenue d'été : ni bonnet, ni pull, ni bottes.</summary>
        private void DressLightly()
        {
            foreach ((AvatarSlot slot, string warm) in new[] { (AvatarSlot.Hat, "tete-bonnet"), (AvatarSlot.Glasses, "yeux-ski") })
                if (_clothes[slot].Id == warm) _clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot);
            foreach ((AvatarSlot slot, string warm) in new[] { (AvatarSlot.Top, "haut-pull"), (AvatarSlot.Top, "haut-sweat"), (AvatarSlot.Shoes, "pieds-bottes") })
                if (_clothes[slot].Id == warm) _clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot && item.RequiredLevel < 9 && item.Id != "haut-pull" && item.Id != "haut-sweat" && item.Id != "pieds-bottes");
        }

        /// <summary>Tenue d'hiver : bonnet, gros pull et bottes, parfois un masque de ski.</summary>
        private void WrapUp()
        {
            AvatarItem Pick(params string[] ids)
            {
                string id = ids[_random.Next(ids.Length)]; // tiré une seule fois, avant de chercher
                return AvatarCatalog.All.First(item => item.Id == id);
            }

            _clothes[AvatarSlot.Hat] = Pick("tete-bonnet", "tete-bonnet", "tete-bonnet", "tete-viking", "tete-casque-audio");
            _clothes[AvatarSlot.Top] = Pick("haut-pull", "haut-pull", "haut-sweat");
            _clothes[AvatarSlot.Bottom] = Pick("bas-jean", "bas-noir", "bas-beige", "bas-gris");
            _clothes[AvatarSlot.Shoes] = Pick("pieds-bottes");
            _clothes[AvatarSlot.Glasses] = Pick("yeux-aucun", "yeux-aucun", "yeux-ski", "yeux-rondes");
            _clothes[AvatarSlot.Back] = Pick("dos-aucun", "dos-aucun", "dos-sac");
        }

        /// <summary>Prend un trottoir au hasard, sans revenir sur ses pas si c'est possible.</summary>
        private void Choose()
        {
            int before = _walk;
            int[] ways = _paths.From(_node).ToArray();
            int[] others = ways.Where(i => i != before).ToArray();
            if (others.Length > 0) ways = others;
            _walk = ways[_random.Next(ways.Length)];
            Aim();
        }

        private void Aim()
        {
            _from = _paths.Corners[_node];
            _to = _paths.Corners[_paths.Other(_walk, _node)];
            _length = Vector3.Distance(_from, _to);
            _place = 0f;
            _crossing = _paths.Lines[_walk].Crossing;
            _isCrossing = false;
        }

        private Quaternion Facing()
        {
            Vector3 forward = _to - _from;
            return Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.z));
        }

        private void Move()
        {
            Vector3 forward = (_to - _from) / _length, wanted = _from + forward * _place + new Vector3(forward.z, 0f, -forward.x) * KeepRight, position = transform.position;
            if (_isCrossing) wanted.y -= _paths.Drop;
            float height = wanted.y;
            float y = Mathf.Abs(position.y - height) > 1f ? height : Mathf.MoveTowards(position.y, height, Time.deltaTime * 0.9f);
            // Au coin, il glisse d'un trottoir à l'autre au lieu de sauter.
            Vector3 flat = Vector3.MoveTowards(new Vector3(position.x, 0f, position.z), new Vector3(wanted.x, 0f, wanted.z), (position - wanted).sqrMagnitude > 9f ? float.MaxValue : _pace * 1.6f * Time.deltaTime);
            transform.position = new Vector3(flat.x, y, flat.z);
        }

        public void Walk(float seconds)
        {
            float speed = _pace;
            _talk = Mathf.Max(0f, _talk - seconds);
            Quaternion facing = Facing();
            if (_talk > 0f)
            {
                speed = 0f;
                Vector3 towards = _town.PlayerPosition - transform.position;
                towards.y = 0f;
                if (towards.sqrMagnitude > 0.01f) facing = Quaternion.LookRotation(towards);
            }
            else if (_crossing >= 0 && !_isCrossing)
            {
                if (_town.CanCross(_crossing)) _isCrossing = true;
                else speed = 0f;
            }
            else if (_town.IsInTheWay(transform.position, facing * Vector3.forward))
            {
                speed = 0f;
                _wait += seconds;
                if (_wait > PatienceSeconds && !_isCrossing)
                {
                    float done = _place;
                    _node = _paths.Other(_walk, _node);
                    Aim();
                    _place = _length - done;
                    _wait = 0f;
                }
            }
            else _wait = 0f;

            Vector3 before = transform.position;
            _place += speed * seconds;
            if (_place >= _length)
            {
                _node = _paths.Other(_walk, _node);
                Choose();
            }
            if (speed > 0f) Move();
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 260f * seconds);

            // Marche, et petit signe de la main quand on lui parle
            float blend = 1f - Mathf.Exp(-9f * seconds), moved = Vector3.Distance(before, transform.position);
            _step += moved * StepsPerMeter * Mathf.PI / 2f;
            _swing = Mathf.Lerp(_swing, speed > 0f ? 26f : 0f, blend);
            _wave = Mathf.Lerp(_wave, _talk > TalkSeconds - 1.8f ? 1f : 0f, blend);
            float stride = Mathf.Sin(_step) * _swing;
            avatar.LeftLeg.localRotation = Quaternion.Euler(-stride, 0f, 0f);
            avatar.RightLeg.localRotation = Quaternion.Euler(stride, 0f, 0f);
            avatar.LeftArm.localRotation = Quaternion.Euler(stride * 0.8f, 0f, -4f);
            avatar.RightArm.localRotation = Quaternion.Slerp(Quaternion.Euler(-stride * 0.8f, 0f, 4f), Quaternion.Euler(0f, 0f, 142f + 16f * Mathf.Sin(Time.time * 11f)), _wave);
            avatar.transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Cos(_step)) * _swing * 0.0006f, 0f);
        }
    }
}
