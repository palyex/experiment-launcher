using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Statue dorée du joueur, devant chez lui. Elle porte les mêmes vêtements que lui.</summary>
    public sealed class StatueView : MonoBehaviour
    {
        [SerializeField] private AvatarView avatar;
        [SerializeField] private Material gold;
        [SerializeField] private GameObject content;

        private SpaceContext _context;

        public bool IsShown => content.activeSelf;

        public void Bind(SpaceContext context)
        {
            _context = context;
            context.Gateway.BonusReceived += OnReceived;
            context.Gateway.LookChanged += OnLook;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_context == null) return;
            _context.Gateway.BonusReceived -= OnReceived;
            _context.Gateway.LookChanged -= OnLook;
        }

        private void OnReceived(BonusReceived received)
        {
            if (received.Owner == _context.Owner && received.Gift.Kind == BonusKind.Statue) Refresh();
        }

        private void OnLook(LookChanged change)
        {
            if (change.Owner == _context.Owner && change.Part == LookPart.Avatar) Refresh();
        }

        private void Refresh()
        {
            content.SetActive(_context.Profile.Bonus.HasStatue);
            if (!IsShown) return;
            avatar.Dress(_context.Profile.Avatar);
            avatar.LeftArm.localRotation = Quaternion.Euler(0f, 0f, 12f);
            avatar.RightArm.localRotation = Quaternion.Euler(-150f, 0f, 14f); // le bras levé
            foreach (Renderer part in avatar.GetComponentsInChildren<Renderer>())
            {
                var materials = new Material[part.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = gold;
                part.sharedMaterials = materials;
            }
        }
    }
}
