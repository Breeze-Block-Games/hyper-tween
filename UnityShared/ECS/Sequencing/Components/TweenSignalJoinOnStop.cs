using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Sequencing.Components
{
    public struct TweenSignalJoinOnStop : IComponentData
    {
        public Entity Target;
        // Earlier serial steps share this parent but only its last step signals completion.
        public bool IntermediateSerialStep;
    }
}