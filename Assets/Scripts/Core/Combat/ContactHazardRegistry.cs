using System.Collections.Generic;

namespace CylinderShooter.Core
{
    /// <summary>Everything that can hurt the player by touch: bodies (which crash) and beams (which don't).</summary>
    public sealed class ContactHazardRegistry
    {
        private readonly List<IContactHazard> _hazards = new List<IContactHazard>();
        private readonly List<IBeamHazard> _beams = new List<IBeamHazard>();

        public IReadOnlyList<IContactHazard> Hazards => _hazards;
        public IReadOnlyList<IBeamHazard> Beams => _beams;

        public void Register(IContactHazard hazard)
        {
            if (!_hazards.Contains(hazard))
            {
                _hazards.Add(hazard);
            }
        }

        public void Unregister(IContactHazard hazard)
        {
            _hazards.Remove(hazard);
        }

        public void RegisterBeam(IBeamHazard beam)
        {
            if (!_beams.Contains(beam)) _beams.Add(beam);
        }

        public void UnregisterBeam(IBeamHazard beam) => _beams.Remove(beam);
    }
}
