using OutwardEnemiesBalancer.Balancing;
using OutwardEnemiesBalancer.Balancing.Internal;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardEnemiesBalancer.Managers
{
    public class CharacterBalancerManager
    {
        private static CharacterBalancerManager _instance;

        private CharacterBalancerManager()
        {
        }

        public static CharacterBalancerManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new CharacterBalancerManager();

                return _instance;
            }
        }

        public void ApplyBalancingRules()
        {
            CharacterAI[] aiArray = UnityEngine.Object.FindObjectsOfType<CharacterAI>();

#if DEBUG
            int totalAI = aiArray.Length;
            int validCharacters = 0;
            int aliveCharacters = 0;
            int charactersWithRules = 0;
            int totalModifications = 0;
#endif

            foreach (CharacterAI ai in aiArray)
            {
                Character character = ai.Character;

#if DEBUG
                if (character != null)
                    validCharacters++;
#endif

                if (character == null)
                    continue;

                if (!character.Alive)
                    continue;

#if DEBUG
                aliveCharacters++;
#endif

                var matchingRules = BalancingRuleRegistryManager.Instance.GetMatchingRules(character);

                if (matchingRules.Count > 0)
                {
#if DEBUG
                    charactersWithRules++;
#endif

                    foreach (var rule in matchingRules)
                    {
                        int modCount = ApplyRuleToCharacter(character, rule);
#if DEBUG
                        totalModifications += modCount;
#endif
                    }
                }
            }

#if DEBUG
            Debug.Log($"[Balancing] AI Found: {totalAI} | Valid Chars: {validCharacters} | Alive: {aliveCharacters} | With Rules: {charactersWithRules} | Mods Applied: {totalModifications}");
#endif
        }

        public void ApplyBalancingRule(BalancingRule rule)
        {
            CharacterAI[] aiArray = UnityEngine.Object.FindObjectsOfType<CharacterAI>();

#if DEBUG
            int totalAI = aiArray.Length;
            int validCharacters = 0;
            int aliveCharacters = 0;
            int matchedCharacters = 0;
            int totalModifications = 0;
#endif

            foreach (CharacterAI ai in aiArray)
            {
                Character character = ai.Character;

#if DEBUG
                if (character != null)
                    validCharacters++;
#endif

                if (character == null)
                    continue;

                if (!character.Alive)
                    continue;

#if DEBUG
                aliveCharacters++;
#endif

                if (!rule.Matches(character))
                    continue;

#if DEBUG
                matchedCharacters++;
#endif

                int modCount = ApplyRuleToCharacter(character, rule);
#if DEBUG
                totalModifications += modCount;
#endif
            }

#if DEBUG
            Debug.Log($"[Balancing-Single] Rule: {rule.id} | AI Found: {totalAI} | Valid Chars: {validCharacters} | Alive: {aliveCharacters} | Matched: {matchedCharacters} | Mods Applied: {totalModifications}");
#endif
        }

        private int ApplyRuleToCharacter(Character character, BalancingRule rule)
        {
            if (character.Stats == null || rule.statModifications == null || rule.statModifications.Count == 0)
                return 0;

            var modifications = StatModificationBuilder.BuildFromDictionary(rule.statModifications, rule.modifierType);
            int count = 0;

            foreach (var mod in modifications)
            {
                ApplyStatModification(character, mod);
                count++;
            }

            return count;
        }

        internal void ApplyStatModification(Character character, StatModification mod)
        {
            float currentValue = StatAccessor.GetStatValue(character.Stats, mod.StatType);
            float newValue = StatAccessor.ApplyModification(currentValue, mod.ModifierType, mod.Value);

            if (mod.MinClamp.HasValue)
                newValue = Mathf.Max(newValue, mod.MinClamp.Value);

            if (mod.MaxClamp.HasValue)
                newValue = Mathf.Min(newValue, mod.MaxClamp.Value);

            StatAccessor.SetStatValue(character, mod.StatType, newValue);

#if DEBUG
            float actualValue = StatAccessor.GetStatValue(character.Stats, mod.StatType);
            Debug.Log($"[Balancing-Debug] {character.Name} | {mod.StatType} | Current: {currentValue:F2} | New: {newValue:F2} | Actual: {actualValue:F2}");
#endif
        }
    }
}
