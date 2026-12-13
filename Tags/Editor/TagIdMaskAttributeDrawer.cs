namespace UniGame.Ecs.Proto.Tags.Editor
{
    using System.Linq;
    using Data;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Галочки тегов по именам из TagIdConfiguration. Пустые имена до последнего тега показываются номером,
    /// иначе маска сдвинулась бы и галочка встала на чужой бит.
    /// </summary>
    [CustomPropertyDrawer(typeof(TagIdMaskAttribute))]
    public sealed class TagIdMaskAttributeDrawer : PropertyDrawer
    {
        private TagIdConfiguration _configuration;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            Initialize();
            EditorGUI.BeginProperty(position, label, property);

            var value = property.FindPropertyRelative(nameof(TagId.value));
            var names = Names();
            if (names.Length == 0)
                EditorGUI.LabelField(position, label.text, "Create Tag Id Configuration asset");
            else
                value.intValue = Known(EditorGUI.MaskField(position, label, value.intValue, names), names.Length);

            EditorGUI.EndProperty();
        }

        // Пункт Everything ставит все 32 бита. Оставляем только названные теги, иначе будущий тег включится сам
        private static int Known(int mask, int count)
        {
            return count >= 32 ? mask : mask & ((1 << count) - 1);
        }

        private string[] Names()
        {
            if (_configuration == null)
                return System.Array.Empty<string>();

            var tags = _configuration.Tags;
            var last = -1;
            for (var i = 0; i < tags.Count; i++)
            {
                if (!string.IsNullOrEmpty(tags[i]))
                    last = i;
            }

            var names = new string[last + 1];
            for (var i = 0; i <= last; i++)
                names[i] = string.IsNullOrEmpty(tags[i]) ? $"#{i}" : tags[i];
            return names;
        }

        private void Initialize()
        {
            if (_configuration != null)
                return;

            var guid = AssetDatabase.FindAssets($"t:{nameof(TagIdConfiguration)}").FirstOrDefault();
            if (string.IsNullOrEmpty(guid))
                return;

            _configuration = AssetDatabase.LoadAssetAtPath<TagIdConfiguration>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}