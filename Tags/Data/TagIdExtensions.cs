namespace UniGame.Ecs.Proto.Tags.Data
{
    using System.Runtime.CompilerServices;

    public static class TagIdExtensions
    {
        // Есть ли все теги из tags. Пустой набор есть всегда
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasAll(this TagId mask, TagId tags) => (mask.value & tags.value) == tags.value;

        // Есть ли хоть один тег из tags. Пустой набор не находится никогда
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool HasAny(this TagId mask, TagId tags) => (mask.value & tags.value) != 0;
    }
}