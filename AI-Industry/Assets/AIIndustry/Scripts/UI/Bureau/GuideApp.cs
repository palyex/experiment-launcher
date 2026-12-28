using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Guide : les premiers pas, cochés au fur et à mesure.</summary>
    internal sealed class GuideApp : DesktopApp
    {
        private VisualElement _list;

        public override string Id => "guide";
        public override string Title => "Premiers pas";
        public override bool IsOnTablet => true;
        public override Vector2 Size => new Vector2(720f, 740f);

        protected override void Build(VisualElement body)
        {
            body.AddToClassList("guide");
            body.Text("Votre parcours", "titre-app");
            _list = body.Scroll("guide__liste");
        }

        public override void Refresh()
        {
            _list.Clear();
            bool currentFound = false;
            IReadOnlyList<Objective> objectives = Objectives.For(Profile);
            foreach (Objective objective in objectives)
            {
                bool isCurrent = !objective.IsDone && !currentFound;
                currentFound |= isCurrent;
                VisualElement row = _list.Box("etape");
                row.EnableInClassList("etape--faite", objective.IsDone);
                row.EnableInClassList("etape--actuelle", isCurrent);
                VisualElement mark = row.Box("etape__marque");
                if (objective.IsDone) mark.Icon("check", "etape__ico");
                VisualElement texts = row.Box("etape__textes");
                texts.Text(objective.Title, "etape__titre");
                if (!objective.IsDone) texts.Text(objective.Detail, "etape__detail");
            }
        }
    }
}
