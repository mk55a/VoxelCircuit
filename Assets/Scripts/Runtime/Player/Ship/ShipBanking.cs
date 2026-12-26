using UnityEngine;

namespace CylinderShooter.Ship
{
    public sealed class ShipBanking : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;
        [SerializeField] private Transform _model;

        float _bank;
        float _roll = 1f;       // 0 = a roll just started, 1 = done
        bool _wasBoosting;

        /// <summary>1 = the model is upright, -1 = upside down in the middle of a roll. For effects that sit on its nose.</summary>
        public float Upright => (_model.localRotation * Vector3.up).y;

        void LateUpdate()
        {
            var t = _ship.Tuning;
            float target = -_ship.NormalizedVelocity * t.MaxBankAngle * _ship.Facing;
            _bank = Mathf.Lerp(_bank, target, 1f - Mathf.Exp(-t.BankSmoothing * Time.deltaTime));
            // A roll that has started is finished even if the boost was only a tap: stopping halfway would snap it back.
            if (_ship.IsBoosting && !_wasBoosting && _roll >= 1f) _roll = 0f;
            _wasBoosting = _ship.IsBoosting;
            _roll = Mathf.Min(1f, _roll + Time.deltaTime / t.BoostRollSeconds);
            float boostRoll = 360f * t.BoostRollCount * _roll;
            _model.localRotation = Quaternion.Euler(0f, 0f, _bank + boostRoll);
        }
    }
}
