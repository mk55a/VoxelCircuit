using CylinderShooter.Core;
using CylinderShooter.Ship;
using UnityEngine;

namespace CylinderShooter.Menu
{
    /// <summary>
    /// The menu's composition root: puts the ship choice where the menu and, later, the level can find it. It is not
    /// taken out again when the menu closes, because the level needs it.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class MenuServices : MonoBehaviour
    {
        [Tooltip("The ships to choose from: Tuning/Player/Ships/ShipRoster.")]
        [SerializeField] private ShipRoster _ships;

        private void Awake()
        {
            if (_ships == null)
            {
                Debug.LogError($"{nameof(MenuServices)}: 'Ships' is empty: use Tuning/Player/Ships/ShipRoster.", this);
                enabled = false;
                return;
            }
            ServiceLocator.Register<IShipChoice>(new ShipChoice(_ships, new PlayerPrefsShipChoiceStore()));
        }
    }
}
