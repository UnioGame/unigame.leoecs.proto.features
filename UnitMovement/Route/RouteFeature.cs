namespace Game.Ecs.Route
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
    /// Юниты идут по дороге от точки к точке по оси, каждый со своим сдвигом вбок.
    /// Без маршрута NavMesh ведёт всех кратчайшим путём и прижимает к внутренней кромке поворота.
    /// Маршрут это объект сцены с RouteConverter. Встать на маршрут юнита просит FollowRouteSelfRequest,
    /// вести его в этом кадре просит SteerByRouteSelfRequest. Первый запрос лежит, пока юнит не встанет на маршрут,
    /// второй живёт один кадр.
    /// Куда идти, фича не приказывает, а предлагает через фичу Steering с приоритетом steeringPriority.
    /// </summary>
    [CreateAssetMenu(menuName = "Proto Features/Route Feature")]
    public class RouteFeature : BaseLeoEcsFeature
    {
        [SerializeField]
        private RouteSettings settings = new();

        public sealed override UniTask InitializeAsync(IProtoSystems ecsSystems)
        {
            ecsSystems.GetWorld().SetGlobal(settings);

            ecsSystems.Add(new FollowRouteSystem());

            ecsSystems.Add(new SteerByRouteSystem());
            ecsSystems.DelHere<SteerByRouteSelfRequest>();

            return UniTask.CompletedTask;
        }
    }
}