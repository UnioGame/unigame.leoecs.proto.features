namespace UniGame.Ecs.Proto.Effects.Systems
{
	using System;
	using Aspects;
	using Components;
	using UniGame.Proto.Ownership;
	using Leopotam.EcsProto;
	using Leopotam.EcsProto.QoL;
	using UniGame.LeoEcs.Shared.Extensions;
	using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;

	/// <summary>
	/// Убирает визуал эффекта, когда его хозяин умирает или уже умер. Иначе визуал уйдёт в пул вместе с объектом хозяина.
	/// </summary>
#if ENABLE_IL2CPP
	using Unity.IL2CPP.CompilerServices;

	[Il2CppSetOption(Option.NullChecks, false)]
	[Il2CppSetOption(Option.ArrayBoundsChecks, false)]
	[Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
	[Serializable]
	[ECSDI]
	public class ProcessEffectViewPrepareToDeathSystem : IProtoRunSystem
	{
		private ProtoWorld _world;
		private OwnershipAspect _ownershipAspect;
		private EffectAspect _effectAspect;

		// Визуал в мире без живого источника хозяина не имеет, его уберёт срок жизни
		private ProtoIt _viewFilter = It
			.Chain<EffectViewComponent>()
			.Inc<OwnerLinkComponent>()
			.End();

		public void Run()
		{
			foreach (var viewEntity in _viewFilter)
			{
				ref var ownerLinkComponent = ref _ownershipAspect.OwnerLink.Get(viewEntity);
				if (ownerLinkComponent.Value.Unpack(_world, out var owner) && !_ownershipAspect.PrepareToDeath.Has(owner))
					continue;

				_effectAspect.DestroyEffectViewSelfRequest.TryAdd(viewEntity);
			}
		}
	}
}