namespace UniGame.Ecs.Proto.Tags.Data
{
    using System;
    using UnityEngine;

    /// <summary>
    /// Маска тегов. Бит с номером i значит тег i из TagIdConfiguration.
    /// Одна и та же маска служит и одним тегом, и набором тегов.
    /// </summary>
    [Serializable]
    public struct TagId : IEquatable<TagId>
    {
        [SerializeField]
        public int value;

        public bool IsEmpty => value == 0;

        public static implicit operator int(TagId v) => v.value;

        public static explicit operator TagId(int v) => new() { value = v };

        public bool Equals(TagId other) => value == other.value;

        public override bool Equals(object obj) => obj is TagId other && Equals(other);

        public override int GetHashCode() => value;

        public override string ToString() => value.ToString();
    }
}