using System;
using EmberWick.Roguelite.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.EditorTools
{
    public class ArtNamingTests
    {
        [Test] public void FrameFileName_UsesShortDirectionAndTwoDigits()
            => Assert.AreEqual("hero_run_e_03.png", ArtNaming.FrameFileName("run", "east", 3));

        [Test] public void DirectionShort_MapsAll()
        {
            Assert.AreEqual("s", ArtNaming.DirectionShort("south"));
            Assert.AreEqual("e", ArtNaming.DirectionShort("east"));
            Assert.AreEqual("n", ArtNaming.DirectionShort("north"));
        }

        [Test] public void DirectionShort_Unknown_Throws()
            => Assert.Throws<ArgumentException>(() => ArtNaming.DirectionShort("west"));

        [Test] public void ClipAndStateNames()
        {
            Assert.AreEqual("hero_idle_s", ArtNaming.ClipName("idle", "south"));
            Assert.AreEqual("death_s", ArtNaming.StateName("death", "south"));
        }

        [Test] public void ParseFrameIndex()
        {
            Assert.AreEqual(7, ArtNaming.ParseFrameIndex("frame_007.png"));
            Assert.AreEqual(-1, ArtNaming.ParseFrameIndex("other.png"));
        }

        [Test] public void PivotSelect_ByPath()
        {
            Assert.AreEqual(PivotKind.BottomCenter, PivotRules.Select("Assets/_Project/Art/Characters/Hero/a.png"));
            Assert.AreEqual(PivotKind.BottomCenter, PivotRules.Select("Assets/_Project/Art/Enemies/x.png"));
            Assert.AreEqual(PivotKind.BottomCenter, PivotRules.Select("Assets/_Project/Art/Bosses/x.png"));
            Assert.AreEqual(PivotKind.WeaponGrip, PivotRules.Select("Assets/_Project/Art/Weapons/s.png"));
            Assert.AreEqual(PivotKind.Center, PivotRules.Select("Assets/_Project/Art/VFX/s.png"));
            Assert.AreEqual(new Vector2(0.15f, 0.5f), PivotRules.PivotFor(PivotKind.WeaponGrip));
        }
    }
}
