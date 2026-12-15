namespace Game.Ecs.Steering.Diagnostics
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Отладка в редакторе. Над каждым юнитом пишет, какая фича им управляет, с каким приоритетом
    /// и сколько было предложений, например «Route 30 (2)».
    /// Если юнит идёт, рисует жёлтую линию к точке. Если стоит, рисует красный шарик под ним.
    /// Объект создаёт фича Steering, а что рисовать, каждый кадр пишет CollectSteeringGizmosSystem.
    /// </summary>
    public class SteeringGizmoDrawer : MonoBehaviour
    {
        private const float LabelHeight = 2.4f;

        public struct Entry
        {
            public Vector3 Position;
            public Vector3 Point;
            public bool Stop;
            public string Source;
            public int Priority;
            public int Count;
        }

        public readonly List<Entry> Entries = new();

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            foreach (var entry in Entries)
            {
                if (entry.Stop)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawSphere(entry.Position + Vector3.up * 0.1f, 0.15f);
                }
                else
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(entry.Position + Vector3.up * 0.1f, entry.Point + Vector3.up * 0.1f);
                }

                UnityEditor.Handles.Label(entry.Position + Vector3.up * LabelHeight,
                    $"{entry.Source} {entry.Priority} ({entry.Count})");
            }
        }
#endif
    }
}