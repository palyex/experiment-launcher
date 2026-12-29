using System;
using UnityEditor;
using Object = UnityEngine.Object;

namespace AIIndustry.Editor
{
    /// <summary>Remplit les champs de l'Inspector depuis un script, avec une erreur claire si un champ a été renommé.</summary>
    internal static class Wiring
    {
        public static T Set<T>(this T target, string field, object value) where T : Object
        {
            if (value == null || value is Object asset && asset == null)
                throw new ArgumentNullException(field, $"{typeof(T).Name} : la référence « {field} » est vide.");
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field)
                ?? throw new ArgumentException($"{typeof(T).Name} n'a pas de champ « {field} ».");
            switch (value)
            {
                case bool flag: property.boolValue = flag; break;
                case float real: property.floatValue = real; break;
                case int number: property.intValue = number; break;
                case Enum choice: property.intValue = Convert.ToInt32(choice); break;
                case string text: property.stringValue = text; break;
                case UnityEngine.Vector2 pair: property.vector2Value = pair; break;
                case UnityEngine.Vector3 vector: property.vector3Value = vector; break;
                case Object[] items:
                    property.arraySize = items.Length;
                    for (int i = 0; i < items.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                    break;
                case UnityEngine.Vector2[] points:
                    property.arraySize = points.Length;
                    for (int i = 0; i < points.Length; i++) property.GetArrayElementAtIndex(i).vector2Value = points[i];
                    break;
                case UnityEngine.Vector3[] places:
                    property.arraySize = places.Length;
                    for (int i = 0; i < places.Length; i++) property.GetArrayElementAtIndex(i).vector3Value = places[i];
                    break;
                case int[] numbers:
                    property.arraySize = numbers.Length;
                    for (int i = 0; i < numbers.Length; i++) property.GetArrayElementAtIndex(i).intValue = numbers[i];
                    break;
                case float[] measures:
                    property.arraySize = measures.Length;
                    for (int i = 0; i < measures.Length; i++) property.GetArrayElementAtIndex(i).floatValue = measures[i];
                    break;
                case string[] words:
                    property.arraySize = words.Length;
                    for (int i = 0; i < words.Length; i++) property.GetArrayElementAtIndex(i).stringValue = words[i];
                    break;
                case UnityEngine.Bounds box: property.boundsValue = box; break;
                case UnityEngine.Rect rect: property.rectValue = rect; break;
                case Object reference: property.objectReferenceValue = reference; break;
                default: throw new ArgumentException($"Type non géré pour « {field} ».");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return target;
        }
    }
}
