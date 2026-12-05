using System;
using System.Linq;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.EditorTools;
using NUnit.Framework;

namespace EmberWick.Roguelite.Tests.EditorTools
{
    public class AudioManifestTests
    {
        private AudioManifest _m;

        [SetUp] public void Load() => _m = AudioManifest.Load();

        [Test] public void EverySfxId_HasManifestEntry()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                if (id == SfxId.None) continue;
                var e = _m.Find(id.ToString());
                Assert.IsNotNull(e, "Missing manifest entry for SfxId." + id);
                Assert.IsTrue(e.category == "sfx" || e.category == "ui", id + " category");
                Assert.IsNotEmpty(e.prompt, id + " prompt");
            }
        }

        [Test] public void EveryMusicId_HasManifestEntry()
        {
            foreach (MusicId id in Enum.GetValues(typeof(MusicId)))
            {
                if (id == MusicId.None) continue;
                var e = _m.Find(id.ToString());
                Assert.IsNotNull(e, "Missing manifest entry for MusicId." + id);
                Assert.AreEqual("music", e.category);
            }
        }

        [Test] public void EntryIds_AreUnique_AndVoiceEntriesHaveText()
        {
            Assert.AreEqual(_m.entries.Count, _m.entries.Select(e => e.id).Distinct().Count());
            foreach (var e in _m.entries.Where(x => x.category == "voice")) Assert.IsNotEmpty(e.text, e.id);
        }

        [Test] public void Hash_IsDeterministic_AndSensitiveToParams()
        {
            var e = _m.Find("SwordSwing1");
            string a = AudioManifestRules.ComputeHash(e, 1, "", "", "mp3_44100_128");
            Assert.AreEqual(a, AudioManifestRules.ComputeHash(e, 1, "", "", "mp3_44100_128"));
            Assert.AreNotEqual(a, AudioManifestRules.ComputeHash(e, 2, "", "", "mp3_44100_128"));
            Assert.AreEqual(40, a.Length);
        }
    }
}
