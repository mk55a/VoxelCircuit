using CylinderShooter.Core;
using UnityEngine;

namespace CylinderShooter.Combat
{
    /// <summary>Hands out enemy shots. Resolved through the ServiceLocator by enemies that shoot.</summary>
    public interface IEnemyShotPool
    {
        EnemyShot Get();
    }

    /// <summary>
    /// The scene's one store of enemy shots, filled before play and shared by every enemy that shoots. Shots come back
    /// by themselves when they deactivate.
    /// </summary>
    public sealed class EnemyShotPool : MonoBehaviour, IEnemyShotPool
    {
        [SerializeField] private EnemyShot _prefab;
        [Tooltip("How many are created when the scene starts. Set it to the most you expect in the air at once.")]
        [SerializeField, Min(0)] private int _prewarm = 64;

        private ObjectPool<EnemyShot> _pool;

        /// <summary>Called by GameInstaller. False (with an error) when the prefab is missing.</summary>
        public bool Initialize(float cylinderRadius, ContactHazardRegistry hazards)
        {
            if (_prefab == null)
            {
                Debug.LogError("EnemyShotPool needs the enemy shot prefab in 'Prefab' (Assets/Prefabs/Combat/EnemyShot).", this);
                return false;
            }
            _pool = new ObjectPool<EnemyShot>(
                create: () =>
                {
                    var shot = Instantiate(_prefab, transform);
                    shot.gameObject.SetActive(false);
                    shot.Initialize(cylinderRadius, hazards, Return);
                    return shot;
                },
                onGet: shot => shot.gameObject.SetActive(true),
                prewarm: _prewarm);
            return true;
        }

        public EnemyShot Get() => _pool.Get();

        private void Return(EnemyShot shot) => _pool.Release(shot);
    }
}
