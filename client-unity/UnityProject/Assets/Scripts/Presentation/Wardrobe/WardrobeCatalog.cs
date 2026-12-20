using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Public colour recipes and previews made from the same skinned meshes as the match.</summary>
    internal static class WardrobeCatalog
    {
        [Serializable]
        internal sealed class Recipe
        {
            public string id = null, slot = null, style = null, text = null;
            public Vector3 colorLinear = default, shadowLinear = default, midLinear = default, glintLinear = default;
            public float primaryBlend = 0, secondaryBlend = 0, blend = 0, widthScale = 0;
        }

        [Serializable]
        internal sealed class Part
        {
            public string key = null;
            public int section = 0, socket = 0, vertices = 0, offset = 0;
        }

        [Serializable]
        internal sealed class Model
        {
            public string name = null, faction = null, maskSha256 = null, runtimeSha256 = null;
            public int role = 0;
            public Part[] sections = null;
        }

        [Serializable] sealed class Index
        {
            public int schemaVersion = 0;
            public Model[] figures = null;
            public Recipe[] items = null;
        }

        [Serializable] sealed class Portrait
        {
            public string id = null;
            public int[] rect = null;
        }

        [Serializable] sealed class Grid
        {
            public Portrait[] entries = null;
            public int width = 0, height = 0;
        }

        static readonly Dictionary<string, Recipe> Recipes = new Dictionary<string, Recipe>(StringComparer.Ordinal);
        static readonly Dictionary<string, Sprite> Thumbnails = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        static Index _fits;
        static Grid _grid;

        static void Read()
        {
            if (_fits != null) return;
            var file = Resources.Load<TextAsset>("Wardrobe/Fits");
            if (!file) return;
            var data = JsonUtility.FromJson<Index>(file.text);
            if (data == null || data.schemaVersion != 1 || data.items == null || data.figures == null) return;
            foreach (var recipe in data.items) Recipes[recipe.id] = recipe;
            _fits = data;
        }

        internal static Recipe ById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Read();
            return Recipes.TryGetValue(id, out var item) ? item : null;
        }

        internal static Model For(int role)
        {
            Read();
            if (_fits != null)
                foreach (var model in _fits.figures) if (model.role == role) return model;
            return null;
        }

        internal static Sprite Preview(string id)
        {
            if (ById(id) == null) return null;
            if (Thumbnails.TryGetValue(id, out var known) && known) return known;
            if (_grid == null)
            {
                var data = Resources.Load<TextAsset>("Wardrobe/PortraitIndex");
                if (!data) return null;
                _grid = JsonUtility.FromJson<Grid>(data.text);
            }
            if (_grid?.entries == null) return null;
            foreach (var item in _grid.entries)
            {
                if (item.id != id) continue;
                var page = Resources.Load<Texture2D>("Wardrobe/Portraits");
                if (!page || page.width != _grid.width || page.height != _grid.height) return null;
                var box = item.rect;
                if (box == null || box.Length != 4 || box[0] < 0 || box[1] < 0 ||
                    box[2] <= 0 || box[3] <= 0 || box[0] + box[2] > page.width || box[1] + box[3] > page.height) return null;
                var sprite = Sprite.Create(page, new Rect(box[0], box[1], box[2], box[3]),
                    new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                sprite.name = "Fitted " + item.id;
                Thumbnails[id] = sprite;
                return sprite;
            }
            return null;
        }
    }
}
