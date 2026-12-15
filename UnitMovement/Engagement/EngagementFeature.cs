namespace Game.Ecs.Engagement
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
    /// «Стоять и бить». Юнит, у которого цель в пределах дальности удара, стоит на месте, смотрит на цель
    /// и не толкается. У цели могут быть места (SpotRingConverter), атакующие ближнего боя встают каждый на своё.
    /// Кому места не хватило, ждёт снаружи или обходит цель (SeekSpotComponent), если нет SkipWaitingComponent.
    /// Цели присылают запросом EngageSelfRequest, лучшая первая, а у какой встать, решает распределитель мест.
    /// Куда идти и когда стоять, фича предлагает фиче Steering (spotSteeringPriority, holdSteeringPriority).
    /// </summary>
    [CreateAssetMenu(menuName = "Proto Features/Engagement Feature")]
    public class EngagementFeature : BaseLeoEcsFeature
    {
        [SerializeField]
        private EngagementSettings settings = new();

        public sealed override UniTask InitializeAsync(IProtoSystems ecsSystems)
        {
            ecsSystems.GetWorld().SetGlobal(settings);
            ecsSystems.GetWorld().SetGlobal(new SpotRejections());

            // Места у целей освобождаем и раздаём, пока запросы этого кадра живы
            ecsSystems.Add(new ReleaseSpotSystem());
            ecsSystems.Add(new AssignSpotsSystem());

            ecsSystems.Add(new EnterEngagementSystem());

            ecsSystems.Add(new ReleaseEngagementSystem());
            ecsSystems.Add(new HoldEngagementSystem());

            // В бою тело агента меньше, на ходу больше. Смотрим, когда уже ясно, кто в этом кадре бьётся
            ecsSystems.Add(new ApplyCombatRadiusSystem());

            // Полноту колец смотрим, когда уже ясно, кто в этом кадре бьётся
            ecsSystems.Add(new MarkFullRingsSystem());

            // Кто ещё не встал, идёт к своему месту, в очередь снаружи или к цели издалека
            ecsSystems.Add(new SteerToSpotSystem());
            ecsSystems.Add(new SeekSpotSystem());
            ecsSystems.DelHere<EngageSelfRequest>();

            return UniTask.CompletedTask;
        }
    }
}