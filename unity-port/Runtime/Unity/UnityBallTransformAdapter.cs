#if UNITY_5_3_OR_NEWER
using System.Numerics;
using UnityEngine;

namespace VirtuaTennis.UnityPort.Unity
{
    /// <summary>
    /// Explicit boundary between the deterministic gameplay core
    /// (System.Numerics) and Unity scene transforms (UnityEngine).
    /// The simulation itself must not read or write Transform/Rigidbody.
    /// </summary>
    public static class UnityVectorAdapter
    {
        public static Vector3 ToNumerics(UnityEngine.Vector3 value) =>
            new Vector3(value.x, value.y, value.z);

        public static UnityEngine.Vector3 ToUnity(Vector3 value) =>
            new UnityEngine.Vector3(value.X, value.Y, value.Z);
    }

    /// <summary>
    /// Thin scene adapter for a ball GameObject. Pull before a simulation step
    /// only when the scene is the authoritative source; push after simulation
    /// when the C# gameplay state is authoritative.
    /// </summary>
    public sealed class UnityBallTransformAdapter : MonoBehaviour
    {
        [SerializeField] private Transform ballTransform;

        public void PushPosition(VirtuaTennis.UnityPort.Ball.BallMoveState state)
        {
            Transform target = ballTransform != null ? ballTransform : transform;
            target.position = UnityVectorAdapter.ToUnity(state.Position);
        }

        public void PullPosition(ref VirtuaTennis.UnityPort.Ball.BallMoveState state)
        {
            Transform target = ballTransform != null ? ballTransform : transform;
            state.Position = UnityVectorAdapter.ToNumerics(target.position);
        }
    }
}
#endif
