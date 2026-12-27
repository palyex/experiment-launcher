using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Ligne d'une liste de matériel : nom et caractéristiques à gauche, prix et boutons à droite.</summary>
    internal static class ItemRow
    {
        public static VisualElement Create(string name, string specs, out VisualElement text, out VisualElement actions)
        {
            var row = new VisualElement();
            row.AddToClassList("article");
            text = new VisualElement();
            text.AddToClassList("article__texte");
            var title = new Label(name);
            title.AddToClassList("article__nom");
            var details = new Label(specs);
            details.AddToClassList("article__fiche");
            text.Add(title);
            text.Add(details);
            actions = new VisualElement();
            actions.AddToClassList("article__actions");
            row.Add(text);
            row.Add(actions);
            return row;
        }
    }
}
