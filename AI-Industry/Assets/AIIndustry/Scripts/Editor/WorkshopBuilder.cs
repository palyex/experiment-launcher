using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Atelier du premier étage de l'observatoire : trois établis sous les fenêtres, l'étagère des PC prêts, et le chemin des livreurs vers l'ascenseur.</summary>
    internal sealed class WorkshopBuilder : SceneBuilder
    {
        private const float BenchTop = 0.905f, ShelfTop = 1.216f;

        private readonly ProductBuilder _products;
        private readonly ProductModelLibrary _models;
        private readonly AvatarView _avatar;

        public WorkshopBuilder(ArtLibrary art, ProductBuilder products, ProductModelLibrary models, AvatarView avatar) : base(art)
        {
            _products = products;
            _models = models;
            _avatar = avatar;
        }

        /// <param name="lift">Milieu de la cabine à cet étage.</param>
        public void Build(GameObject parent, float floor, float west, float east, float halfZ, float edge, Vector3 lift)
        {
            GameObject shop = Group(parent, "Atelier", new Vector3(0f, floor, 0f));
            float south = -halfZ, width = east - west;
            var benches = new Object[StaffCatalog.MaxBuilders];
            var builders = new Object[benches.Length];
            for (int i = 0; i < benches.Length; i++)
            {
                float x = west + 0.86f + i * (width - 1.72f) / (benches.Length - 1);
                Furniture("deco-etabli-pro", shop, new Vector3(x, 0f, south + 0.42f), 180f, new Vector3(1.4f, 0.9f, 0.8f));
                benches[i] = Group(shop, "Poste_" + (i + 1), new Vector3(x + 0.05f, BenchTop, south + 0.32f), 180f).transform;
                builders[i] = Group(shop, "Monteur_" + (i + 1), new Vector3(x, 0f, south + 1.12f), 180f).transform;
                PointLight(shop, "Lampe_" + (i + 1), new Vector3(x, 1.75f, south + 0.6f), new Color(1f, 0.95f, 0.86f), 0.9f, 2.6f, false);
            }

            float rackZ = edge - 1.2f;
            Furniture("deco-etagere-atelier", shop, new Vector3(east - 0.28f, 0f, rackZ), 90f, new Vector3(1.62f, 1.96f, 0.54f));
            // Quatre places : deux sur chaque tablette libre
            Object[] shelf = new[] { (0.36f, ShelfTop), (-0.36f, ShelfTop), (0.36f, 0.596f), (-0.36f, 0.596f) }
                .Select((place, i) => (Object)Group(shop, "Place_Etagere_" + (i + 1), new Vector3(east - 0.28f, place.Item2, rackZ + place.Item1), 90f).transform).ToArray();
            Transform pickUp = Group(shop, "Prise_Etagere", new Vector3(east - 0.98f, 0f, rackZ), 90f).transform;
            var couriers = new Object[StaffCatalog.MaxCouriers];
            for (int i = 0; i < couriers.Length; i++) couriers[i] = Group(shop, "Livreur_" + (i + 1), new Vector3(west + 0.75f + i * 0.85f, 0f, edge - 0.62f), 155f).transform;

            float door = lift.x - ElevatorBuilder.Half - 0.45f;
            Object[] exit = { Group(shop, "Sortie_1", new Vector3(door, 0f, edge - 0.35f)).transform, Group(shop, "Sortie_2", new Vector3(door, 0f, lift.z), 90f).transform };
            Transform cabin = Group(shop, "Sortie_Cabine", new Vector3(lift.x, 0f, lift.z), -90f).transform;

            Material board = _art.Lit("Atelier_Marquage", new Color32(244, 194, 48, 255), 0.35f);
            var lines = new[]
            {
                new MeshFactory.Block(new Vector3(width - 0.5f, 0.003f, 0.05f), new Vector3((west + east) / 2f, 0.002f, south + 1.5f)),
                new MeshFactory.Block(new Vector3(0.05f, 0.003f, 1.7f), new Vector3(east - 1.35f, 0.002f, rackZ))
            };
            Part(shop, "Marquage", MeshFactory.Blocks("Atelier_Lignes", 0f, lines), Vector3.zero, board);

            shop.AddComponent<WorkshopView>().Set("employee", BuildEmployee()).Set("models", _models).Set("benches", benches).Set("builderSpots", builders).Set("courierSpots", couriers)
                .Set("shelf", shelf).Set("pickUp", pickUp).Set("exit", exit).Set("cabin", cabin);
        }

        private EmployeeView BuildEmployee()
        {
            var person = new GameObject("Employe");
            var look = (AvatarView)PrefabUtility.InstantiatePrefab(_avatar, person.transform);
            CapsuleCollider body = person.AddComponent<CapsuleCollider>();
            body.radius = 0.27f;
            body.height = 1.62f;
            body.center = new Vector3(0f, 0.82f, 0f);
            Transform hands = Group(person, "Mains", new Vector3(0f, 0.98f, 0.42f)).transform;
            person.AddComponent<EmployeeView>().Set("displayName", "Employé").Set("avatar", look).Set("hands", hands);
            EmployeeView prefab = PrefabUtility.SaveAsPrefabAsset(person, ArtLibrary.Root + "/Prefabs/Employe.prefab").GetComponent<EmployeeView>();
            Object.DestroyImmediate(person);
            return prefab;
        }

        private void Furniture(string id, GameObject parent, Vector3 position, float yaw, Vector3 size)
        {
            GameObject item = _products.Place(id, parent).gameObject;
            item.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Collider(item, size, new Vector3(0f, size.y / 2f, 0f));
        }
    }
}
