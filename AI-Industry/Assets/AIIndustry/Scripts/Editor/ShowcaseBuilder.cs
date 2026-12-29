using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using UnityEditor;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>
    /// Prépare les vitrines du menuisier. Il cherche lui-même les morceaux de mur libres d'un logement, à hauteur du joueur :
    /// rien devant, pas de fenêtre derrière, et un sol où se tenir pour admirer ses PC.
    /// </summary>
    internal sealed class ShowcaseBuilder : SceneBuilder
    {
        /// <summary>Hauteur de la tablette au-dessus du sol : un PC posé par terre tient encore dessous.</summary>
        private const float Shelf = 1.02f;
        private const float Tall = 0.66f, Depth = (float)ShowcaseCatalog.ShelfDepth, Below = 0.24f, Above = 0.07f, Side = 0.035f, Skin = 0.03f, Passage = 1f, Step = 0.05f, Apart = 0.35f;

        private readonly ProductBuilder _products;
        private readonly AvatarView _avatar;
        private readonly Material[] _woods, _felts, _glows;
        private readonly Material _mirror;

        public ShowcaseBuilder(ArtLibrary art, ProductBuilder products, AvatarView avatar) : base(art)
        {
            _products = products;
            _avatar = avatar;
            Material Wood(string name, Color32 color, float shine) => art.Lit("Vitrine_" + name, color, shine, texture: "Bois", tiling: 0.16f);
            // Dans l'ordre de ShowcaseFinish : noyer, chêne, noir, blanc, bleu nuit, laiton
            _woods = new[]
            {
                Wood("Noyer", new Color32(142, 98, 70, 255), 0.5f), Wood("Chene", new Color32(222, 188, 144, 255), 0.42f),
                art.Lit("Vitrine_Noir", new Color32(24, 25, 29, 255), 0.62f), art.Lit("Vitrine_Blanc", new Color32(236, 235, 231, 255), 0.6f),
                art.Lit("Vitrine_Bleu", new Color32(28, 46, 84, 255), 0.62f), art.Lit("Vitrine_Dore", new Color32(196, 156, 92, 255), 0.7f, 0.9f)
            };
            Material Felt(string name, Color32 color) => art.Lit("Vitrine_Feutre_" + name, color, 0.05f, texture: "Tissu", normalMap: "Tissu_Normales", normalScale: 0.6f, tiling: 0.4f);
            _felts = new[]
            {
                Felt("Brun", new Color32(78, 58, 46, 255)), Felt("Sauge", new Color32(112, 130, 108, 255)), Felt("Anthracite", new Color32(52, 55, 62, 255)),
                Felt("Gris", new Color32(170, 174, 180, 255)), Felt("Nuit", new Color32(30, 40, 66, 255)), Felt("Bordeaux", new Color32(104, 34, 42, 255))
            };
            _glows = ShowcaseCatalog.Lights.Select(light => light == ShowcaseLight.Off ? art.Lit("Vitrine_Lumiere_Eteinte", new Color32(206, 208, 212, 255), 0.5f)
                : light == ShowcaseLight.Rainbow ? Glow : art.Emissive("Vitrine_Lumiere_" + light, ShowcaseView.ColorOf(light), 2f)).ToArray();
            _mirror = art.Lit("Vitrine_Miroir", new Color32(214, 220, 226, 255), 0.97f, 1f);
        }

        private Material Glow => _products.Material("Vitrine_Lumiere");

        /// <param name="limits">Nombre de vitrines à prévoir sur chaque niveau, du plus agréable au moins agréable.</param>
        public void Build(GameObject interior, BuildingPlan plan, params (float Floor, int Count)[] limits)
        {
            Physics.SyncTransforms();
            GameObject root = Group(interior, "Vitrines");
            Triangle[] solid = Triangles(interior);
            int number = 1;
            foreach ((float floor, int count) in limits)
            {
                List<Place> found = Search(interior.transform, plan, solid, floor, count);
                if (found.Count < count) Debug.LogWarning($"[VITRINES] {plan.Name}, sol à {floor:0.0} m : {found.Count} place(s) sur {count}.");
                foreach (Place place in found)
                {
                    Debug.Log($"[VITRINES] {plan.Name} : {place.Slots} PC en {place.Position}, mur {place.Yaw:0}°.");
                    BuildSpot(Group(root, "Vitrine_" + number, place.Position, place.Yaw), "vitrine-" + number, place.Slots);
                    number++;
                }
            }
        }

        // ---------- Recherche d'un mur libre ----------

        private readonly struct Place
        {
            public Place(Vector3 position, float yaw, int slots)
            {
                Position = position;
                Yaw = yaw;
                Slots = slots;
            }

            public Vector3 Position { get; }
            public float Yaw { get; }
            public int Slots { get; }
        }

        private readonly struct Triangle
        {
            public Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                Min = Vector3.Min(a, Vector3.Min(b, c));
                Max = Vector3.Max(a, Vector3.Max(b, c));
            }

            public Vector3 Min { get; }
            public Vector3 Max { get; }
        }

        private static float Width(int slots) => slots * (float)ShowcaseCatalog.SlotWidth + Side * 2f;

        private static List<Place> Search(Transform interior, BuildingPlan plan, Triangle[] solid, float floor, int count)
        {
            var found = new List<Place>();
            // Un mur après l'autre, le meilleur d'abord ; puis on recommence tant qu'il manque des vitrines.
            var walls = new List<(float Yaw, float Half, float Reach, List<(float From, float To)> Taken, List<(float From, float To)> Blocked, List<(float From, float To, float Depth)> Relief)>();
            foreach (float yaw in new[] { -90f, 0f, 90f, 180f })
            {
                bool alongX = yaw == 0f || yaw == 180f;
                float reach = alongX ? plan.HalfZ : plan.HalfX, half = alongX ? plan.HalfX : plan.HalfZ;
                Quaternion toWall = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)); // vers le repère du mur : Z s'éloigne vers lui, X le longe
                var taken = new List<(float, float)>();
                var blocked = new List<(float, float)>();
                var relief = new List<(float, float, float)>(); // nervures de tôle, plinthes : la vitrine se pose devant, pas au travers
                foreach (Triangle item in solid)
                {
                    Vector3 a = toWall * item.Min, b = toWall * item.Max, min = Vector3.Min(a, b), max = Vector3.Max(a, b);
                    float near = reach - max.z, far = reach - min.z, low = min.y - floor, high = max.y - floor;
                    bool Hits(float from, float to, float bottom, float top) => far > from && near < to && high > bottom && low < top;
                    if (Hits(Skin, Depth + 0.03f, Shelf - Below, Shelf + Tall + Above) || Hits(Depth, Passage, Shelf, Shelf + Tall)) taken.Add((min.x, max.x));
                    if (Hits(0.62f, 1.05f, 0.12f, 1.6f)) blocked.Add((min.x, max.x));
                    if (far > 0.001f && far <= Skin && high > Shelf - Below && low < Shelf + Tall + Above) relief.Add((min.x, max.x, far));
                }
                if (alongX)
                    foreach (Opening opening in (yaw == 0f ? (IEnumerable<Opening>)plan.Back : plan.Front).Where(item => item.Top > floor + Shelf - Below && item.Bottom < floor + Shelf + Tall + Above))
                    {
                        float center = yaw == 0f ? opening.Center : -opening.Center;
                        taken.Add((center - opening.Width / 2f - 0.05f, center + opening.Width / 2f + 0.05f));
                    }
                walls.Add((yaw, half, reach, taken, blocked, relief));
            }
            foreach (int slots in new[] { 2, 1 })
                for (bool again = true; again && found.Count < count;)
                {
                    again = false;
                    foreach (var wall in walls)
                    {
                        if (found.Count >= count) break;
                        float half = Width(slots) / 2f + 0.03f, best = float.NaN;
                        for (float x = -wall.Half + half + 0.02f; x <= wall.Half - half - 0.02f; x += Step)
                        {
                            float from = x - half, to = x + half;
                            if (wall.Taken.Any(item => item.To > from && item.From < to)) continue;
                            // Il faut de quoi se tenir devant, au milieu ou un peu sur le côté.
                            if (!new[] { 0f, -0.3f, 0.3f }.Any(shift => IsStanding(interior, wall.Yaw, x + shift, wall.Reach, floor) && !wall.Blocked.Any(item => item.To > x + shift - 0.24f && item.From < x + shift + 0.24f))) continue;
                            if (float.IsNaN(best) || Mathf.Abs(x) < Mathf.Abs(best)) best = x; // le plus au milieu du mur
                        }
                        if (float.IsNaN(best)) continue;
                        wall.Taken.Add((best - half - Apart, best + half + Apart));
                        float behind = wall.Relief.Where(item => item.To > best - half && item.From < best + half).Select(item => item.Depth + 0.002f).DefaultIfEmpty(0f).Max();
                        found.Add(new Place(Quaternion.Euler(0f, wall.Yaw, 0f) * new Vector3(best, 0f, wall.Reach - behind) + Vector3.up * (floor + Shelf), wall.Yaw, slots));
                        again = true;
                    }
                }
            return found;
        }

        /// <summary>Vrai s'il y a bien un sol de ce niveau devant ce point du mur.</summary>
        private static bool IsStanding(Transform interior, float yaw, float x, float reach, float floor)
        {
            Vector3 eye = interior.TransformPoint(Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, reach - 0.85f) + Vector3.up * (floor + 0.5f));
            // Tous les logements sont construits au même endroit : on ne regarde que celui-ci.
            float ground = Physics.RaycastAll(eye, Vector3.down, 0.7f).Where(hit => hit.transform.IsChildOf(interior)).Select(hit => hit.distance).DefaultIfEmpty(0f).Min();
            return Mathf.Abs(ground - 0.5f) < 0.06f;
        }

        /// <summary>Tout ce que l'on voit dans le logement, triangle par triangle, dans son repère.</summary>
        private static Triangle[] Triangles(GameObject interior)
        {
            var result = new List<Triangle>();
            // La gaine de l'ascenseur est presque vide, mais la cabine y passe : elle compte pour un bloc plein.
            foreach (ElevatorView elevator in interior.GetComponentsInChildren<ElevatorView>())
            {
                Bounds shaft = elevator.GetComponentsInChildren<MeshFilter>().Where(filter => filter.sharedMesh != null).Select(filter => filter.GetComponent<Renderer>().bounds).Aggregate((all, next) =>
                {
                    all.Encapsulate(next);
                    return all;
                });
                Vector3 from = interior.transform.InverseTransformPoint(shaft.min), to = interior.transform.InverseTransformPoint(shaft.max);
                result.Add(new Triangle(from, to, to));
            }
            foreach (MeshFilter filter in interior.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                Matrix4x4 matrix = interior.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                Vector3[] points = filter.sharedMesh.vertices.Select(point => matrix.MultiplyPoint3x4(point)).ToArray();
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                {
                    int[] corners = filter.sharedMesh.GetTriangles(sub);
                    for (int i = 0; i + 2 < corners.Length; i += 3) result.Add(new Triangle(points[corners[i]], points[corners[i + 1]], points[corners[i + 2]]));
                }
            }
            return result.ToArray();
        }

        // ---------- Construction ----------

        private void BuildSpot(GameObject spot, string id, int slots)
        {
            float width = slots * (float)ShowcaseCatalog.SlotWidth;
            GameObject body = Group(spot, "Caisson");
            Model("vitrine-" + slots, body);
            Collider(body, new Vector3(width + Side * 2f, 0.03f, Depth), new Vector3(0f, -0.015f, -Depth / 2f));
            Collider(body, new Vector3(width + Side * 2f, 0.05f, Depth), new Vector3(0f, Tall + 0.025f, -Depth / 2f));
            Collider(body, new Vector3(width, Tall, 0.02f), new Vector3(0f, Tall / 2f, -0.01f));
            foreach (float side in new[] { -1f, 1f }) Collider(body, new Vector3(0.03f, Tall, Depth), new Vector3(side * (width / 2f + 0.015f), Tall / 2f, -Depth / 2f));

            // Dans l'ordre de ShowcaseBack
            GameObject[] backs = new[] { "lattes", "feutre", "miroir", "alveoles" }.Select(name =>
            {
                GameObject back = Group(spot, "Fond_" + name);
                Model($"vitrine-fond-{name}-{slots}", back);
                back.SetActive(false);
                return back;
            }).ToArray();

            ShowcaseView view = spot.AddComponent<ShowcaseView>();
            var doors = new List<Object>();
            var places = new List<Object>();
            var lamps = new List<Object>();
            for (int i = 0; i < slots; i++)
            {
                float x = (i - (slots - 1) / 2f) * (float)ShowcaseCatalog.SlotWidth;
                bool isRight = slots > 1 && i == slots - 1; // les gonds sont toujours du côté extérieur
                float hinge = x + (isRight ? 0.5f : -0.5f) * ((float)ShowcaseCatalog.SlotWidth - 0.006f), middle = isRight ? -0.327f : 0.327f;
                GameObject door = Group(spot, "Porte_" + (i + 1), new Vector3(hinge, 0f, -Depth));
                Model(isRight ? "vitrine-porte-droite" : "vitrine-porte-gauche", door);
                Collider(door, new Vector3(0.65f, Tall, 0.03f), new Vector3(middle, Tall / 2f, -0.012f));
                doors.Add(door.AddComponent<ShowcaseDoor>().Set("showcase", view).Set("slot", i).Set("angle", isRight ? -105f : 105f));

                GameObject place = Group(spot, "Place_" + (i + 1), new Vector3(x, 0f, 0f));
                Collider(place, new Vector3(0.6f, Tall - 0.06f, Depth - 0.1f), new Vector3(0f, Tall / 2f, -Depth / 2f));
                places.Add(place.AddComponent<ShowcaseSlot>().Set("showcase", view).Set("slot", i));
                Light lamp = PointLight(spot, "Lumiere_" + (i + 1), new Vector3(x, Tall - 0.08f, -Depth + 0.06f), ShowcaseView.ColorOf(ShowcaseLight.Warm), 0.8f, 1.7f, false);
                lamp.enabled = false;
                lamps.Add(lamp);
                door.SetActive(false);
                place.SetActive(false);
            }
            body.SetActive(false);

            GameObject man = Group(spot, "Menuisier", new Vector3(0f, -Shelf, -0.86f));
            var look = (AvatarView)PrefabUtility.InstantiatePrefab(_avatar, man.transform);
            CapsuleCollider shape = man.AddComponent<CapsuleCollider>();
            shape.radius = 0.27f;
            shape.height = 1.62f;
            shape.center = new Vector3(0f, 0.82f, 0f);
            GameObject hammer = Group(look.RightArm.gameObject, "Marteau", new Vector3(0f, -0.5f, 0.03f));
            Box(hammer, "Manche_Menuisier", new Vector3(0.022f, 0.022f, 0.26f), new Vector3(0f, 0f, 0.08f), _wood, 0.004f);
            Box(hammer, "Tete_Menuisier", new Vector3(0.034f, 0.11f, 0.034f), new Vector3(0f, 0f, 0.2f), _metal, 0.004f);
            var tool = man.AddComponent<AudioSource>();
            tool.clip = ArtLibrary.Sound("Panneau");
            tool.playOnAwake = false;
            tool.spatialBlend = 1f;
            tool.volume = 0.35f;
            tool.rolloffMode = AudioRolloffMode.Linear;
            tool.minDistance = 1f;
            tool.maxDistance = 12f;
            CarpenterView carpenter = man.AddComponent<CarpenterView>().Set("avatar", look).Set("tool", tool);
            man.SetActive(false);

            view.Set("spotId", id).Set("slots", slots).Set("body", body).Set("backs", backs).Set("doors", doors.ToArray()).Set("places", places.ToArray()).Set("lamps", lamps.ToArray()).Set("carpenter", carpenter)
                .Set("wood", _products.Material("Vitrine_Bois")).Set("glow", Glow).Set("backing", _products.Material("Vitrine_Fond")).Set("woods", _woods).Set("glows", _glows).Set("felts", _felts).Set("mirror", _mirror);
        }

        private void Model(string id, GameObject parent) => _products.Place(id, parent);
    }
}
