using System;
using System.IO;
using UnityEngine;

namespace EmberWick.Roguelite.EditorTools.VisualQa
{
    /// <summary>Loads <see cref="ArtRules"/> from art-rules.json.</summary>
    public static class ArtRulesLoader
    {
        /// <summary>Project-relative (to Assets/) location of the default rules file.</summary>
        private const string DefaultRelativePath = "_Project/Data/Environment/Catalog/art-rules.json";

        /// <summary>Parses rules JSON. Throws <see cref="ArgumentException"/> on null/empty/invalid input.</summary>
        public static ArtRules Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("art-rules json is null or empty.", nameof(json));
            ArtRules rules;
            try { rules = JsonUtility.FromJson<ArtRules>(json); }
            catch (Exception e) { throw new ArgumentException("art-rules json is invalid: " + e.Message, nameof(json), e); }
            if (rules == null)
                throw new ArgumentException("art-rules json did not produce a rules object.", nameof(json));
            return rules;
        }

        /// <summary>Reads the default rules file; returns defaults (with a warning) if it is missing.</summary>
        public static ArtRules LoadDefault()
        {
            string path = Path.Combine(Application.dataPath, DefaultRelativePath);
            if (!File.Exists(path))
            {
                Debug.LogWarning("[VisualQa] art-rules.json not found at " + path + "; using built-in defaults.");
                return new ArtRules();
            }
            return Parse(File.ReadAllText(path));
        }
    }
}
