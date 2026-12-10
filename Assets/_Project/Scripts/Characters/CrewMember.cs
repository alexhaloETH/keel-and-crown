using System.Collections.Generic;
using UnityEngine;

namespace KeelAndCrown.Characters
{
    public class CrewMember : MonoBehaviour
    {
        [Tooltip("Standard numbers and locked traits come from here.")]
        public SpeciesProfile species;
        [Tooltip("Traits this character always has, set by hand. Rolled traits are added to these at spawn.")]
        public List<TraitDefinition> traits = new List<TraitDefinition>();
        [Tooltip("How many more traits to roll from the species' possible traits at spawn. 0 for a hand-made character.")]
        [Min(0)]
        public int rolledTraits;

        readonly List<TraitDefinition> _traits = new List<TraitDefinition>();
        MovementStats _movement;
        WorkStats _work;
        BodyStats _body;
        bool _built;

        public MovementStats Movement { get { Build(); return _movement; } }
        public WorkStats Work { get { Build(); return _work; } }
        public BodyStats Body { get { Build(); return _body; } }
        public IReadOnlyList<TraitDefinition> Traits { get { Build(); return _traits; } }

        public void AddTrait(TraitDefinition trait)
        {
            Build();
            if (trait == null || _traits.Contains(trait))
                return;
            _traits.Add(trait);
            Recalculate();
        }

        public void RemoveTrait(TraitDefinition trait)
        {
            Build();
            if (_traits.Remove(trait))
                Recalculate();
        }

        void Build()
        {
            if (_built)
                return;
            _built = true;
            foreach (TraitDefinition trait in traits)
                if (trait != null && !_traits.Contains(trait))
                    _traits.Add(trait);
            Roll(_traits, rolledTraits);
            Recalculate();
        }

        void Roll(List<TraitDefinition> have, int count)
        {
        }

        void Recalculate()
        {
            _movement = species.movement;
            _work = species.work;
            _body = species.body;
            foreach (TraitDefinition trait in species.lockedTraits)
                Apply(trait);
            foreach (TraitDefinition trait in _traits)
                if (System.Array.IndexOf(species.lockedTraits, trait) < 0)
                    Apply(trait);
            _movement = _movement.Clamped();
            _work = _work.Clamped();
            _body = _body.Clamped();
        }

        void Apply(TraitDefinition trait)
        {
            if (trait == null)
                return;
            _movement += trait.movement;
            _work += trait.work;
            _body += trait.body;
        }
    }
}
