using System;
using System.Collections.Generic;
using System.Linq;
using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Le menuisier, au travail devant la vitrine qu'il pose.</summary>
    public sealed class CarpenterView : Interactable
    {
        private const float BlowSeconds = 0.62f;
        private static readonly string[] Outfit = { "tete-bonnet", "yeux-rondes", "haut-pull", "bas-jean", "pieds-bottes" };

        [SerializeField] private AvatarView avatar;
        [SerializeField] private AudioSource tool;

        private NotificationChannel _notifications;
        private bool _isDressed;
        private float _blow;

        public override string DisplayName => "Émile, menuisier";
        public override string ActionText => "Parler";

        public void Initialize(NotificationChannel notifications) => _notifications = notifications;
        public override void Interact(IGameGateway gateway) => _notifications.Post("Émile : « Encore un instant, je la mets bien de niveau. Vos PC vont être beaux là-dedans. »");

        public void Show(bool visible)
        {
            if (gameObject.activeSelf == visible) return;
            gameObject.SetActive(visible);
            if (visible && !_isDressed) Dress();
        }

        private void Dress()
        {
            _isDressed = true;
            var clothes = new Dictionary<AvatarSlot, AvatarItem>();
            foreach (AvatarSlot slot in Enum.GetValues(typeof(AvatarSlot))) clothes[slot] = AvatarCatalog.All.First(item => item.Slot == slot);
            foreach (string id in Outfit)
                if (AvatarCatalog.All.FirstOrDefault(item => item.Id == id) is AvatarItem piece) clothes[piece.Slot] = piece;
            avatar.Dress(slot => clothes[slot]);
            SetHighlightRenderers(avatar.GetComponentsInChildren<Renderer>().Where(item => item.gameObject.activeInHierarchy).ToArray());
        }

        private void Update()
        {
            float before = _blow;
            _blow = Mathf.Repeat(_blow + Time.deltaTime / BlowSeconds, 1f);
            if (_blow < before && tool != null) tool.PlayOneShot(tool.clip);
            float swing = Mathf.Pow(Mathf.Abs(Mathf.Cos(_blow * Mathf.PI)), 0.6f); // lève lentement, frappe vite
            avatar.RightArm.localRotation = Quaternion.Euler(-138f + 46f * swing, 0f, 6f);
            avatar.LeftArm.localRotation = Quaternion.Euler(-96f, 10f, 0f);
            avatar.Skull.localRotation = Quaternion.Euler(-7f + 4f * swing, 0f, 0f);
        }
    }
}
