using System;
using System.Collections.Generic;
using Roguehalla.Net;
using UnityEngine;
using Recipe = Roguehalla.Client.WardrobeCatalog.Recipe;

namespace Roguehalla.Client
{
    /// <summary>Only publishes the current owner's equipped artwork. No cached account state on scene objects.</summary>
    internal sealed class WardrobeObserver
    {
        AccountHubSnapshot _source;
        string _name;
        WardrobeLook _look;

        internal WardrobeLook Read(AccountHubSnapshot source, string name)
        {
            if (ReferenceEquals(_source, source) && name == _name) return _look;
            _source = null;
            _name = null;
            _look = null;
            if (source == null || string.IsNullOrWhiteSpace(name) || source.State != AccountHubState.Owned ||
                source.FullProfile == null || source.Profile == null) return null;
            try
            {
                string owner = AccountEndpoint.NormalizeName(name);
                if (AccountEndpoint.NormalizeName(source.SelectedName) != owner ||
                    AccountEndpoint.NormalizeName(source.Profile.Name) != owner ||
                    AccountEndpoint.NormalizeName(source.FullProfile.Name) != owner) return null;
            }
            catch (ArgumentException) { return null; }
            _source = source;
            _name = name;
            return _look = WardrobeLook.Fit(source.FullProfile.Cosmetics);
        }
    }

    internal sealed class WardrobeLook
    {
        static readonly string[] House = { "gold-fire", "gold-sentenced", "gold-plague", "gold-frost", "gold-holy" };
        static readonly string[] Tool = { "gold-sword", "gold-bow", "gold-wand", "gold-shield", "gold-axe" };
        static readonly int Dye = Shader.PropertyToID("_Dye");
        static readonly int Blend = Shader.PropertyToID("_DyeBlend");
        static readonly int Edge = Shader.PropertyToID("_Line");
        static readonly int Dark = Shader.PropertyToID("_GoldLow");
        static readonly int Mid = Shader.PropertyToID("_GoldMid");
        static readonly int Light = Shader.PropertyToID("_GoldBright");
        readonly Recipe[] _house = new Recipe[House.Length], _tool = new Recipe[Tool.Length];
        Recipe _cloth, _line;
        public string Trail { get; private set; }
        public string Title { get; private set; }
        public Color Lettering { get; private set; }
        WardrobeLook() { }

        internal static WardrobeLook Fit(AccountFullCosmetics parts)
        {
            if (parts == null || parts.Equipped.Count == 0) return null;
            var owned = new HashSet<string>(parts.Owned, StringComparer.Ordinal);
            WardrobeLook look = null;
            foreach (var pair in parts.Equipped)
            {
                if (!owned.Contains(pair.Value)) continue;
                var receipt = WardrobeCatalog.ById(pair.Value);
                if (receipt == null || receipt.slot != pair.Key) continue;
                look ??= new WardrobeLook();
                switch (pair.Key)
                {
                    case "skin": look._cloth = receipt; break;
                    case "outline": look._line = receipt; break;
                    case "trail": look.Trail = receipt.id; break;
                    case "title":
                        look.Title = receipt.text;
                        var ink = receipt.colorLinear;
                        look.Lettering = new Color(ink.x, ink.y, ink.z, 1).gamma;
                        break;
                    default:
                        int i = Array.IndexOf(House, pair.Key);
                        if (i >= 0) look._house[i] = receipt;
                        i = Array.IndexOf(Tool, pair.Key);
                        if (i >= 0) look._tool[i] = receipt;
                        break;
                }
            }
            return look;
        }

        internal static void Paint(MaterialPropertyBlock brush, WardrobeLook look, int role, WeaponId? weapon)
        {
            int tool = (int)(weapon ?? WeaponId.Fists);
            var a = (uint)role < House.Length ? look?._house[role] : null;
            var b = (uint)tool < Tool.Length ? look?._tool[tool] : null;
            var leaf = a ?? b;
            var cloth = look?._cloth;
            var edge = look?._line;
            Vector4 border = edge?.colorLinear ?? Vector3.zero;
            border.w = edge?.widthScale ?? 0;
            brush.SetVector(Edge, border);
            brush.SetVector(Dye, cloth?.colorLinear ?? Vector3.zero);
            brush.SetVector(Blend, new Vector4(cloth?.primaryBlend ?? 0, cloth?.secondaryBlend ?? 0,
                a?.blend ?? 0, b?.blend ?? 0));
            brush.SetVector(Dark, leaf?.shadowLinear ?? Vector3.zero);
            brush.SetVector(Mid, leaf?.midLinear ?? Vector3.zero);
            brush.SetVector(Light, leaf?.glintLinear ?? Vector3.zero);
        }
    }
}
