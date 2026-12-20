using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small sets of extreme points fitted to the original actor meshes in bone space.</summary>
    internal static class ProjectedShadowForms
    {
        internal const int MaxPoints = 1536, MaxGroups = 128, MaxCorners = 96, Held = 255;

        internal sealed class Piece
        {
            internal byte Bone;
            internal string Name;
            internal Vector3[] Points;

            internal Transform Bind(Transform[] joints, Transform[] equipment)
            {
                if (Bone != Held)
                    return Bone < joints.Length && joints[Bone] && joints[Bone].name == Name ? joints[Bone] : null;
                if (equipment != null)
                    foreach (var tool in equipment) if (tool && tool.name == Name) return tool;
                return null;
            }
        }

        internal static Dictionary<string, Piece[]> Read(byte[] source)
        {
            using var data = new MemoryStream(source, false);
            using var reader = new BinaryReader(data, Encoding.UTF8);
            if (reader.ReadUInt32() != 0x31534852) throw new InvalidDataException("Expected RHS1");
            int actors = reader.ReadUInt16();
            if (actors < 1 || actors > 256) throw new InvalidDataException("Shadow model count");
            var bank = new Dictionary<string, Piece[]>(actors);
            string Label() => Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadByte()));
            for (int i = 0; i < actors; i++)
            {
                var name = Label();
                int count = reader.ReadUInt16(), total = 0;
                if (string.IsNullOrEmpty(name) || count < 1 || count > MaxGroups || bank.ContainsKey(name))
                    throw new InvalidDataException("Invalid shadow group for " + name);
                var parts = new Piece[count];
                for (int j = 0; j < count; j++)
                {
                    var group = new Piece { Bone = reader.ReadByte(), Name = Label() };
                    int n = reader.ReadByte();
                    total += n;
                    if (n < 3 || n > MaxCorners || total > MaxPoints || string.IsNullOrEmpty(group.Name))
                        throw new InvalidDataException("Invalid shadow fit for " + name);
                    group.Points = new Vector3[n];
                    for (int k = 0; k < n; k++)
                    {
                        var p = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                        if (!(p.sqrMagnitude < 4096)) throw new InvalidDataException("Nonlocal shadow point");
                        group.Points[k] = p;
                    }
                    parts[j] = group;
                }
                bank.Add(name, parts);
            }
            if (data.Position != data.Length) throw new InvalidDataException("Trailing shadow data");
            return bank;
        }
    }
}
