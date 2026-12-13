namespace UniGame.Ecs.Proto.Tags.Data
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Имена тегов игры. Номер строки это номер бита в TagId, поэтому строки не переставляют.
    /// Ненужный тег переименовывают или оставляют пустым.
    /// </summary>
    [CreateAssetMenu(fileName = "Tag Id Configuration", menuName = "Game/Configurations/Tags/Tag Id Configuration")]
    public sealed class TagIdConfiguration : ScriptableObject
    {
        public const int MaxTagCount = 32;

        [SerializeField]
        private string[] _tags = new string[MaxTagCount];

        public IReadOnlyList<string> Tags => _tags;

        public string GetTagName(int index)
        {
            return index < 0 || index >= _tags.Length ? string.Empty : _tags[index];
        }
    }
}