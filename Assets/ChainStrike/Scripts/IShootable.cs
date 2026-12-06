using UnityEngine;

namespace ChainStrike
{
    /// <summary>Anything a bullet can affect: ropes, fragile floors, barrels, dummies.</summary>
    public interface IShootable
    {
        void OnShot(Vector3 point, Vector3 direction);
    }
}
