namespace UniGame.Ecs.Proto.Effects.Systems
{
	using System;
	using Aspects;
	using Components;
	using Game.Ecs.Time.Service;
	using Leopotam.EcsProto;
	using Leopotam.EcsProto.QoL;
	using UniGame.LeoEcs.Bootstrap.Runtime.Attributes;
	using UniGame.LeoEcs.Shared.Extensions;
	using UnityEngine;

	/// <summary>
	/// Эффект с задержкой: когда время ожидания прошло, собирает его по конфигу, и дальше он работает как
	/// обычный. Эффект со стаком в этот момент может слиться с живым эффектом того же конфига.
	/// </summary>
#if ENABLE_IL2CPP
	using Unity.IL2CPP.CompilerServices;

	[Il2CppSetOption(Option.NullChecks, false)]
	[Il2CppSetOption(Option.ArrayBoundsChecks, false)]
	[Il2CppSetOption(Option.DivideByZeroChecks, false)]
#endif
	[Serializable]
	[ECSDI]
	public class DelayedEffectSystem : IProtoRunSystem
	{
		private ProtoWorld _world;
		private EffectAspect _effectAspect;

		private ProtoItExc _filter = It
			.Chain<DelayedEffectComponent>()
			.Exc<EffectDurationComponent>()
			.Exc<EffectPeriodicityComponent>()
			.Exc<CompletedDelayedEffectComponent>()
			.End();
		
		public void Run()
		{
			foreach (var entity in _filter)
			{
				ref var delayedEffect = ref _effectAspect.Delayed.Get(entity);
				var nextApplyingTime = delayedEffect.LastApplyingTime + delayedEffect.Delay;
				if(GameTime.Time < nextApplyingTime && !Mathf.Approximately(nextApplyingTime, GameTime.Time))
					continue;
				delayedEffect.Configuration.ComposeTiming(_world, entity);

				ref var effect = ref _effectAspect.Effect.Get(entity);
				if (effect.Destination.Unpack(_world, out var target) &&
				    EffectStackTools.TryMerge(_world, _effectAspect, entity, target))
					continue;

				delayedEffect.Configuration.ComposeBody(_world, entity);
				_effectAspect.CompletedDelayed.Add(entity);
			}
		}
	}
}