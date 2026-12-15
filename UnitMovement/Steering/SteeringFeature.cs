namespace Game.Ecs.Steering
{
    using Components.Requests;
    using Cysharp.Threading.Tasks;
    using Data;
    using Leopotam.EcsProto;
    using Leopotam.EcsProto.QoL;
    using Systems;
    using UniGame.LeoEcs.Bootstrap.Runtime;
    using UniGame.LeoEcs.Shared.Extensions;
    using UnityEngine;

    /// <summary>
    /// Решает, куда юниту идти, когда этого хотят сразу несколько фич (маршрут ведёт юнита по дороге, а бой велит стоять).
    /// Фичи сами запрос движения не ставят, а предлагают через SteeringTools точку или «стой» со своим приоритетом.
    /// В конце прохода юнит выполняет самое важное предложение.
    /// Запрос движения ИИ фича превращает в предложение с приоритетом requestPriority, а копию оставляет в RequestedMovementComponent.
    /// Из неё другие фичи узнают, куда и к кому ведёт ИИ.
    /// Юниты ходят по MovementPointSelfRequest и MovementStopSelfRequest фичи NavMesh Movement из другой группы фич.
    /// </summary>
    [CreateAssetMenu(menuName = "Proto Features/Steering Feature")]
    public class SteeringFeature : BaseLeoEcsFeature
    {
        [SerializeField]
        private SteeringSettings settings = new();

        public sealed override UniTask InitializeAsync(IProtoSystems ecsSystems)
        {
            ecsSystems.GetWorld().SetGlobal(settings);

            ecsSystems.Add(new TakeMovementRequestSystem());
            ecsSystems.Add(new ApplySteeringSystem());
            ecsSystems.DelHere<SteeringProposalSelfRequest>();

#if UNITY_EDITOR
            if (settings.drawGizmos)
            {
                var drawer = new GameObject("Steering Gizmos").AddComponent<Diagnostics.SteeringGizmoDrawer>();
                DontDestroyOnLoad(drawer.gameObject);
                ecsSystems.Add(new Diagnostics.CollectSteeringGizmosSystem(drawer));
            }
#endif

            return UniTask.CompletedTask;
        }
    }
}