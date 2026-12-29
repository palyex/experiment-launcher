using System;
using System.Collections.Generic;
using AIIndustry.Core;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>
    /// Montre l'heure et la météo de la partie : soleil, lune, ciel, lumière ambiante, brume, pluie, sols mouillés,
    /// fenêtres et lampadaires. Elle ne décide de rien : la partie donne l'heure et le temps, elle les dessine.
    /// </summary>
    public sealed class SkyView : MonoBehaviour
    {
        /// <summary>Matériau qui s'éclaire la nuit : fenêtres habitées, lampadaires.</summary>
        [Serializable]
        public struct NightMaterial
        {
            public Material material;
            [ColorUsage(false, true)] public Color glow;
        }

        /// <summary>Ce qu'un temps change dans l'image. Tout va de 0 à 1, sauf la brume (densité).</summary>
        private readonly struct Look
        {
            public Look(float cover, float dark, float rain, float fog, float haze, float wind)
            {
                Cover = cover;
                Dark = dark;
                Rain = rain;
                Fog = fog;
                Haze = haze;
                Wind = wind;
            }

            public readonly float Cover, Dark, Rain, Fog, Haze, Wind;

            public static Look Towards(Look a, Look b, float step) => new Look(Mathf.MoveTowards(a.Cover, b.Cover, step), Mathf.MoveTowards(a.Dark, b.Dark, step),
                Mathf.MoveTowards(a.Rain, b.Rain, step), Mathf.MoveTowards(a.Fog, b.Fog, step * 0.05f), Mathf.MoveTowards(a.Haze, b.Haze, step), Mathf.MoveTowards(a.Wind, b.Wind, step));
        }

        private const int MaxShelters = 32; // comme dans Pluie.shader
        private const float ChangeSeconds = 14f, WetSeconds = 18f, DrySeconds = 70f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Smoothness = Shader.PropertyToID("_Smoothness"), EmissionColor = Shader.PropertyToID("_EmissionColor"),
            Zenith = Shader.PropertyToID("_Zenith"), Horizon = Shader.PropertyToID("_Horizon"), SunColor = Shader.PropertyToID("_SunColor"), CloudLit = Shader.PropertyToID("_CloudLit"),
            CloudShade = Shader.PropertyToID("_CloudShade"), Hills = Shader.PropertyToID("_Hills"), SunDirection = Shader.PropertyToID("_SunDirection"), MoonDirection = Shader.PropertyToID("_MoonDirection"),
            Photos = Shader.PropertyToID("_Photos"), Cover = Shader.PropertyToID("_Cover"), Haze = Shader.PropertyToID("_Haze"), Night = Shader.PropertyToID("_Night"), Glow = Shader.PropertyToID("_Glow"),
            AirDensity = Shader.PropertyToID("_AirDensite"), AirLamps = Shader.PropertyToID("_AirLampes"), WindForce = Shader.PropertyToID("_QuartierVent"), RainForce = Shader.PropertyToID("_PluieForce"), RainLight = Shader.PropertyToID("_PluieLumiere"),
            WindBlown = Shader.PropertyToID("_QuartierSouffle"), ShelterMin = Shader.PropertyToID("_PluieAbrisMin"), ShelterMax = Shader.PropertyToID("_PluieAbrisMax");

        [Tooltip("Soleil le jour, lune la nuit.")]
        [SerializeField] private Light sun;
        [SerializeField] private Material skyMaterial;
        [SerializeField] private ReflectionProbe skyReflections;
        [Tooltip("Gouttes et éclaboussures.")]
        [SerializeField] private Renderer[] rain = Array.Empty<Renderer>();
        [Tooltip("Flocons, à la montagne.")]
        [SerializeField] private Renderer[] snow = Array.Empty<Renderer>();
        [SerializeField] private Light[] nightLights = Array.Empty<Light>();
        [SerializeField] private NightMaterial[] nightMaterials = Array.Empty<NightMaterial>();
        [Tooltip("Sols et routes : ils foncent et brillent sous la pluie.")]
        [SerializeField] private Material[] wetMaterials = Array.Empty<Material>();

        private readonly Dictionary<Material, Material> _copies = new Dictionary<Material, Material>();
        private readonly List<Material> _wet = new List<Material>();
        private readonly List<(Material Copy, Color Glow)> _glowing = new List<(Material, Color)>();
        private readonly Dictionary<Material, Color> _dryColors = new Dictionary<Material, Color>();
        private readonly Dictionary<Material, float> _drySmoothness = new Dictionary<Material, float>();
        private LocalGame _game;
        private Material _sky;
        private ReflectionProbe _probe;
        private readonly List<(Light Light, float Power)> _lights = new List<(Light, float)>();
        private readonly List<PlayerSpaceView> _buildings = new List<PlayerSpaceView>();
        private readonly List<Bounds> _shops = new List<Bounds>(), _covers = new List<Bounds>();
        private Look _look;
        private bool _isCold, _isTropical;
        private float _blown, _wetness, _lamps = -1f, _flash, _nextFlash, _thunderIn = -1f, _thunderDelay = 1f;
        private float _reflectedDay = -1f, _reflectedCover, _reflectionDelay;

        /// <summary>Un coup de tonnerre se fait entendre, de 0 (loin) à 1 (tout près).</summary>
        public event Action<float> Thunder;

        /// <summary>1 : le joueur est dehors. 0 : il est chez lui.</summary>
        public float Outside { get; private set; }

        /// <summary>1 en plein jour, 0 en pleine nuit.</summary>
        public float Daylight { get; private set; } = 1f;
        /// <summary>Pluie qui tombe, de 0 à 1. À la montagne, c'est de la neige.</summary>
        public float Rain => _isCold ? 0f : _look.Rain;
        public float Snow => _isCold ? _look.Rain : 0f;
        public bool IsCold => _isCold;

        /// <summary>Vrai aux îles : la mer et ses mouettes s'entendent.</summary>
        public bool IsTropical => _isTropical;
        public float Wind => _look.Wind;
        public bool AreLampsLit => _lamps > 0.5f;

        /// <summary>Appelé par l'éditeur quand il construit le quartier.</summary>
        public SkyView Define(NightMaterial[] materials)
        {
            nightMaterials = materials;
            return this;
        }

        public void Initialize(LocalGame game)
        {
            _game = game;
            _isCold = RegionCatalog.Get(game.Region.Region).IsCold;
            _isTropical = RegionCatalog.Get(game.Region.Region).HasSea;
            _sky = new Material(skyMaterial);
            RenderSettings.skybox = _sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            foreach (Light item in nightLights) _lights.Add((item, item.intensity));
            CopyMaterials();

            _probe = game.Space.GetComponentInChildren<ReflectionProbe>();
            _look = LookOf(game.Gateway.World.Weather);
            _wetness = Rain > 0f ? 1f : 0f;
            Outside = IsOutside ? 1f : 0f;
            Draw();
        }

        /// <summary>Un bâtiment apparaît dans la rue : ses lampes, ses vitres et ses sols suivent le ciel, et il n'y pleut pas.</summary>
        public void Adopt(PlayerSpaceView building)
        {
            _buildings.Add(building);
            foreach (Light item in building.NightLights) _lights.Add((item, item.intensity));
            UseCopies(building.GetComponentsInChildren<MeshRenderer>(true));
            _lamps = -1f; // à rallumer s'il fait nuit
            Shelter();
        }

        /// <summary>Magasin ouvert à tous : on y est à l'abri.</summary>
        public void AdoptShop(Bounds inside)
        {
            _shops.Add(inside);
            Shelter();
        }

        /// <summary>Passage couvert, un tunnel : il n'y neige pas, mais on y est toujours dehors.</summary>
        public void AdoptCover(Bounds inside)
        {
            _covers.Add(inside);
            Shelter();
        }

        /// <summary>Objet apparu en cours de partie : ses phares et ses vitres suivent le ciel.</summary>
        public void Follow(MeshRenderer[] renderers) => UseCopies(renderers);

        /// <summary>À appeler avant de détruire un bâtiment.</summary>
        public void Forget(PlayerSpaceView building)
        {
            if (!_buildings.Remove(building)) return;
            _lights.RemoveAll(item => Array.IndexOf(building.NightLights, item.Light) >= 0);
            Shelter();
        }

        private void Shelter()
        {
            var min = new Vector4[MaxShelters];
            var max = new Vector4[MaxShelters];
            int count = 0;
            foreach (Bounds cover in _shops.Concat(_covers))
            {
                min[count] = cover.min;
                max[count++] = cover.max;
            }
            foreach (PlayerSpaceView building in _buildings)
                foreach (Bounds roof in building.Roofs)
                {
                    if (count == MaxShelters) break;
                    min[count] = roof.min;
                    max[count++] = roof.max;
                }
            Shader.SetGlobalVectorArray(ShelterMin, min);
            Shader.SetGlobalVectorArray(ShelterMax, max);
        }

        private bool IsOutside => _game.IsAtTitle || !_buildings.Exists(building => building.Contains(_game.Player.transform.position)) && !_shops.Exists(shop => shop.Contains(_game.Player.transform.position + Vector3.up * 0.5f));

        private void Update()
        {
            if (_game == null) return;
            _look = Look.Towards(_look, LookOf(_game.Gateway.World.Weather), Time.deltaTime / ChangeSeconds);
            _wetness = Mathf.MoveTowards(_wetness, Rain > 0.2f ? 1f : 0f, Time.deltaTime / (Rain > 0.2f ? WetSeconds : DrySeconds));
            Outside = Mathf.MoveTowards(Outside, IsOutside ? 1f : 0f, Time.deltaTime / 0.6f);
            PlayStorm();
            Draw();
        }

        private void OnDestroy()
        {
            Destroy(_sky);
            foreach (Material copy in _copies.Values) Destroy(copy);
        }

        /// <summary>À la montagne, il neige : quelques flocons par temps gris, une vraie tempête quand il y a de l'orage en ville.</summary>
        private static Look MountainLookOf(Weather weather)
        {
            switch (weather)
            {
                case Weather.Cloudy: return new Look(0.45f, 0f, 0.06f, 0.0017f, 0.16f, 0.3f);
                case Weather.Overcast: return new Look(0.92f, 0.12f, 0.35f, 0.0036f, 0.75f, 0.35f);
                case Weather.Rain: return new Look(1f, 0.2f, 0.7f, 0.0065f, 0.95f, 0.55f);
                case Weather.Storm: return new Look(1f, 0.4f, 1f, 0.026f, 1f, 1.7f);
                case Weather.Fog: return new Look(0.75f, 0.05f, 0.12f, 0.022f, 1f, 0.1f);
                default: return new Look(0.14f, 0f, 0f, 0.0013f, 0.05f, 0.2f);
            }
        }

        /// <summary>Aux îles, l'air est clair et la brise ne tombe jamais tout à fait.</summary>
        private static Look IslandsLookOf(Weather weather)
        {
            switch (weather)
            {
                case Weather.Cloudy: return new Look(0.38f, 0f, 0f, 0.0011f, 0.1f, 0.45f);
                case Weather.Overcast: return new Look(0.85f, 0.2f, 0f, 0.0022f, 0.25f, 0.6f);
                case Weather.Rain: return new Look(1f, 0.4f, 0.7f, 0.0068f, 0.5f, 0.85f);
                case Weather.Storm: return new Look(1f, 0.8f, 1f, 0.0095f, 0.6f, 1.7f);
                case Weather.Fog: return new Look(0.55f, 0.05f, 0f, 0.0075f, 0.6f, 0.25f);
                default: return new Look(0.1f, 0f, 0f, 0.0009f, 0.04f, 0.35f);
            }
        }

        private Look LookOf(Weather weather)
        {
            if (_isCold) return MountainLookOf(weather);
            if (_isTropical) return IslandsLookOf(weather);
            switch (weather)
            {
                case Weather.Cloudy: return new Look(0.5f, 0.05f, 0f, 0.0028f, 0.12f, 0.35f);
                case Weather.Overcast: return new Look(0.95f, 0.3f, 0f, 0.0055f, 0.3f, 0.5f);
                case Weather.Rain: return new Look(1f, 0.5f, 0.6f, 0.014f, 0.55f, 0.7f);
                case Weather.Storm: return new Look(1f, 0.85f, 1f, 0.018f, 0.6f, 1.6f);
                case Weather.Fog: return new Look(0.8f, 0.15f, 0f, 0.05f, 1f, 0.1f);
                default: return new Look(0.16f, 0f, 0f, 0.0021f, 0.05f, 0.25f);
            }
        }

        // ---------- Orage ----------

        private void PlayStorm()
        {
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 3.2f);
            if (_thunderIn > 0f && (_thunderIn -= Time.deltaTime) <= 0f) Thunder?.Invoke(1f - Mathf.InverseLerp(0.3f, 3.5f, _thunderDelay));
            if (_look.Dark < 0.75f) return;
            _nextFlash -= Time.deltaTime;
            if (_nextFlash > 0f) return;
            // Un éclair est souvent double ; le tonnerre arrive d'autant plus tard qu'il est tombé loin.
            bool again = _flash <= 0f && UnityEngine.Random.value < 0.5f;
            _flash = UnityEngine.Random.Range(0.6f, 1f);
            _nextFlash = again ? 0.16f : UnityEngine.Random.Range(6f, 17f);
            if (_thunderIn <= 0f) _thunderIn = _thunderDelay = UnityEngine.Random.Range(0.3f, 3.5f);
        }

        // ---------- Image ----------

        private void Draw()
        {
            IReadOnlyWorld world = _game.Gateway.World;
            var hour = (float)world.Hour;
            Vector3 sunSide = SunSide(hour), moonSide = MoonSide(hour);
            float height = Mathf.Asin(sunSide.y) * Mathf.Rad2Deg;
            Daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-8f, 9f, height));
            float dusk = Mathf.Exp(-Mathf.Pow((height - 1.5f) / 7f, 2f)), cover = _look.Cover, clear = 1f - Mathf.Clamp01(cover * 0.96f), dark = _look.Dark;

            // Soleil, puis lune : la même lumière change de rôle quand elle est éteinte.
            bool isSun = height > -2f;
            Vector3 side = isSun ? sunSide : moonSide;
            sun.transform.rotation = Quaternion.LookRotation(-side);
            Color daylight = Color.Lerp(Color.Lerp(new Color(1f, 0.48f, 0.2f), new Color(1f, 0.85f, 0.67f), Mathf.InverseLerp(0f, 18f, height)), new Color(1f, 0.95f, 0.87f), Mathf.InverseLerp(18f, 50f, height));
            float power = isSun ? 3f * Mathf.InverseLerp(-1f, 9f, height) : 0.55f * Mathf.InverseLerp(-3f, -10f, height) * Mathf.InverseLerp(0f, 12f, Mathf.Asin(moonSide.y) * Mathf.Rad2Deg);
            power *= Mathf.Lerp(1f, 0.1f, Mathf.InverseLerp(0.3f, 0.95f, cover)) * (1f - dark * 0.5f);
            sun.color = Color.Lerp(isSun ? daylight : new Color(0.55f, 0.68f, 1f), new Color(0.8f, 0.88f, 1f), _flash);
            sun.intensity = power + _flash * 2.2f;
            sun.shadowStrength = Mathf.Lerp(0.95f, 0.6f, cover);

            // Ciel
            Color grey = Color.Lerp(new Color(0.12f, 0.13f, 0.16f), new Color(0.6f, 0.65f, 0.7f), Daylight) * (1f - dark * 0.55f);
            Color zenith = Color.Lerp(Color.Lerp(new Color(0.055f, 0.085f, 0.19f), new Color(0.17f, 0.37f, 0.72f), Daylight), new Color(0.2f, 0.24f, 0.42f), dusk * 0.6f);
            Color horizon = Color.Lerp(Color.Lerp(new Color(0.14f, 0.18f, 0.29f), new Color(0.66f, 0.78f, 0.9f), Daylight), new Color(0.95f, 0.5f, 0.28f), dusk * 0.75f);
            float veiled = Mathf.Clamp01(cover * 1.1f - 0.25f);
            zenith = Color.Lerp(zenith, grey * 0.9f, veiled) + Color.white * (_flash * 0.3f);
            horizon = Color.Lerp(horizon, grey, veiled) + Color.white * (_flash * 0.2f);
            Color litCloud = Color.Lerp(Color.Lerp(new Color(0.19f, 0.22f, 0.31f), new Color(0.98f, 0.98f, 0.98f), Daylight), new Color(1f, 0.6f, 0.42f), dusk * 0.7f);
            litCloud = Color.Lerp(litCloud, grey * 1.12f, veiled) + Color.white * (_flash * 0.5f);
            _sky.SetColor(Zenith, zenith);
            _sky.SetColor(Horizon, horizon);
            _sky.SetColor(SunColor, daylight * Mathf.InverseLerp(-6f, 3f, height));
            _sky.SetColor(CloudLit, litCloud);
            _sky.SetColor(CloudShade, Color.Lerp(litCloud * 0.62f, zenith, 0.25f));
            _sky.SetColor(Hills, Color.Lerp(new Color(0.06f, 0.08f, 0.13f), new Color(0.26f, 0.38f, 0.36f), Daylight));
            _sky.SetVector(SunDirection, sunSide);
            _sky.SetVector(MoonDirection, moonSide);
            _sky.SetFloat(Cover, cover);
            // Ciels photographiés : jour, couchant ou couvert. La nuit garde ses étoiles et sa lune. L'image tourne avec le soleil.
            float closed = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.9f, cover)), low = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 4f, height));
            float lit = Mathf.Max(Daylight, Mathf.InverseLerp(-11f, -5f, height));
            _sky.SetVector(Photos, new Vector4((1f - closed) * (1f - low) * lit, (1f - closed) * low * lit, closed * lit, Mathf.Atan2(sunSide.x, sunSide.z) / (2f * Mathf.PI)));
            _sky.SetFloat(Haze, _look.Haze);
            _sky.SetFloat(Night, 1f - Daylight);
            _sky.SetFloat(Glow, Mathf.Lerp(0.45f, 1f, dusk));

            // Lumière ambiante. Chez soi, la nuit reste assez claire pour travailler sans lampe.
            float night = 1f - Daylight, dim = 1f - dark * 0.35f;
            float home = 1f - Outside;
            RenderSettings.ambientSkyColor = Ambient(new Color(0.5f, 0.52f, 0.56f), new Color(0.4f, 0.37f, 0.46f), new Color(0.17f, 0.21f, 0.35f), new Color(0.27f, 0.28f, 0.33f));
            RenderSettings.ambientEquatorColor = Ambient(new Color(0.46f, 0.45f, 0.43f), new Color(0.44f, 0.35f, 0.31f), new Color(0.14f, 0.17f, 0.27f), new Color(0.24f, 0.24f, 0.27f));
            RenderSettings.ambientGroundColor = Ambient(new Color(0.34f, 0.29f, 0.25f), new Color(0.26f, 0.21f, 0.19f), new Color(0.06f, 0.075f, 0.11f), new Color(0.18f, 0.16f, 0.16f));
            if (_isCold)
            {
                // La neige renvoie la lumière du ciel : les ombres sont claires et bleutées.
                RenderSettings.ambientEquatorColor *= Color.Lerp(Color.white, new Color(1.06f, 1.16f, 1.3f), Outside);
                RenderSettings.ambientGroundColor *= Color.Lerp(Color.white, new Color(1.5f, 1.75f, 2.1f), Outside);
            }
            if (_isTropical)
            {
                // Le sable clair et l'eau renvoient le soleil sous les toits.
                RenderSettings.ambientEquatorColor *= Color.Lerp(Color.white, new Color(1.08f, 1.12f, 1.12f), Outside);
                RenderSettings.ambientGroundColor *= Color.Lerp(Color.white, new Color(1.5f, 1.42f, 1.24f), Outside);
            }
            RenderSettings.fogColor = horizon;
            RenderSettings.fogDensity = _look.Fog;

            // Lumière volumétrique : la poussière d'une pièce se voit de près ; dehors, l'air s'épaissit à l'aube, le soir et par mauvais temps.
            float air = Mathf.Lerp(0.05f, 0.006f + 0.007f * dusk + 0.004f * night + 0.35f * Mathf.Max(0f, _look.Fog - 0.002f), Outside);
            Shader.SetGlobalFloat(AirDensity, _game.Preferences.HasVolumetricLight ? air : 0f);
            Shader.SetGlobalFloat(AirLamps, Mathf.Lerp(0.12f, 1.6f, Outside));

            Color Ambient(Color day, Color evening, Color outsideNight, Color insideNight) =>
                Color.Lerp(Color.Lerp(day, evening, dusk * 0.6f) * dim, Color.Lerp(outsideNight, insideNight, home), night) + Color.white * (_flash * 0.12f);

            // Pluie et vent
            bool falls = _look.Rain > 0.01f;
            foreach (Renderer item in rain) item.enabled = falls && !_isCold;
            foreach (Renderer item in snow) item.enabled = falls && _isCold;
            Shader.SetGlobalFloat(RainForce, _look.Rain);
            // Le vent d'une tempête souffle par rafales. Il avance dans le temps : une rafale ne fait pas sauter les flocons.
            float gust = _look.Wind * (_look.Wind > 1f ? 0.72f + 0.5f * Mathf.PerlinNoise(Time.time * 0.23f, 3.7f) : 1f);
            _blown += gust * Time.deltaTime;
            Shader.SetGlobalFloat(WindForce, gust);
            Shader.SetGlobalFloat(WindBlown, _blown);
            Shader.SetGlobalColor(RainLight, Color.Lerp(horizon * 1.25f + Color.white * 0.06f, Color.white, _flash * 0.6f));
            foreach (Material item in _wet)
            {
                item.SetColor(BaseColor, _dryColors[item] * Color.Lerp(Color.white, new Color(0.52f, 0.54f, 0.58f), _wetness));
                item.SetFloat(Smoothness, Mathf.Lerp(_drySmoothness[item], 0.68f, _wetness));
            }

            // L'éclairage public s'allume au crépuscule, et par temps très sombre.
            float lamps = Mathf.Clamp01(Mathf.InverseLerp(0.75f, 0.35f, Daylight * (1f - dark * 0.45f)));
            if (!Mathf.Approximately(lamps, _lamps))
            {
                _lamps = lamps;
                foreach ((Light item, float full) in _lights)
                {
                    item.enabled = lamps > 0f;
                    item.intensity = full * lamps;
                }
                foreach ((Material copy, Color glow) in _glowing) copy.SetColor(EmissionColor, glow * lamps);
            }
            Reflect(cover);
        }

        /// <summary>Les reflets coûtent cher à refaire : seulement quand la lumière a vraiment changé.</summary>
        private void Reflect(float cover)
        {
            _reflectionDelay -= Time.deltaTime;
            if (_reflectionDelay > 0f || Mathf.Abs(Daylight - _reflectedDay) < 0.06f && Mathf.Abs(cover - _reflectedCover) < 0.12f) return;
            _reflectedDay = Daylight;
            _reflectedCover = cover;
            _reflectionDelay = 1f;
            skyReflections.RenderProbe();
            if (_probe != null) _probe.RenderProbe();
        }

        /// <summary>Direction du soleil : il se lève derrière la maison, éclaire la façade l'après-midi et se couche à l'ouest.</summary>
        private static Vector3 SunSide(float hour)
        {
            const float rise = (float)GameWorld.Sunrise, set = (float)GameWorld.Sunset;
            bool day = hour >= rise && hour <= set;
            float share = day ? (hour - rise) / (set - rise) : Mathf.Repeat(hour - set, 24f) / (24f - set + rise);
            return Side(day ? 20f + share * 270f : 290f + share * 90f, day ? Mathf.Sin(share * Mathf.PI) * 56f : -Mathf.Sin(share * Mathf.PI) * 40f);
        }

        private static Vector3 MoonSide(float hour)
        {
            float share = Mathf.Repeat(hour - 20f, 24f) / 11f;
            return Side(70f + share * 220f, share <= 1f ? Mathf.Sin(share * Mathf.PI) * 48f : -30f);
        }

        private static Vector3 Side(float yaw, float height) => Quaternion.Euler(-height, yaw, 0f) * Vector3.forward;

        // ---------- Matériaux ----------

        /// <summary>Travaille sur des copies : les matériaux du projet ne sont jamais modifiés en jouant.</summary>
        private void CopyMaterials()
        {
            foreach (Material source in wetMaterials)
            {
                Material copy = Copy(source);
                _wet.Add(copy);
                _dryColors[copy] = source.GetColor(BaseColor);
                _drySmoothness[copy] = source.GetFloat(Smoothness);
            }
            foreach (NightMaterial item in nightMaterials) _glowing.Add((Copy(item.material), item.glow));

            UseCopies(FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        private void UseCopies(MeshRenderer[] renderers)
        {
            foreach (MeshRenderer item in renderers)
            {
                Material[] materials = item.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null && _copies.TryGetValue(materials[i], out Material copy))
                    {
                        materials[i] = copy;
                        changed = true;
                    }
                if (changed) item.sharedMaterials = materials;
            }
        }

        private Material Copy(Material source) => _copies[source] = new Material(source);
    }
}
