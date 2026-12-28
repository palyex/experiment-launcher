using UnityEngine;

namespace AIIndustry.Gameplay
{
    /// <summary>Photo floue de ce que voit le joueur, à mettre derrière un menu. Prise une fois : elle ne coûte rien ensuite.</summary>
    public static class BlurredView
    {
        private const int Width = 512, Steps = 3;

        /// <summary>L'appelant détruit l'image quand le menu se ferme. Null si aucune caméra ne filme.</summary>
        public static RenderTexture Take()
        {
            Camera camera = null;
            foreach (Camera item in Camera.allCameras)
                if (item.targetTexture == null && (camera == null || item.depth > camera.depth)) camera = item;
            if (camera == null) return null;

            int height = Mathf.Max(1, Width * Screen.height / Mathf.Max(1, Screen.width));
            var view = RenderTexture.GetTemporary(Width, height, 24, RenderTextureFormat.Default);
            view.filterMode = FilterMode.Bilinear;
            camera.targetTexture = view;
            camera.Render();
            camera.targetTexture = null;

            // Réduire puis agrandir par moitiés donne un flou doux, sans programme de rendu à part.
            RenderTexture current = view;
            for (int step = 1; step <= Steps * 2 - 1; step++)
            {
                int divisor = 1 << (step <= Steps ? step : Steps * 2 - step);
                RenderTexture next = RenderTexture.GetTemporary(Width / divisor, height / divisor, 0, RenderTextureFormat.Default);
                next.filterMode = FilterMode.Bilinear;
                Graphics.Blit(current, next);
                RenderTexture.ReleaseTemporary(current);
                current = next;
            }
            var image = new RenderTexture(Width, height, 0, RenderTextureFormat.Default) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Vue floue" };
            Graphics.Blit(current, image);
            RenderTexture.ReleaseTemporary(current);
            return image;
        }
    }
}
