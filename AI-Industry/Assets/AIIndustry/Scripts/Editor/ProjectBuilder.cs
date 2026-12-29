using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIIndustry.Gameplay;
using AIIndustry.Rendering;
using AIIndustry.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Menu « AI Industry » : reconstruit la scène du jeu ou crée le jeu pour Windows.
    /// Reconstruire remplace la scène et les prefabs : vos modifications manuelles y seraient perdues.
    /// </summary>
    public static class ProjectBuilder
    {
        private const string Root = ArtLibrary.Root;
        public const string ScenePath = Root + "/Scenes/Jeu.unity";

        [MenuItem("AI Industry/Reconstruire le jeu...", priority = 20)]
        private static void RebuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Reconstruire le jeu",
                    "La scène « Jeu », les locaux et le prefab du joueur vont être recréés. Vos modifications manuelles sur ces éléments seront perdues.",
                    "Reconstruire", "Annuler")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Rebuild();
        }

        public static void Rebuild()
        {
            // La scène d'abord : son ouverture décharge les assets chargés avant elle.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var art = new ArtLibrary();
            GameConfig gameConfig = LoadOrCreate<GameConfig>("Settings/Jeu/ReglagesPartie.asset");
            PlayerConfig playerConfig = LoadOrCreate<PlayerConfig>("Settings/Jeu/ReglagesJoueur.asset");

            ConfigureLighting(art);
            AddVolumetricLight();

            var products = new ProductBuilder(art);
            ProductModelLibrary models = products.Build(LoadOrCreate<ProductModelLibrary>("Settings/Jeu/ModelesProduits.asset"));
            var hardware = new HardwareBuilder(art, products, models);
            var avatars = new AvatarBuilder(art, products);
            AvatarView avatar = avatars.BuildAvatar(avatars.BuildLibrary(LoadOrCreate<AvatarLibrary>("Settings/Jeu/Vetements.asset")));
            var outside = new OutsideBuilder(art, hardware, products, avatar);

            PlayerSpaceView[] spaces =
            {
                new BedroomBuilder(art, products, hardware, outside).Build(), new GarageBuilder(art, products, hardware, outside).Build(),
                new WarehouseBuilder(art, products, hardware, outside).Build(), new DataCenterBuilder(art, products, hardware, outside).Build(),
                new SmallChaletBuilder(art, products, hardware, outside).Build(), new LargeChaletBuilder(art, products, hardware, outside).Build(),
                new RefugeBuilder(art, products, hardware, outside).Build(), new ObservatoryBuilder(art, products, hardware, outside).Build(),
                new SmallVillaBuilder(art, products, hardware, outside).Build(), new LargeVillaBuilder(art, products, hardware, outside).Build(),
                new MarinaBuilder(art, products, hardware, outside).Build(), new LagoonPalaceBuilder(art, products, hardware, outside).Build()
            };
            StyleLibrary styles = LoadOrCreate<StyleLibrary>("Settings/Jeu/Styles.asset");
            var styleBuilder = new StyleBuilder(art, styles);
            var prefabs = new List<Object>();
            foreach (PlayerSpaceView space in spaces)
            {
                space.PlaceOn(HomesView.PlotPosition(0), HomesView.PlotYaw(0)); // la version compilée fige le décor là où il est : chaque local est déjà sur le terrain du joueur
                styleBuilder.Equip(space);
                space.SetOccupied(space.Premises == Core.Premises.Bedroom);
                prefabs.Add(PrefabUtility.SaveAsPrefabAssetAndConnect(space.gameObject, $"{Root}/Prefabs/{space.name}.prefab", InteractionMode.AutomatedAction).GetComponent<PlayerSpaceView>());
            }
            var garage = new VehicleBuilder(art, products, models, hardware.Carton);
            VehicleLibrary vehicleLibrary = garage.Build(LoadOrCreate<VehicleLibrary>("Settings/Jeu/Vehicules.asset"));
            PlayerRig player = BuildPlayerPrefab(art, playerConfig, models, hardware, avatar);

            FriendsView friends = new GameObject("Amis").AddComponent<FriendsView>().Set("prefab", BuildFriendPrefab(models, hardware, avatar));

            var volume = new GameObject("Rendu_Image").AddComponent<Volume>();
            volume.sharedProfile = BuildVolumeProfile();

            HomesView homes = new GameObject("Bases").AddComponent<HomesView>().Set("prefabs", prefabs.ToArray());
            VehiclesView vehicles = new GameObject("Vehicules").AddComponent<VehiclesView>().Set("library", vehicleLibrary);
            VehicleStudio studio = garage.BuildStudio(vehicleLibrary);
            var animals = new PetBuilder(art, products);
            PetLibrary petLibrary = animals.BuildLibrary(LoadOrCreate<PetLibrary>("Settings/Jeu/Animaux.asset"));

            // Les cartes, l'une sur l'autre : GameBootstrap ne montre que celle du joueur.
            GameObject townRoot = outside.BuildNeighbourhood();
            TownLife town = new TownBuilder(art, products).Build(avatar, outside.Gates);
            RegionView townView = BuildRegion(Core.Region.Town, outside.FreeHouses, avatars.BuildShop(avatar, AvatarBuilder.ShopFront), animals.BuildShop(petLibrary, PetBuilder.ShopFront), townRoot, town.gameObject);
            townView.Define(Rect.MinMaxRect(-172f, -120f, 172f, 149f), new RegionView.Place { name = "Aérodrome, vers la montagne", position = new Vector3(0f, 0f, OutsideBuilder.AirfieldZ), icon = "plane" }, new RegionView.Place { name = "Fil Rouge, vêtements", position = AvatarBuilder.ShopFront, icon = "shirt" }, new RegionView.Place { name = "Patte Douce, animalerie", position = PetBuilder.ShopFront, icon = "paw-print" },
                new RegionView.Place { name = "Parc des Puces", position = OutsideBuilder.ParkCenter, icon = "trees" }, new RegionView.Place { name = "Place de la Mairie", position = OutsideBuilder.SquareCenter, icon = "landmark" },
                new RegionView.Place { name = "Cinéma Le Pixel", position = OutsideBuilder.CinemaFront, icon = "clapperboard" }, new RegionView.Place { name = "Rue des Cerisiers", position = OutsideBuilder.SouthCenter, icon = "house" },
                new RegionView.Place { name = "Tunnel, vers la montagne", position = new Vector3(96f, 0f, -13.4f), icon = "signpost" },
                new RegionView.Place { name = "Tunnel, vers les îles", position = new Vector3(-96f, 0f, -13.4f), icon = "ship" });
            var mountain = new MountainBuilder(art, products, outside);
            GameObject mountainRoot = mountain.Build();
            SnowyRoads snow = mountain.BuildSnowCovers();
            TownLife village = new TownBuilder(art, products).BuildMountain(mountain.Road, snow, avatar);
            RegionView mountainView = BuildRegion(Core.Region.Mountain, mountain.FreeHouses, avatars.BuildShop(avatar, MountainBuilder.ClothesFront), animals.BuildShop(petLibrary, MountainBuilder.PetFront), mountainRoot, snow.gameObject, village.gameObject);
            mountain.Dress(mountainView);
            var islands = new IslandsBuilder(art, products, outside);
            GameObject islandsRoot = islands.Build();
            TownLife port = new TownBuilder(art, products).BuildIslands(avatar);
            RegionView islandsView = BuildRegion(Core.Region.Islands, islands.FreeHouses, avatars.BuildShop(avatar, IslandsBuilder.ClothesFront), animals.BuildShop(petLibrary, IslandsBuilder.PetFront), islandsRoot, port.gameObject);
            islands.Dress(islandsView);
            SkyView sky = outside.BuildSky();
            PetsView pets = new GameObject("Animaux").AddComponent<PetsView>().Set("library", petLibrary);
            GameSounds sounds = BuildSounds(LoadOrCreate<SoundLibrary>("Settings/Jeu/Sons.asset"), out OutdoorAmbience ambience);

            GameBootstrap bootstrap = new GameObject("Demarrage").AddComponent<GameBootstrap>()
                .Set("config", gameConfig).Set("playerPrefab", player).Set("spaces", spaces.Cast<Object>().ToArray())
                .Set("sounds", sounds).Set("ambience", ambience).Set("sky", sky).Set("friends", friends).Set("homes", homes).Set("vehicles", vehicles).Set("crashes", new CrashBuilder(art, products).Build()).Set("studio", studio).Set("partStudio", hardware.BuildStudio()).Set("shopStudio", hardware.BuildShopStudio()).Set("regions", new Object[] { townView, mountainView, islandsView }).Set("pets", pets).Set("towns", new Object[] { town, village, port }).Set("titleCamera", BuildTitleCamera());

            var interfaceObject = new GameObject("Interface");
            var document = interfaceObject.AddComponent<UIDocument>();
            document.panelSettings = BuildPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "/UI/Interface.uxml");
            interfaceObject.AddComponent<GameUI>().Set("bootstrap", bootstrap).Set("art", BuildInterfaceArt().Set("styles", styles).Set("vehicles", vehicleLibrary).Set("clothes", LoadOrCreate<AvatarLibrary>("Settings/Jeu/Vetements.asset")));

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[AI Industry] Quartier reconstruit.");
        }

        /// <summary>Réunit ce qui n'existe que dans une région.</summary>
        private static RegionView BuildRegion(Core.Region region, IEnumerable<GameObject> freeHouses, ClothesShop shop, PetShop petShop, params GameObject[] roots) =>
            new GameObject("Region_" + region).AddComponent<RegionView>().Set("region", region).Set("freeHouses", freeHouses.Cast<Object>().ToArray()).Set("shop", shop).Set("petShop", petShop)
                .Set("tunnels", roots.SelectMany(root => root.GetComponentsInChildren<TunnelView>(true)).Cast<Object>().ToArray())
                .Set("airplane", roots.Select(root => root.GetComponentInChildren<AirplaneView>(true)).First(plane => plane != null))
                .Set("roots", roots.Append(shop.gameObject).Append(petShop.gameObject).Cast<Object>().ToArray());

        [MenuItem("AI Industry/Créer le jeu pour Windows (version d'essai)", priority = 40)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/AI INDUSTRY.exe");

        /// <summary>Utilisé pour les tests automatiques sous Linux.</summary>
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/AIIndustry.x86_64");

        private static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = target,
                targetGroup = BuildTargetGroup.Standalone,
                locationPathName = path,
                options = BuildOptions.CleanBuildCache,
                extraScriptingDefines = new[] { "OUTILS_DE_TEST" } // panneau F1, à retirer pour la version finale
            });
            // Identifiants du jeu en ligne, absents du dépôt (Outils/installer_epic.sh).
            if (target == BuildTarget.StandaloneWindows64 && File.Exists("epic.cfg")) File.Copy("epic.cfg", Path.Combine(Path.GetDirectoryName(path)!, "epic.cfg"), true);
            Debug.Log($"[BUILD] {target} : {report.summary.result}, {report.summary.totalErrors} erreur(s)");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        private static void ConfigureLighting(ArtLibrary art)
        {
            RenderSettings.skybox = art.Sky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.52f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.45f, 0.43f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.29f, 0.25f);
            RenderSettings.fog = true; // SkyView règle ensuite ciel, brume et lumière selon l'heure
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0021f;
            // Éclairage entièrement en temps réel : le joueur pourra tout déplacer, rien n'est précalculé.
            Lightmapping.lightingSettings = null;
        }

        /// <summary>Ajoute la lumière volumétrique au moteur de rendu, une seule fois.</summary>
        private static void AddVolumetricLight()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root + "/Settings/Rendu/PC_Renderer.asset");
            VolumetricLightFeature feature = renderer.rendererFeatures.OfType<VolumetricLightFeature>().FirstOrDefault();
            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<VolumetricLightFeature>();
                feature.name = "LumiereVolumetrique";
                AssetDatabase.AddObjectToAsset(feature, renderer);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
                var data = new SerializedObject(renderer);
                SerializedProperty features = data.FindProperty("m_RendererFeatures"), map = data.FindProperty("m_RendererFeatureMap");
                features.InsertArrayElementAtIndex(features.arraySize);
                features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
                map.InsertArrayElementAtIndex(map.arraySize);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                data.ApplyModifiedProperties();
            }
            feature.Set("shader", Shader.Find("Hidden/AI Industry/Rayons"));
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
        }

        private static PlayerRig BuildPlayerPrefab(ArtLibrary art, PlayerConfig config, ProductModelLibrary models, HardwareBuilder hardware, AvatarView avatar)
        {
            var root = new GameObject("Joueur") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.radius = 0.24f;
            controller.center = new Vector3(0f, 0.89f, 0f);
            controller.stepOffset = 0.2f;
            controller.skinWidth = 0.02f;
            controller.minMoveDistance = 0f;

            var head = new GameObject("Tete");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.64f, 0f);
            var camera = head.AddComponent<Camera>();
            camera.nearClipPlane = 0.04f;
            camera.farClipPlane = 760f;
            camera.fieldOfView = 68f;
            var listener = head.AddComponent<AudioListener>();
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.dithering = true; // pas de bandes dans le ciel de nuit
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            PlayerInputReader input = root.AddComponent<PlayerInputReader>()
                .Set("actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/Settings/Jeu/Commandes.inputactions"));
            PlayerMotor motor = root.AddComponent<PlayerMotor>().Set("config", config);
            PlayerLook look = root.AddComponent<PlayerLook>().Set("config", config).Set("head", head.transform);
            root.AddComponent<InteractionHighlighter>().Set("highlightMaterial", art.Transparent("Surbrillance", new Color(1f, 0.9f, 0.7f, 0.14f), 0f, false));
            PlayerInteractor interactor = root.AddComponent<PlayerInteractor>().Set("config", config).Set("viewPoint", head.transform);
            var hands = new GameObject("Mains");
            hands.transform.SetParent(head.transform, false);
            hands.transform.localPosition = new Vector3(0f, -0.3f, 0.6f);
            HeldItemView heldItem = root.AddComponent<HeldItemView>().Set("models", models).Set("carton", hardware.Carton).Set("carryPoint", hands.transform);
            FocusZoom zoom = root.AddComponent<FocusZoom>().Set("viewCamera", camera).Set("interactor", interactor).Set("hands", hands.transform);
            PlacementController placement = root.AddComponent<PlacementController>().Set("config", config).Set("viewPoint", head.transform).Set("models", models).Set("carton", hardware.Carton)
                .Set("free", art.Transparent("Pose_Libre", new Color(0.36f, 0.94f, 0.62f, 0.34f), 0f, false)).Set("blocked", art.Transparent("Pose_Bloquee", new Color(1f, 0.36f, 0.28f, 0.34f), 0f, false));
            Footsteps footsteps = root.AddComponent<Footsteps>();
            VehicleDriver driver = root.AddComponent<VehicleDriver>().Set("config", config).Set("head", head.transform).Set("avatarPrefab", avatar).Set("onFoot", new Object[] { motor, look, interactor, placement, zoom, footsteps });
            root.AddComponent<PlayerRig>().Set("input", input).Set("motor", motor).Set("look", look)
                .Set("interactor", interactor).Set("heldItem", heldItem).Set("placement", placement).Set("zoom", zoom).Set("footsteps", footsteps).Set("driver", driver).Set("viewCamera", camera).Set("audioListener", listener);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Joueur.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PlayerRig>();
        }

        /// <summary>Personnage des amis : un bonhomme habillé, et des mains comme celles du joueur.</summary>
        private static FriendView BuildFriendPrefab(ProductModelLibrary models, HardwareBuilder hardware, AvatarView avatarPrefab)
        {
            Transform Child(Transform parent, string name, Vector3 position)
            {
                Transform child = new GameObject(name).transform;
                child.SetParent(parent, false);
                child.localPosition = position;
                return child;
            }
            var root = new GameObject("Ami");
            Transform look = Child(root.transform, "Apparence", Vector3.zero);
            Transform head = Child(look, "Tete", new Vector3(0f, 1.64f, 0f)), hands = Child(head, "Mains", new Vector3(0f, -0.3f, 0.6f));
            var avatar = (AvatarView)PrefabUtility.InstantiatePrefab(avatarPrefab, look);
            HeldItemView heldItem = root.AddComponent<HeldItemView>().Set("models", models).Set("carton", hardware.Carton).Set("carryPoint", hands);
            root.AddComponent<FriendView>().Set("heldItem", heldItem).Set("look", look.gameObject).Set("head", head).Set("body", avatar.transform).Set("avatar", avatar);
            foreach (Transform item in root.GetComponentsInChildren<Transform>()) item.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/Ami.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<FriendView>();
        }

        /// <summary>Range les fichiers du dossier Audio par nom : « PasBois_2.ogg » est une variante de PasBois.</summary>
        private static GameSounds BuildSounds(SoundLibrary library, out OutdoorAmbience ambience)
        {
            var volumes = new Dictionary<SoundId, float>
            {
                [SoundId.PasBois] = 0.35f, [SoundId.PasDur] = 0.35f, [SoundId.PasHerbe] = 0.3f, [SoundId.PasNeige] = 0.4f, [SoundId.PasSable] = 0.34f, [SoundId.Bouton] = 0.35f, [SoundId.Refus] = 0.45f,
                [SoundId.Achat] = 0.5f, [SoundId.Livraison] = 0.5f, [SoundId.Interrupteur] = 0.7f, [SoundId.Carillon] = 0.3f, [SoundId.Termine] = 0.6f, [SoundId.Visser] = 0.6f, [SoundId.Processeur] = 0.9f, [SoundId.CarteGraphique] = 1f, [SoundId.Alimentation] = 1f, [SoundId.Klaxon] = 0.6f, [SoundId.Perceuse] = 0.4f, [SoundId.Arc] = 0.3f, [SoundId.Sonnette] = 0.6f, [SoundId.Accident] = 0.9f
            };
            string[] files = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path).ToArray();
            library.Define(((SoundId[])Enum.GetValues(typeof(SoundId))).Select(id => new SoundLibrary.Entry
            {
                id = id,
                volume = volumes.TryGetValue(id, out float volume) ? volume : 0.8f,
                clips = files.Where(path => Path.GetFileNameWithoutExtension(path).Split('_')[0] == id.ToString()).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray()
            }).ToArray());
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
                if (library.Find(id).clips.Length == 0) throw new FileNotFoundException($"Aucun fichier audio pour « {id} ».");
            EditorUtility.SetDirty(library);

            var outdoors = new GameObject("Ambiance_Exterieure");
            AudioSource Source(string clip, bool loop)
            {
                var source = outdoors.AddComponent<AudioSource>();
                source.clip = ArtLibrary.Sound(clip);
                source.loop = loop;
                source.playOnAwake = false;
                return source;
            }
            // Les sources d'abord : le filtre qui étouffe les sons derrière les murs en a besoin.
            AudioSource birds = Source("AmbianceDehors", true), crickets = Source("AmbianceNuit", true), rain = Source("AmbiancePluie", true), wind = Source("AmbianceVent", true), waves = Source("AmbianceVagues", true), gulls = Source("AmbianceMouettes", true), thunder = Source("Tonnerre", false);
            ambience = outdoors.AddComponent<OutdoorAmbience>().Set("birds", birds).Set("crickets", crickets).Set("rain", rain).Set("wind", wind).Set("waves", waves).Set("gulls", gulls).Set("thunder", thunder);

            var sounds = new GameObject("Sons");
            sounds.AddComponent<SoundPlayer>().Set("library", library);
            return sounds.AddComponent<GameSounds>();
        }

        /// <summary>Caméra du menu d'accueil, éteinte pendant la partie.</summary>
        private static TitleCamera BuildTitleCamera()
        {
            var holder = new GameObject("Camera_Accueil");
            var camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 48f;
            camera.farClipPlane = 760f;
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return holder.AddComponent<TitleCamera>();
        }

        private static VolumeProfile BuildVolumeProfile()
        {
            const string path = Root + "/Settings/Rendu/Rendu_Image.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tonemapping = profile.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.62f);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.12f);
            color.contrast.Override(9f);
            color.saturation.Override(5f);
            foreach (VolumeComponent component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>Règle l'import des images de l'interface et réunit les photos et les fonds d'écran.</summary>
        private static InterfaceArt BuildInterfaceArt()
        {
            string[] paths = AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/UI/Images" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path).ToArray();
            foreach (string path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.npotScale == TextureImporterNPOTScale.None) continue;
                bool isPhoto = path.Contains("/Produits/") || path.Contains("/Vetements/") || path.Contains("/Locaux/") || path.Contains("/Cartes/") || path.Contains("/Regions/") || path.Contains("/Fonds/");
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = !path.Contains("/Fonds/"); // les images réduites restent nettes
                importer.maxTextureSize = 4096;
                importer.textureCompression = isPhoto ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            Object[] Load(string folder) => paths.Where(path => path.Contains(folder)).Select(path => (Object)AssetDatabase.LoadAssetAtPath<Texture2D>(path)).ToArray();
            InterfaceArt images = LoadOrCreate<InterfaceArt>("Settings/Jeu/ImagesInterface.asset").Set("products", Load("/Produits/"))
                .Set("wallpapers", new[] { "Crepuscule", "Lagon", "Craie", "Circuit", "Dunes", "Aurore" }.Select(name => Load($"/Fonds/{name}.").Single()).ToArray());
            images.Set("clothing", Load("/Vetements/"));
            images.Set("premises", new[] { "Chambre", "Garage", "Entrepot", "CentreDeDonnees", "PetitChalet", "GrandChalet", "Refuge", "Observatoire", "PetiteVilla", "GrandeVilla", "Marina", "PalaisDuLagon" }.Select(name => Load($"/Locaux/{name}.").Single()).ToArray());
            images.Set("maps", new[] { "Ville", "Montagne", "Iles" }.Select(name => Load($"/Cartes/{name}.").Single()).ToArray());
            images.Set("landscapes", new[] { "Ville", "Montagne", "Iles" }.Select(name => Load($"/Regions/{name}.").Single()).ToArray());
            foreach (Core.ProductDefinition product in Core.ProductCatalog.Everything)
                if (images.Product(product.Id) == null) throw new FileNotFoundException($"Aucune photo pour « {product.Id} ».");
            return images;
        }

        internal static PanelSettings BuildPanelSettings()
        {
            PanelSettings settings = LoadOrCreate<PanelSettings>("UI/ReglagesInterface.asset");
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "/UI/Theme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static T LoadOrCreate<T>(string relativePath) where T : ScriptableObject
        {
            string path = $"{Root}/{relativePath}";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
