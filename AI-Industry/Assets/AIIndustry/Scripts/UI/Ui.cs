using System;
using AIIndustry.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace AIIndustry.UI
{
    /// <summary>Petites briques pour composer un écran. L'apparence est entièrement dans les fichiers USS.</summary>
    internal static class Ui
    {
        public static T With<T>(this T element, string classes) where T : VisualElement
        {
            foreach (string name in classes.Split(' ')) element.AddToClassList(name);
            return element;
        }

        public static T Named<T>(this T element, string name) where T : VisualElement
        {
            element.name = name;
            return element;
        }

        public static VisualElement Box(this VisualElement parent, string classes)
        {
            VisualElement box = new VisualElement().With(classes);
            parent.Add(box);
            return box;
        }

        public static Label Text(this VisualElement parent, string text, string classes)
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore }.With(classes);
            parent.Add(label);
            return label;
        }

        /// <summary>Icône blanche, teintée par sa classe. Le nom est celui du fichier dans Images/Icones.</summary>
        public static VisualElement Icon(this VisualElement parent, string icon, string classes = "ico")
        {
            VisualElement element = new VisualElement { pickingMode = PickingMode.Ignore }.With(classes + " ico--" + icon);
            parent.Add(element);
            return element;
        }

        /// <summary>Bouton sans l'habillage gris de Unity.</summary>
        public static Button Button(this VisualElement parent, string text, string classes, Action action)
        {
            Button button = new Button(action) { text = text }.Bare().With(classes);
            parent.Add(button);
            return button;
        }

        public static Button IconButton(this VisualElement parent, string icon, string text, string classes, Action action)
        {
            Button button = parent.Button("", classes, action);
            button.Icon(icon, "bouton__ico");
            if (!string.IsNullOrEmpty(text)) button.Text(text, "bouton__texte");
            return button;
        }

        public static T Bare<T>(this T button) where T : Button
        {
            button.RemoveFromClassList(UnityEngine.UIElements.Button.ussClassName);
            button.RemoveFromClassList(TextElement.ussClassName);
            return button.With("nu");
        }

        public static ScrollView Scroll(this VisualElement parent, string classes)
        {
            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical) { mouseWheelScrollSize = 45f, horizontalScrollerVisibility = ScrollerVisibility.Hidden }.With(classes);
            parent.Add(scroll);
            return scroll;
        }

        public static VisualElement Photo(this VisualElement parent, InterfaceArt art, ProductDefinition product, string classes)
        {
            VisualElement photo = new VisualElement { pickingMode = PickingMode.Ignore }.With("photo " + classes);
            photo.style.backgroundImage = art.Product(product.Id);
            parent.Add(photo);
            return photo;
        }

        /// <summary>Barre de progression ; renvoie la partie remplie, à régler avec Fill.</summary>
        public static VisualElement Gauge(this VisualElement parent, string classes) => parent.Box("jauge " + classes).Box("jauge__plein");

        public static void Fill(this VisualElement gauge, double ratio) => gauge.style.width = Length.Percent(Mathf.Clamp01((float)ratio) * 100f);

        public static void Show(this VisualElement element, bool visible) => element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public static string Duration(double seconds)
        {
            if (double.IsInfinity(seconds) || double.IsNaN(seconds)) return "en pause";
            var time = TimeSpan.FromSeconds(Math.Ceiling(seconds));
            return time.TotalHours >= 1 ? $"{(int)time.TotalHours} h {time.Minutes:00}" : time.TotalMinutes >= 1 ? $"{time.Minutes} min {time.Seconds:00}" : $"{time.Seconds} s";
        }
    }
}
