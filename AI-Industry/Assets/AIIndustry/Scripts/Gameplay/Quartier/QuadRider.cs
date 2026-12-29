using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Habitant ou coursier assis sur son quad, les mains sur le guidon. Il s'habille tout seul.</summary>
    public sealed class QuadRider : MonoBehaviour
    {
        [SerializeField] private AvatarView avatar;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [Tooltip("Choisit sa tenue.")]
        [SerializeField] private int seed = 1;

        private void Start()
        {
            var random = new System.Random(seed);
            var clothes = new Dictionary<AvatarSlot, AvatarItem>();
            foreach (AvatarSlot slot in Enum.GetValues(typeof(AvatarSlot)))
            {
                AvatarItem[] items = AvatarCatalog.All.Where(item => item.Slot == slot).ToArray();
                bool isDressed = slot == AvatarSlot.Top || slot == AvatarSlot.Bottom || slot == AvatarSlot.Shoes || slot == AvatarSlot.Hair;
                clothes[slot] = items[random.Next(isDressed && items.Length > 1 ? 1 : 0, items.Length)];
            }
            avatar.Dress(slot => clothes[slot]);
            avatar.Sit();
            avatar.Reach(leftHand, rightHand);
        }
    }
}
