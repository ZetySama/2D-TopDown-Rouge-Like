using System.Collections.Generic;
using System.IO;
using EmberWick.Roguelite.Core;
using EmberWick.Roguelite.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EmberWick.Roguelite.EditorTools
{
    /// <summary>
    /// Art part of <see cref="ForestRoomsBuilder"/>. Nothing is drawn in code: every sprite is a rectangle cropped (and copied) from an
    /// existing pack (MysticWoods, Animated Chests, Icons) so the whole forest keeps one palette and one outline style.
    /// </summary>
    public static partial class ForestRoomsBuilder
    {
        private const string MwObjects = "Assets/ThirdParty/MysticWoods/objects/objects.png";
        private const string MwWalls = "Assets/ThirdParty/MysticWoods/tilesets/walls/walls.png";
        private const string MwPlains = "Assets/ThirdParty/MysticWoods/tilesets/plains.png";
        private const string ChestSheet = "Assets/New Assets/Animated Chests/Animated Chests/Chests.png";
        private const string IconSheet = "Assets/New Assets/Icons/Freebies_Full_Icons.png";
        private const string LegacyCampfire = "Assets/_Legacy/Objects and buildings/camp fire v4.png";
        private const string LegacyTorch = "Assets/_Legacy/RootLoose/Torche.png";
        private const string StoneTileDir = ForestArt + "/Stone";

        private const int IconCell = 32;
        private const int IconPpu = 32;
        private const int PixelsPerUnit = 16;
        private const byte TorchAlphaCut = 250;

        private static readonly Vector2 PivotBottom = new Vector2(0.5f, 0f);
        private static readonly Vector2 PivotCenter = new Vector2(0.5f, 0.5f);

        private struct CropDef
        {
            public string Source;
            public string Output;
            public RectInt Rect; // x, y measured from the TOP-left of the source image
            public Vector2 Pivot;
            public int Ppu;
            public byte AlphaCut;
        }

        private static string PropArt(string name) => PropArtDir + "/" + name + ".png";
        private static string IconPath(string name) => IconDir + "/icon_reward_" + name + ".png";
        private static string StoneTilePng(string name) => StoneTileDir + "/stone_" + name + ".png";
        private static string StoneTileAsset(string name) => StoneTileDir + "/tile_stone_" + name + ".asset";

        private static CropDef Crop(string source, string output, int x, int y, int w, int h, Vector2 pivot, int ppu = PixelsPerUnit, byte alphaCut = 0)
        {
            return new CropDef { Source = source, Output = output, Rect = new RectInt(x, y, w, h), Pivot = pivot, Ppu = ppu, AlphaCut = alphaCut };
        }

        /// <summary>Icon sheet cell (column, row) for each reward type, picked from New Assets/Icons.</summary>
        private static readonly (string name, int col, int row)[] RewardIcons =
        {
            ("boon", 20, 2),       // green crystal
            ("weapon", 3, 1),      // steel sword
            ("gold", 15, 18),      // coins
            ("heal", 10, 14),      // red potion
            ("ember", 6, 15),      // flame
            ("boss_heart", 14, 14),// dark red heart (tinted by the icon set)
            ("shop", 13, 12)       // pouch
        };

        private static List<CropDef> BuildCropList()
        {
            var list = new List<CropDef>();
            // Trees, bushes, logs, stumps, rocks and small objects (MysticWoods objects.png).
            list.Add(Crop(MwObjects, PropArt("prop_tree_a"), 1, 80, 45, 64, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_tree_b"), 49, 80, 45, 64, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_tree_c"), 3, 147, 43, 61, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_tree_d"), 51, 147, 43, 61, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_bush"), 96, 112, 32, 32, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_bush_tall"), 130, 102, 25, 46, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_log_moss"), 97, 80, 29, 15, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_log"), 97, 98, 29, 13, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_log_long"), 97, 146, 45, 13, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_stump_a"), 166, 93, 20, 17, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_stump_b"), 163, 120, 26, 18, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_rock_a"), 0, 16, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_rock_b"), 16, 16, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_rock_c"), 32, 16, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_sign"), 0, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_bucket"), 16, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_crate"), 32, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_barrel"), 48, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_jar"), 64, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_crate_s"), 80, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_grave"), 96, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_skull"), 112, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_bones"), 128, 0, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_pit"), 128, 16, 16, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_bench"), 48, 16, 32, 16, PivotBottom));
            list.Add(Crop(MwObjects, PropArt("prop_table"), 160, 0, 32, 16, PivotBottom));

            // Ruin masonry (MysticWoods walls.png): wall segments and well frame. Pillars, gate and piers are composed in ComposeStone.
            list.Add(Crop(MwWalls, PropArt("prop_ruinwall"), 16, 56, 48, 40, PivotBottom));
            list.Add(Crop(MwWalls, PropArt("prop_ruinwall_end"), 0, 56, 16, 40, PivotBottom));
            list.Add(Crop(MwWalls, PropArt("prop_frame"), 16, 8, 48, 40, PivotBottom));

            // Treasure chest idle loop (Animated Chests, brown chest, closed).
            for (int i = 0; i < 5; i++) list.Add(Crop(ChestSheet, PropArt("prop_chest_" + i.ToString("00")), i * 48, 8, 32, 24, PivotBottom));

            // Fire: legacy camp fire strip (16x16 frames) and torch flame/holder without its baked halo.
            for (int i = 0; i < 9; i++) list.Add(Crop(LegacyCampfire, PropArt("prop_campfire_" + i.ToString("00")), i * 16, 0, 16, 16, PivotBottom));
            for (int i = 0; i < 6; i++) list.Add(Crop(LegacyTorch, PropArt("prop_torch_" + i.ToString("00")), i * 32 + 12, 6, 8, 18, PivotBottom, PixelsPerUnit, TorchAlphaCut));

            // Reward icons (32 px, PPU 32 so one icon is one tile).
            for (int i = 0; i < RewardIcons.Length; i++)
                list.Add(Crop(IconSheet, IconPath(RewardIcons[i].name), RewardIcons[i].col * IconCell, RewardIcons[i].row * IconCell, IconCell, IconCell, PivotCenter, IconPpu));

            // Ruin paving: 3x3 cobblestone block with grass border (MysticWoods plains.png).
            string[] stone = { "tl", "t", "tr", "l", "c", "r", "bl", "b", "br" };
            for (int i = 0; i < stone.Length; i++)
                list.Add(Crop(MwPlains, StoneTilePng(stone[i]), 16 + (i % 3) * 16, 128 + (i / 3) * 16, 16, 16, PivotCenter));
            return list;
        }

        private static void BuildArt()
        {
            ContentUtil.EnsureFolder(PropArtDir);
            ContentUtil.EnsureFolder(IconDir);
            ContentUtil.EnsureFolder(StoneTileDir);
            RemoveObsoleteArt();

            List<CropDef> crops = BuildCropList();
            var textures = new Dictionary<string, Texture2D>();
            var pixelCache = new Dictionary<string, Color32[]>();
            var written = new HashSet<string>();
            for (int i = 0; i < crops.Count; i++)
            {
                CropDef c = crops[i];
                if (!textures.TryGetValue(c.Source, out Texture2D tex))
                {
                    tex = ReadTexture(c.Source);
                    textures[c.Source] = tex;
                    if (tex != null) pixelCache[c.Source] = tex.GetPixels32();
                }
                if (tex == null) continue;
                if (WriteCrop(tex, pixelCache[c.Source], c)) written.Add(c.Output);
            }
            foreach (KeyValuePair<string, Texture2D> pair in textures) if (pair.Value != null) Object.DestroyImmediate(pair.Value);
            ComposeStone(crops, written);

            AssetDatabase.Refresh();
            for (int i = 0; i < crops.Count; i++) ImportPixel(crops[i].Output, crops[i].Pivot, crops[i].Ppu, written.Contains(crops[i].Output));
            BuildStoneTiles();
        }

        /// <summary>The old drawn door sprites are gone for good (exits are architecture now).</summary>
        private static void RemoveObsoleteArt()
        {
            string[] obsolete =
            {
                PropArtDir + "/door_locked.png", PropArtDir + "/door_open.png", PropArtDir + "/prop_rock_s.png", PropArtDir + "/prop_rock_l.png",
                // Detached pillar cap/body crops (cap had the black door-slot, outlines were cut): replaced by the composed prop_pillar.
                PropArtDir + "/prop_pillar_body.png", PropArtDir + "/prop_pillar_body_s.png", PropArtDir + "/prop_pillar_cap.png"
            };
            for (int i = 0; i < obsolete.Length; i++)
                if (File.Exists(ArtIO.ToAbsolute(obsolete[i]))) AssetDatabase.DeleteAsset(obsolete[i]);
        }

        private static Texture2D ReadTexture(string assetPath)
        {
            string abs = ArtIO.ToAbsolute(assetPath);
            if (!File.Exists(abs)) { Fail("Source texture missing: " + abs); return null; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(abs));
            return tex;
        }

        private static bool WriteCrop(Texture2D tex, Color32[] px, CropDef c)
        {
            RectInt r = c.Rect;
            int bottom = tex.height - r.y - r.height;
            if (r.x < 0 || bottom < 0 || r.x + r.width > tex.width || r.y < 0)
            {
                Fail("Crop outside source " + c.Source + ": " + r);
                return false;
            }
            var pixels = new Color32[r.width * r.height];
            for (int y = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++)
                {
                    Color32 p = px[(bottom + y) * tex.width + r.x + x];
                    if (p.a < c.AlphaCut) p = new Color32(0, 0, 0, 0);
                    pixels[y * r.width + x] = p;
                }
            return ContentUtil.WriteIfChanged(c.Output, ContentUtil.EncodePng(pixels, r.width, r.height));
        }

        private static void ImportPixel(string path, Vector2 pivot, int ppu, bool force)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Fail("Cannot import " + path); return; }
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool ok = !force && importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(importer.spritePixelsPerUnit, ppu) && importer.filterMode == FilterMode.Point
                && settings.spriteAlignment == (int)SpriteAlignment.Custom && settings.spritePivot == pivot;
            if (ok) return;
            PixelArtImportPostprocessor.ApplyBasic(importer);
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------ ruin paving tiles

        private static readonly string[] StoneNames = { "tl", "t", "tr", "l", "c", "r", "bl", "b", "br" };
        private static readonly Tile[] _stoneTiles = new Tile[9];

        private static void BuildStoneTiles()
        {
            for (int i = 0; i < StoneNames.Length; i++)
            {
                string assetPath = StoneTileAsset(StoneNames[i]);
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, assetPath);
                }
                tile.sprite = ContentUtil.LoadSprite(StoneTilePng(StoneNames[i]));
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                _stoneTiles[i] = tile;
            }
        }

        /// <summary>Picks the paving tile from which of the four neighbours are also paving (0=tl .. 4=centre .. 8=br).</summary>
        private static Tile StoneTileFor(bool n, bool e, bool s, bool w)
        {
            int col = !w ? 0 : !e ? 2 : 1;
            int row = !n ? 0 : !s ? 2 : 1;
            return _stoneTiles[row * 3 + col];
        }

        // ------------------------------------------------------------------ reward icon set

        private static RewardIconSet BuildIconSet()
        {
            var set = EnsureScriptable<RewardIconSet>(IconSetPath);
            var map = new (RewardType type, string icon, Color tint)[]
            {
                (RewardType.Boon, "boon", Color.white), (RewardType.Weapon, "weapon", Color.white),
                (RewardType.Gold, "gold", Color.white), (RewardType.Heal, "heal", Color.white),
                (RewardType.EmberShards, "ember", Color.white), (RewardType.BossHeart, "boss_heart", new Color(0.62f, 0.38f, 0.55f, 1f)),
                (RewardType.Shop, "shop", Color.white)
            };
            var so = new SerializedObject(set);
            SerializedProperty entries = so.FindProperty("_entries");
            entries.arraySize = map.Length;
            for (int i = 0; i < map.Length; i++)
            {
                SerializedProperty e = entries.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Type").enumValueIndex = (int)map[i].type;
                e.FindPropertyRelative("Icon").objectReferenceValue = ContentUtil.LoadSprite(IconPath(map[i].icon));
                e.FindPropertyRelative("Tint").colorValue = map[i].tint;
            }
            so.FindProperty("_fallbackTint").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            return set;
        }
    }
}
