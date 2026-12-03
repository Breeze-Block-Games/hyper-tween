using Unity.Entities;

namespace BreezeBlockGames.HyperTween.UnityShared.ECS.Structural.Components
{
    /// <summary>Requests a stop on the next structural update, including remaining sequence members.</summary>
    public struct TweenRequestCancel : IComponentData { }
}
