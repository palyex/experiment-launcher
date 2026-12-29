using System;
using System.Collections.Generic;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Le bonhomme d'un joueur : sa couleur, ses vêtements et ses articulations. Sert aux amis, au conducteur et au magasin.</summary>
    public sealed class AvatarView : MonoBehaviour
    {
        [SerializeField] private AvatarLibrary library;
        [SerializeField] private Transform skull;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        private readonly List<GameObject> _clothes = new List<GameObject>();
        private Renderer[] _bodyParts;

        public Transform Skull => skull;
        public Transform LeftArm => leftArm;
        public Transform RightArm => rightArm;
        public Transform LeftLeg => leftLeg;
        public Transform RightLeg => rightLeg;

        /// <summary>Nombre de pièces de vêtement portées, pour les tests automatiques.</summary>
        public int ClothesCount => _clothes.Count;

        public void Dress(IReadOnlyPlayerAvatar avatar) => Dress(avatar.Current);

        /// <param name="current">Ce qui est porté à chaque endroit.</param>
        public void Dress(Func<AvatarSlot, AvatarItem> current)
        {
            _bodyParts ??= GetComponentsInChildren<Renderer>(true);
            foreach (GameObject item in _clothes)
            {
                item.SetActive(false); // Destroy n'agit qu'à la fin de l'image
                Destroy(item);
            }
            _clothes.Clear();
            Material skin = library.Find(current(AvatarSlot.Skin).Id).material;
            foreach (Renderer item in _bodyParts) Replace(item, _skinNow != null ? _skinNow : library.Skin, skin);
            _skinNow = skin;
            Wear(current(AvatarSlot.Top), transform, leftArm, rightArm, library.Top, library.Find(current(AvatarSlot.TopColor).Id)?.material);
            AvatarItem bottom = current(AvatarSlot.Bottom);
            Wear(bottom, transform, leftLeg, rightLeg, library.Bottom, library.Find(bottom.Id)?.material);
            AvatarItem hat = current(AvatarSlot.Hat);
            Material dye = library.Find(current(AvatarSlot.HairColor).Id).material;
            Wear(hat, skull);
            Wear(current(AvatarSlot.Hair), skull, null, null, library.Hair, dye, hat.CoversHair);
            Wear(current(AvatarSlot.Face), skull, null, null, library.Hair, dye);
            Wear(current(AvatarSlot.Shoes), transform, leftLeg, rightLeg);
            Wear(current(AvatarSlot.Glasses), skull);
            Wear(current(AvatarSlot.Back), transform);
        }

        private Material _skinNow;

        /// <summary>Longueur d'un bras, de l'épaule au creux de la main.</summary>
        private const float ArmLength = 0.36f;

        /// <summary>Cache la tête et ce qu'elle porte : la caméra est dedans.</summary>
        public void SetHeadVisible(bool visible) => skull.localScale = visible ? Vector3.one : Vector3.zero;

        /// <summary>Tend les bras jusqu'aux prises du volant ou du guidon.</summary>
        public void Reach(Transform left, Transform right)
        {
            Reach(leftArm, left.position);
            Reach(rightArm, right.position);
        }

        private void Reach(Transform arm, Vector3 target)
        {
            Vector3 towards = transform.InverseTransformPoint(target) - arm.localPosition;
            arm.localRotation = Quaternion.FromToRotation(Vector3.down, towards);
            arm.localScale = new Vector3(1f, Mathf.Clamp(towards.magnitude / ArmLength, 0.7f, 1.6f), 1f);
        }

        /// <summary>Assis, les mains sur le guidon.</summary>
        public void Sit()
        {
            skull.localRotation = Quaternion.identity;
            leftArm.localRotation = Quaternion.Euler(-62f, 8f, 0f);
            rightArm.localRotation = Quaternion.Euler(-62f, -8f, 0f);
            leftLeg.localRotation = Quaternion.Euler(-64f, -22f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-64f, 22f, 0f);
        }

        private void Wear(AvatarItem item, Transform holder, Transform left = null, Transform right = null, Material original = null, Material chosen = null, bool isUnderHat = false)
        {
            ProductModel source = library.Find(item.Id)?.model;
            if (source != null) Put(source, holder, left, right, original, chosen, isUnderHat);
        }

        /// <summary>Tenue de travail qui ne se vend pas au magasin, portée par-dessus le reste.</summary>
        public void WearUniform(ProductModel coat, ProductModel hat)
        {
            Put(coat, transform, leftArm, rightArm, null, null, false);
            Put(hat, skull, null, null, null, null, false);
        }

        private void Put(ProductModel source, Transform holder, Transform left, Transform right, Material original, Material chosen, bool isUnderHat)
        {
            ProductModel model = Instantiate(source, holder);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                part.gameObject.layer = gameObject.layer;
                if (chosen != null) Replace(part, original, chosen);
            }
            // Manches et jambes suivent les membres : leur origine est l'épaule ou la hanche.
            foreach (Transform sleeve in new List<Transform>(ChildrenOf(model.transform)))
            {
                if (left == null || !sleeve.name.StartsWith("Rotor_")) continue;
                bool isLeft = Mathf.Sign(sleeve.localPosition.x) == Mathf.Sign(left.localPosition.x);
                sleeve.SetParent(isLeft ? left : right, false);
                sleeve.localPosition = Vector3.zero;
                _clothes.Add(sleeve.gameObject);
            }
            if (isUnderHat)
                foreach (Transform top in ChildrenOf(model.transform)) // le dessus de la coiffure est une pièce à part
                    if (top.name.StartsWith("Rotor_")) top.gameObject.SetActive(false);
            _clothes.Add(model.gameObject);
            Destroy(model); // simple tissu : rien à animer
        }

        private static IEnumerable<Transform> ChildrenOf(Transform parent)
        {
            foreach (Transform child in parent) yield return child;
        }

        private static void Replace(Renderer target, Material from, Material to)
        {
            Material[] materials = target.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                if (materials[i] == from) materials[i] = to;
            target.sharedMaterials = materials;
        }
    }
}
