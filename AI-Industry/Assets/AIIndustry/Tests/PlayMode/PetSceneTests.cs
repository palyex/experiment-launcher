using System.Collections;
using System.Linq;
using AIIndustry.Core;
using AIIndustry.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace AIIndustry.Tests
{
    /// <summary>L'animalerie et l'animal qui suit le joueur, dans la vraie scène.</summary>
    public class PetSceneTests : GameSceneTest
    {
        private PetsView Pets => Object.FindFirstObjectByType<PetsView>();
        private PetView Mine => Pets.Find(Game.Gateway.LocalPlayer);

        [UnityTest]
        public IEnumerator On_adopte_un_animal_et_il_suit_partout_sans_traverser_les_murs()
        {
            Vector3 front = Game.Pets.transform.position;
            yield return StandAndLookAt(front + new Vector3(0f, 0.1f, 1.5f), front + new Vector3(0f, 1.2f, 5f));
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual("Patte Douce", Text("lieu"));
            ScreenInteractable podium = Game.Pets.GetComponentsInChildren<ScreenInteractable>().Single(item => item.DisplayName == "Podium");
            Vector3 target = podium.GetComponent<Collider>().bounds.center;
            yield return StandAndLookAt(new Vector3(target.x, front.y + 0.1f, target.z - 1.7f), target);
            Assert.AreSame(podium, Game.Player.Interactor.Target);
            yield return Tap(Keys.eKey);
            Assert.IsTrue(Has("animalerie", "voile--visible"));
            Assert.AreEqual(PetCatalog.All.Count, Root.Query<Button>(className: "animalerie__carte").ToList().Count);

            Money before = Profile.Wallet.Balance;
            Click(Root.Q<Button>("animal-lapin"));
            yield return Frames(2);
            Assert.IsNull(Profile.Pets.Current, "Regarder n'engage à rien.");
            Click(Root.Q<Button>("animalerie-adopter"));
            yield return Frames(3);
            Assert.AreEqual("lapin", Profile.Pets.Current.Id);
            Assert.AreEqual(before - Money.FromEuros(180), Profile.Wallet.Balance);
            Assert.IsNotNull(Root.Q<Button>("animalerie-emmener"));
            yield return Tap(Keys.escapeKey);
            Assert.IsFalse(Has("animalerie", "voile--visible"));
            yield return Frames(10);

            // Il sort derrière son maître, par la porte.
            Assert.AreEqual("lapin", Mine.PetId);
            Assert.IsTrue(Mine.gameObject.activeSelf);
            var motor = Player.GetComponent<PlayerMotor>();
            Vector3 at = front + new Vector3(0f, 0.1f, 2f);
            motor.Teleport(at, 180f);
            yield return Frames(90);
            foreach (Vector3 stop in new[] { front + new Vector3(0f, 0.1f, -3f), front + new Vector3(9f, 0.1f, -3f) })
                while ((at - stop).sqrMagnitude > 0.001f)
                {
                    motor.Teleport(at = Vector3.MoveTowards(at, stop, 3f / 60f), 180f);
                    yield return null;
                    Vector3 pet = Mine.transform.position - front;
                    Assert.IsFalse(Mathf.Abs(pet.z) < 0.1f && Mathf.Abs(pet.x) > 1.2f, $"Il passe par la porte, pas par la vitrine : {pet}");
                }
            yield return Frames(120);
            Assert.That(Vector3.Distance(Mine.transform.position, Player.position), Is.InRange(0.6f, 1.7f), "Il s'arrête à côté.");

            // Loin d'un coup : il rejoint son maître.
            motor.Teleport(new Vector3(0f, 0.1f, -9f), 0f);
            yield return Frames(3);
            Assert.Less(Vector3.Distance(Mine.transform.position, Player.position), 3f);

            yield return ReopenGame();
            Assert.AreEqual("lapin", Mine.PetId, "Il est encore là en revenant.");
            Game.Gateway.Send(new CallPetCommand(""));
            yield return Frames(3);
            Assert.IsNull(Mine);
        }

        [UnityTest]
        public IEnumerator Chaque_animal_a_son_modele_ses_gestes_et_sa_photo()
        {
            Game.Screens.Open(GameScreen.PetShop);
            yield return Frames(3);
            foreach (PetDefinition pet in PetCatalog.All)
            {
                Button card = Root.Q<Button>("animal-" + pet.Id);
                Assert.IsNotNull(card.Q(className: "habit__photo").resolvedStyle.backgroundImage.texture, $"Photo : {pet.Name}");
                Game.Pets.Show(pet.Id);
                yield return null;
                PetView shown = Game.Pets.GetComponentsInChildren<PetView>().First(item => item.PetId == pet.Id);
                Bounds size = shown.GetComponentsInChildren<Renderer>().Select(part => part.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Assert.That(size.size.y, Is.InRange(0.12f, 1.1f), pet.Name);
                Assert.Less(shown.GetComponentsInChildren<MeshFilter>().Sum(part => Enumerable.Range(0, part.sharedMesh.subMeshCount).Sum(i => (int)part.sharedMesh.GetIndexCount(i)) / 3), 60000, $"Trop lourd : {pet.Name}");
                Assert.IsEmpty(shown.GetComponentsInChildren<Collider>(), "Il ne gêne pas le passage.");
            }
        }

        /// <summary>La garde-robe : chaque article a sa photo, se porte, et un chapeau tient avec une coiffure.</summary>
        [UnityTest]
        public IEnumerator Chaque_tenue_a_sa_photo_et_se_porte()
        {
            Game.Screens.Open(GameScreen.Wardrobe);
            yield return Frames(2);
            foreach (IGrouping<AvatarSlot, AvatarItem> rack in AvatarCatalog.All.GroupBy(item => item.Slot))
            {
                Button tab = Root.Q<Button>("rayon-" + rack.Key);
                if (tab == null) continue; // les teintes n'ont pas leur propre rayon
                Assert.IsNotNull(tab.Q(className: "bouton__ico").resolvedStyle.backgroundImage.texture, $"Icône : {rack.Key}");
                Click(tab);
                yield return Frames(2);
                foreach (AvatarItem item in rack.Skip(1))
                {
                    Button card = Root.Q<Button>("tenue-" + item.Id);
                    Assert.IsNotNull(card, item.Name);
                    if (rack.Key == AvatarSlot.Skin) continue;
                    Assert.IsNotNull(card.Q(className: "habit__photo").resolvedStyle.backgroundImage.texture, $"Photo : {item.Name}");
                    Game.Shop.Try(slot => slot == item.Slot ? item : AvatarCatalog.Default(slot));
                    Assert.Greater(Game.Shop.Mannequin.ClothesCount, 0, $"Modèle : {item.Name}");
                }
            }

            string hat = "tete-aucun";
            Game.Shop.Try(slot => slot == AvatarSlot.Hair ? AvatarCatalog.Find("cheveux-pics") : slot == AvatarSlot.Hat ? AvatarCatalog.Find(hat) : AvatarCatalog.Default(slot));
            yield return null;
            int bare = Game.Shop.Mannequin.Skull.GetComponentsInChildren<MeshRenderer>().Length;
            hat = "tete-bonnet";
            Game.Shop.Try(slot => slot == AvatarSlot.Hair ? AvatarCatalog.Find("cheveux-pics") : slot == AvatarSlot.Hat ? AvatarCatalog.Find(hat) : AvatarCatalog.Default(slot));
            yield return null;
            Assert.AreEqual(bare, Game.Shop.Mannequin.Skull.GetComponentsInChildren<MeshRenderer>().Length, "Le bonnet remplace le dessus de la coiffure.");
        }
    }
}
