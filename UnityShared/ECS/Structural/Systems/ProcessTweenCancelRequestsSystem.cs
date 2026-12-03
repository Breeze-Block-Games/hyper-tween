using BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Systems;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components;
using BreezeBlockGames.HyperTween.UnityShared.ECS.Update.Components;
using Unity.Collections;
using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Systems
{
    [UpdateInGroup(typeof(TweenStructuralChangeSystemGroup))]
    [UpdateBefore(typeof(StopSequenceChildrenSystem))]
    internal partial struct ProcessTweenCancelRequestsSystem : ISystem
    {
        private EntityQuery _requests;

        public void OnCreate(ref SystemState state)
        {
            _requests = state.GetEntityQuery(ComponentType.ReadOnly<TweenRequestCancel>());
            state.RequireForUpdate(_requests);
        }

        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            using var entities = _requests.ToEntityArray(Allocator.Temp);
            manager.RemoveComponent<TweenRequestCancel>(_requests);
            foreach (var entity in entities)
                StopOrDiscard(manager, entity);
        }

        internal static void StopOrDiscard(EntityManager manager, Entity entity)
        {
            if (!manager.HasComponent<TweenDurationOverflow>(entity)) return;
            manager.RemoveComponent<TweenRequestPlaying>(entity);
            manager.RemoveComponent<TweenForceOutput>(entity);
            if (!manager.HasComponent<TweenPlaying>(entity))
                manager.AddComponent<TweenRequestDestroy>(entity);
        }
    }
}
