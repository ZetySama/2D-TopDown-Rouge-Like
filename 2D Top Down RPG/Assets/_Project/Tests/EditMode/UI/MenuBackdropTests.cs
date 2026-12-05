using EmberWick.Roguelite.UI;
using NUnit.Framework;
using UnityEngine;

namespace EmberWick.Roguelite.Tests.UI
{
    public class MenuBackdropTests
    {
        private const int W = MainMenuBackdrop.TexWidth;
        private const int H = MainMenuBackdrop.TexHeight;

        [TestCase(MainMenuBackdrop.LayerKind.Far)]
        [TestCase(MainMenuBackdrop.LayerKind.Mid)]
        [TestCase(MainMenuBackdrop.LayerKind.Near)]
        public void SilhouetteLayers_AreDeterministic_FarIsSeamless(MainMenuBackdrop.LayerKind kind)
        {
            Color32[] a = MainMenuBackdrop.GeneratePixels(kind, W, H, 7);
            Color32[] b = MainMenuBackdrop.GeneratePixels(kind, W, H, 7);
            Assert.AreEqual(W * H, a.Length);
            CollectionAssert.AreEqual(a, b);

            if (kind != MainMenuBackdrop.LayerKind.Far) return;
            // Periodic height map: columns next to the wrap seam differ by only a few pixels.
            Assert.LessOrEqual(Mathf.Abs(Height(a, 0) - Height(a, W - 1)), 6);
        }

        [Test]
        public void Sky_IsOpaque()
        {
            Color32[] sky = MainMenuBackdrop.GeneratePixels(MainMenuBackdrop.LayerKind.Sky, W, H, 1);
            for (int i = 0; i < sky.Length; i++) Assert.AreEqual(255, sky[i].a);
        }

        [Test]
        public void FarMountains_LeaveTheSkyTransparent()
        {
            Color32[] far = MainMenuBackdrop.GeneratePixels(MainMenuBackdrop.LayerKind.Far, W, H, 1);
            Assert.AreEqual(0, far[(H - 1) * W].a);
            Assert.AreEqual(255, far[0].a);
        }

        private static int Height(Color32[] px, int x)
        {
            int h = 0;
            for (int y = 0; y < H; y++) if (px[y * W + x].a > 0) h = y + 1;
            return h;
        }
    }
}
