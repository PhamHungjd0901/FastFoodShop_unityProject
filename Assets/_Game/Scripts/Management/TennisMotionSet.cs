using UnityEngine;
namespace FastFoodPrototype
{
    [CreateAssetMenu(menuName = "Fast Food/Tennis motions")]
    public sealed class TennisMotionSet : ScriptableObject
    {
        public AnimationClip ready, forward, backward, left, right, run, forehand, backhand, serve;
    }
    public enum TennisShot { Forehand, Backhand, Serve }
}
