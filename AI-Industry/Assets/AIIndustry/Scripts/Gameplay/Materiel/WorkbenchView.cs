using AIIndustry.Core;
using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Plateau de l'établi. Les mains vides, il branche le prochain câble ou essaie la machine.</summary>
    public sealed class WorkbenchView : WorkbenchInteractable
    {
        [Header("Câbles, dans l'ordre : carte mère, processeur, carte graphique")]
        [SerializeField] private GameObject[] cables = System.Array.Empty<GameObject>();

        [Header("Écran de contrôle")]
        [SerializeField] private Renderer screen;
        [SerializeField] private Material screenOn;
        [SerializeField] private Material screenOff;
        [SerializeField] private Light screenGlow;
        [SerializeField] private LoopFader fan;

        protected override string EmptyHandsAction => "Examiner";

        public override void Refresh()
        {
            for (int i = 0; i < cables.Length; i++) cables[i].SetActive(Computer.IsConnected((CableKind)i));
            screen.sharedMaterial = Computer.IsRunning ? screenOn : screenOff;
            screenGlow.enabled = Computer.IsRunning;
            fan.SetActive(Computer.IsRunning);
        }

        // Démarrer une machine incomplète est refusé avec la raison : c'est justement le diagnostic voulu.
        protected override void InteractEmptyHands(IGameGateway gateway)
        {
            if (Computer.IsRunning) Context.Notifications.Post("La machine fonctionne.");
            else if (Computer.FindFaults().Count == 0) Context.Notifications.Post("Tout est prêt. Appuyez sur le bouton du boîtier.");
            else gateway.Send(new ToggleComputerCommand());
        }
    }
}
