using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace AIIndustry.Gameplay
{
    /// <summary>Transforme une copie d'un objet en aperçu transparent : il montre un emplacement sans exister dans la pièce.</summary>
    public static class Hologram
    {
        public static void Paint(GameObject target, Material material)
        {
            foreach (Collider item in target.GetComponentsInChildren<Collider>(true)) item.enabled = false;
            foreach (Renderer item in target.GetComponentsInChildren<Renderer>(true))
            {
                item.SetPropertyBlock(null);
                item.sharedMaterials = Enumerable.Repeat(material, item.sharedMaterials.Length).ToArray();
                item.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
