using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A visible creature can leave one short mark under its own root. No world position or actor identity is retained.</summary>
    internal sealed class Afterimage
    {
        readonly SculptureCache _book;
        readonly Transform _ground, _builtIn;
        readonly Material _material;
        readonly string _id;
        readonly bool _boss;
        MaterialPropertyBlock _paint;
        Renderer _surface;
        FieldRig _pieces;
        Transform[] _bones;
        float _strength;
        bool _missing;
        static readonly int Coverage = Shader.PropertyToID("_Coverage");
        static readonly int Floor = Shader.PropertyToID("_Floor");

        Afterimage(string key, bool boss, SculptureCache book, Transform ground, Transform builtIn, Material material)
        {
            _id = (boss ? "Boss_" : "Mob_") + key;
            _boss = boss; _book = book; _ground = ground; _builtIn = builtIn; _material = material;
        }

        public static Afterimage For(string key, FieldRig source, SculptureCache book, Transform ground,
            Transform[] bones, Material material)
        {
            for (int i = 0; i < source.info.nodes.Length; i++)
            {
                string name = source.info.nodes[i];
                bool ordinary = name == "Dissolving brush flecks" || name == "Brush dissolution";
                bool boss = name is "Regional defeat emblem" or "Flame seal" or "Rime seal" or "Avalanche seal" or
                    "Holy seal" or "Solar seal" or "Spore seal" or "Garnet seal";
                if (!ordinary && !boss) continue;
                if (Array.IndexOf(source.info.parents, i) >= 0)
                    throw new InvalidOperationException("A defeat mark must have no child joints");
                return new Afterimage(key, boss, book, ground, bones[i], material);
            }
            return null;
        }

        // Keep brush particles out of living mobs' skins. The shared library survives actor reuse.
        void Open()
        {
            _paint = new MaterialPropertyBlock();
            if (_boss)
            {
                _surface = _book.Ornament(_ground, _id);
                var contrast = _id switch
                {
                    "Boss_Archon" or "Boss_BloodSaint" => new Vector4(.43f, .105f, .17f, 1),
                    "Boss_GlacialWarden" or "Boss_AvalancheTroll" => new Vector4(.064f, .27f, .61f, 1),
                    "Boss_RatOgre" or "Boss_PoxBehemoth" => new Vector4(2.39f, 1.85f, .81f, 1),
                    "Boss_Gaoler" or "Boss_Executioner" => new Vector4(7.9f, 2.1f, 2.83f, 2),
                    _ => new Vector4(1.71f, 1.92f, .9f, 1)
                };
                _paint.SetVector("_Emblem", contrast);
                _surface.transform.localScale = Vector3.one * 1.15f;
                _surface.transform.localPosition = new Vector3(0, .019f, 0);
            }
            else
            {
                _pieces = _book.Detail(_id);
                var root = new GameObject(_id) { layer = _ground.gameObject.layer }.transform;
                root.SetParent(_ground, false);
                _surface = _pieces.Create(root, _material, out _bones);
            }
        }

        public void Hide()
        {
            if (_surface && _surface.gameObject.activeSelf) _surface.gameObject.SetActive(false);
        }

        public void Fade(float opacity)
        {
            if (!_surface || !_surface.gameObject.activeSelf) return;
            _paint.SetFloat(Coverage, opacity * _strength);
            _surface.SetPropertyBlock(_paint);
        }

        public float Place(bool defeat, float age, bool calm, float floor, int order, float opacity)
        {
            // The fitted source has an earlier mark on a dedicated last joint. Never double it.
            _builtIn.localScale = Vector3.zero;
            if (!defeat) { Hide(); return 0; }
            float begin = _boss ? .52f : .105f;
            float end = _boss ? 1.43f : .97f;
            float fade = _boss ? Mathf.InverseLerp(.47f, .94f, age) : Mathf.InverseLerp(.08f, .51f, age);
            if (age < begin || age >= end || (calm && !_boss))
            {
                Hide();
                return calm ? Mathf.SmoothStep(0, 1, fade) : fade;
            }
            if (!_surface && !_missing)
                try { Open(); }
                catch (Exception error)
                {
                    // Reported once. The body still dissolves, without its mark.
                    _missing = true; _surface = null;
                    Debug.LogException(error);
                }
            if (_missing) return fade;
            if (!_surface.gameObject.activeSelf) _surface.gameObject.SetActive(true);
            _surface.sortingOrder = order + (_boss ? -2 : 1);
            _strength = _boss ? Mathf.SmoothStep(0, 1, (age - begin) * 4) *
                Mathf.SmoothStep(0, 1, (end - age) * 2.5f) : 1;
            if (!_boss) _pieces.Sample(_pieces.info.clips[0], age - begin, _bones);
            else CreatureDefeatInk.Paint(_paint, _id, age, calm);
            _paint.SetFloat(Floor, floor);
            Fade(opacity);
            return fade;
        }
    }
}
