using System;
using System.Collections.Generic;
using System.Linq;
using KeelAndCrown.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace KeelAndCrown.Characters
{
    public class CrewMember : MonoBehaviour
    {
        [Tooltip("Standard numbers and locked traits come from here.")]
        public SpeciesProfile species;
        [Tooltip("Traits this character always has, set by hand. Rolled traits are added to these at spawn.")]
        public List<TraitDefinition> traits = new List<TraitDefinition>();
        [Tooltip("Fewest traits to roll from the species' possible traits at spawn.")]
        [Min(0)]
        public int rolledTraitsMin;
        [Tooltip("Most traits to roll at spawn; counts near the middle come up most. 0 for a hand-made character.")]
        [Min(0)]
        public int rolledTraitsMax;

        static readonly int JobCount = Enum.GetValues(typeof(Job)).Length;

        readonly List<TraitDefinition> _traits = new List<TraitDefinition>();
        readonly float[] _practice = new float[JobCount];
        MovementStats _movement;
        WorkStats _work;
        BodyStats _body;
        bool _built;

        public MovementStats Movement { get { Build(); return _movement; } }
        public WorkStats Work { get { Build(); return _work; } }
        public BodyStats Body { get { Build(); return _body; } }
        public IReadOnlyList<TraitDefinition> Traits { get { Build(); return _traits; } }

        public int Learned(Job job) => Mathf.FloorToInt(_practice[(int)job] / species.practicePerLevel);

        public void Practice(Job job, float seconds)
        {
            Build();
            int before = Learned(job);
            _practice[(int)job] += seconds * _work.learnRate;
            if (Learned(job) != before)
                Recalculate();
        }

        void OnEnable() => DayNightCycle.NightChanged += ConditionsChanged;
        void OnDisable() => DayNightCycle.NightChanged -= ConditionsChanged;

        void ConditionsChanged()
        {
            if (_built)
                Recalculate();
        }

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
                if (trait != null && !_traits.Contains(trait)) //interesting, here i guess we are checking for dupes
                    _traits.Add(trait);
            
            _traits.AddRange(Roll(RollNumberOfTraits()));
            Recalculate();
            
            
            //interesting and could theoretically be used elsewhere you know
            int RollNumberOfTraits()
            {
                float random = UnityEngine.Random.Range(0f, 1f)
                               + UnityEngine.Random.Range(0f, 1f)
                               + UnityEngine.Random.Range(0f, 1f);

                random /= 3f;

                return Mathf.RoundToInt(
                    Mathf.Lerp(rolledTraitsMin, rolledTraitsMax, random)
                );
            }
        }

        List<TraitDefinition> Roll(int count)
        {
            var selectedTraits = new List<TraitDefinition>();
            var copyOfTraits = species.possibleTraits
                .Where(t => t != null && t.weight > 0f && !_traits.Contains(t) && !species.lockedTraits.Contains(t))
                .ToList();

            foreach (TraitDefinition have in _traits.Concat(species.lockedTraits))
                copyOfTraits.RemoveAll(t => Clash(t, have));

            while (selectedTraits.Count < count && copyOfTraits.Count > 0)
            {
                var totalWeight = copyOfTraits.Sum(t => t.weight);
                var randomNum = Random.Range(0f, totalWeight);
                var currentCount = 0f;
                var picked = copyOfTraits[copyOfTraits.Count - 1];

                foreach (TraitDefinition trait in copyOfTraits)
                {
                    currentCount += trait.weight;
                    if (randomNum < currentCount)
                    {
                        picked = trait;
                        break;
                    }
                }

                selectedTraits.Add(picked);
                copyOfTraits.Remove(picked);
                copyOfTraits.RemoveAll(t => Clash(t, picked));
            }

            return selectedTraits;
        }

        static bool Clash(TraitDefinition a, TraitDefinition b) =>
            a != null && b != null && (a.incompatible.Contains(b) || b.incompatible.Contains(a));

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
            for (int i = 0; i < JobCount; i++)
                _work[(Job)i] += Learned((Job)i);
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
            foreach (ConditionalBonus bonus in trait.conditional)
            {
                if (bonus.when == null || !bonus.when.Holds(this))
                    continue;
                _movement += bonus.movement;
                _work += bonus.work;
                _body += bonus.body;
            }
        }
    }
}
