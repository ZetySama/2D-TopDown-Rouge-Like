using EmberWick.Roguelite.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests
{
    public sealed class DialogueConditionsTests
    {
        private static DialogueDefinition Make(EncounterFilter encounter, int minDeaths = 0, string weapon = null, int curse = 0)
        {
            var def = ScriptableObject.CreateInstance<DialogueDefinition>();
            var so = new UnityEditor.SerializedObject(def);
            UnityEditor.SerializedProperty cond = so.FindProperty("_conditions");
            cond.FindPropertyRelative("Encounter").enumValueIndex = (int)encounter;
            cond.FindPropertyRelative("MinDeathCount").intValue = minDeaths;
            cond.FindPropertyRelative("WeaponId").stringValue = weapon ?? string.Empty;
            cond.FindPropertyRelative("MinCurseLevel").intValue = curse;
            so.ApplyModifiedPropertiesWithoutUndo();
            return def;
        }

        [Test]
        public void DefaultContextIsFirstEncounter()
        {
            DialogueContext ctx = DialogueContext.Default;
            Assert.AreEqual(0, ctx.PreviousEncounters);
            Assert.IsTrue(DialogueConditions.Matches(new DialogueConditionData { Encounter = EncounterFilter.FirstOnly }, ctx));
            Assert.IsFalse(DialogueConditions.Matches(new DialogueConditionData { Encounter = EncounterFilter.RepeatOnly }, ctx));
        }

        [Test]
        public void RepeatEncounterMatchesRepeatOnly()
        {
            var ctx = new DialogueContext { PreviousEncounters = 2, WeaponId = string.Empty };
            Assert.IsTrue(DialogueConditions.Matches(new DialogueConditionData { Encounter = EncounterFilter.RepeatOnly }, ctx));
            Assert.IsFalse(DialogueConditions.Matches(new DialogueConditionData { Encounter = EncounterFilter.FirstOnly }, ctx));
        }

        [Test]
        public void DeathCountAndCurseThresholds()
        {
            var ctx = new DialogueContext { DeathCount = 3, CurseLevel = 1, WeaponId = string.Empty };
            Assert.IsTrue(DialogueConditions.Matches(new DialogueConditionData { MinDeathCount = 3 }, ctx));
            Assert.IsFalse(DialogueConditions.Matches(new DialogueConditionData { MinDeathCount = 4 }, ctx));
            Assert.IsTrue(DialogueConditions.Matches(new DialogueConditionData { MinCurseLevel = 1 }, ctx));
            Assert.IsFalse(DialogueConditions.Matches(new DialogueConditionData { MinCurseLevel = 2 }, ctx));
        }

        [Test]
        public void WeaponIdMustMatchExactly()
        {
            var ctx = new DialogueContext { WeaponId = "axe" };
            Assert.IsTrue(DialogueConditions.Matches(new DialogueConditionData { WeaponId = "axe" }, ctx));
            Assert.IsFalse(DialogueConditions.Matches(new DialogueConditionData { WeaponId = "bow" }, ctx));
            Assert.IsTrue(DialogueConditions.Matches(new DialogueConditionData { WeaponId = string.Empty }, ctx));
        }

        [Test]
        public void SelectIndexPrefersMostSpecificMatch()
        {
            var list = new[]
            {
                new DialogueConditionData { Encounter = EncounterFilter.RepeatOnly },
                new DialogueConditionData { Encounter = EncounterFilter.RepeatOnly, MinDeathCount = 3 },
                new DialogueConditionData { Encounter = EncounterFilter.FirstOnly }
            };
            var few = new DialogueContext { PreviousEncounters = 1, DeathCount = 1, WeaponId = string.Empty };
            var many = new DialogueContext { PreviousEncounters = 1, DeathCount = 5, WeaponId = string.Empty };
            Assert.AreEqual(0, DialogueConditions.SelectIndex(list, few));
            Assert.AreEqual(1, DialogueConditions.SelectIndex(list, many));
            Assert.AreEqual(2, DialogueConditions.SelectIndex(list, DialogueContext.Default));
        }

        [Test]
        public void SelectIndexReturnsMinusOneWhenNothingMatches()
        {
            var list = new[] { new DialogueConditionData { MinDeathCount = 9 } };
            Assert.AreEqual(-1, DialogueConditions.SelectIndex(list, DialogueContext.Default));
            Assert.AreEqual(-1, DialogueConditions.SelectIndex(null, DialogueContext.Default));
        }

        [Test]
        public void SelectPicksDefinitionAndIgnoresNulls()
        {
            DialogueDefinition first = Make(EncounterFilter.FirstOnly);
            DialogueDefinition repeat = Make(EncounterFilter.RepeatOnly);
            try
            {
                var list = new DialogueDefinition[] { null, first, repeat };
                Assert.AreSame(first, DialogueConditions.Select(list, DialogueContext.Default));
                var again = new DialogueContext { PreviousEncounters = 1, WeaponId = string.Empty };
                Assert.AreSame(repeat, DialogueConditions.Select(list, again));
                Assert.IsNull(DialogueConditions.Select(null, DialogueContext.Default));
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(repeat);
            }
        }

        [Test]
        public void MemoryBuildsContextFromHistory()
        {
            BossEncounterMemory.Reset();
            try
            {
                Assert.AreEqual(0, BossEncounterMemory.CreateContext("grumhal").PreviousEncounters);
                BossEncounterMemory.RegisterEncounter("grumhal");
                BossEncounterMemory.RegisterDeath("grumhal");
                BossEncounterMemory.RegisterDeath("grumhal");
                DialogueContext ctx = BossEncounterMemory.CreateContext("grumhal");
                Assert.AreEqual(1, ctx.PreviousEncounters);
                Assert.AreEqual(2, ctx.DeathCount);
                Assert.AreEqual(0, BossEncounterMemory.CreateContext("other").PreviousEncounters);
            }
            finally
            {
                BossEncounterMemory.Reset();
            }
        }
    }
}
