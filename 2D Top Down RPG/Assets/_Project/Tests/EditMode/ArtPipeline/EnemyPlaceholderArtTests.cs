using EmberWick.Roguelite.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.EditorTools
{
    public class EnemyPlaceholderArtTests
    {
        private static readonly string[] Ids =
        {
            EnemyCatalog.ThornSpitter, EnemyCatalog.BarkBrute, EnemyCatalog.SporeMother, EnemyCatalog.SproutMinion
        };

        private static readonly string[] Anims = { EnemyAnims.Idle, EnemyAnims.Move, EnemyAnims.Attack, EnemyAnims.Death };

        [Test] public void ToPascal_ConvertsSnakeCase()
        {
            Assert.AreEqual("MossSlime", EnemyCatalog.ToPascal("moss_slime"));
            Assert.AreEqual("BoomShroom", EnemyCatalog.ToPascal("boom_shroom"));
        }

        [Test] public void Render_ProducesOpaquePixelsForEveryFrame()
        {
            foreach (string id in Ids)
            {
                int size = PlaceholderEnemyArt.SizeOf(id);
                foreach (string anim in Anims)
                {
                    for (int f = 0; f < PlaceholderEnemyArt.FrameCount(anim); f++)
                    {
                        Color32[] px = PlaceholderEnemyArt.Render(id, anim, f);
                        Assert.IsNotNull(px, id + " " + anim + " " + f);
                        Assert.AreEqual(size * size, px.Length);
                        Assert.Greater(CountOpaque(px), 0, id + " " + anim + " " + f + " is empty");
                    }
                }
            }
        }

        [Test] public void Render_FramesOfOneAnimationDiffer()
        {
            foreach (string id in Ids)
            {
                foreach (string anim in Anims)
                {
                    Color32[] a = PlaceholderEnemyArt.Render(id, anim, 0);
                    Color32[] b = PlaceholderEnemyArt.Render(id, anim, 1);
                    Assert.IsFalse(Same(a, b), id + " " + anim + " frames 0 and 1 are identical");
                }
            }
        }

        [Test] public void Render_UnknownInput_ReturnsNull()
        {
            Assert.IsNull(PlaceholderEnemyArt.Render("moss_slime", EnemyAnims.Idle, 0));
            Assert.IsNull(PlaceholderEnemyArt.Render(EnemyCatalog.BarkBrute, "dance", 0));
            Assert.IsNull(PlaceholderEnemyArt.Render(EnemyCatalog.BarkBrute, EnemyAnims.Idle, 5));
        }

        [Test] public void Render_IsDeterministic()
        {
            Assert.IsTrue(Same(PlaceholderEnemyArt.Render(EnemyCatalog.SporeMother, EnemyAnims.Death, 2),
                PlaceholderEnemyArt.Render(EnemyCatalog.SporeMother, EnemyAnims.Death, 2)));
        }

        private static int CountOpaque(Color32[] px)
        {
            int n = 0;
            for (int i = 0; i < px.Length; i++) if (px[i].a != 0) n++;
            return n;
        }

        private static bool Same(Color32[] a, Color32[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a) return false;
            return true;
        }
    }
}
