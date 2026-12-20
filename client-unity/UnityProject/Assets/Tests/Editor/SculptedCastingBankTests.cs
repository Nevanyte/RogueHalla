// Verify torso animation and the committed pose directly in all five hero banks.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using UnityEngine;

public sealed class SculptedCastingBankTests
{
    [Serializable] sealed class Move { public string name; public int n, mark, start; }
    [Serializable] sealed class Bank { public string[] names; public Move[] moves; }

    static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }

    static readonly string[,] Expected = {
        { "Eldra", "Blaze", "c1206ea7f7d82363e1026805c8c068f7073ad99de2b58389236aec0c99c2eb0d", "0bfc936b00a5a6c213c82d7b005b5ab9040f29309d99c75cdeb22954a37f61ef" },
        { "Eldra", "Hook", "9d7693d617f382ce429001bc2d118dd6d4fd02a86696a8b16fd8c35d8e61929e", "8ef1864a71d59cd4004f20fb67176f4eca0baa0433000aed05a22bdf7027100e" },
        { "Eldra", "ShoulderCharge", "6b9221297ec668c481e3447a3194f54ba67e666748c209169fbbc81e36237a89", "4756951930852d9ce3f30092c46afcd8a085ffa9b6fef836c0aa414ef1129b22" },
        { "Eldra", "SpellShield", "fe747f7cf28fa58ba5d7fdf4154ab76f6988dae1d0f3db8d02fb706bf124bc44", "1bfad2f66de64b922871cbafdb5b5dfc15b4840493aaa422201912a48e94ae34" },
        { "Eldra", "Cleanse", "de7f7155351e17e8495553fad4f63cece2f488521a4c1a28b21298dbb1d1e443", "1bfad2f66de64b922871cbafdb5b5dfc15b4840493aaa422201912a48e94ae34" },
        { "Eldra", "BlindRage", "ffd8b1f6c71893f207786b1728280c1342f269dcd74821ae5bbad5439b5a7370", "4ace957bbcc84d74828bf650d2081e246df3f33470abb4bc5acc95f1c39c9ed1" },
        { "Varr", "Trial", "58169f6cbc458ff3643216a3d3d58a11d9b3bd15644cd4f04967ed01c298ffb6", "4d954b796874bcf6c9b0dacbe9419282c0532a597ccf5a7c66436dde72f16acf" },
        { "Varr", "Hook", "fca3c589341c592e5c608b38e14f684081e453b833d45f4e5b3453e3319fb21e", "2ab03d7cc4e9e83a64f0629c08c1cb52422aee0c8187667512f5c8756f29eaad" },
        { "Varr", "ShoulderCharge", "f81d112810c05d55808115d3263e9bb27bc4b2a4a5e62d77f5e1cb525de21c5a", "8ce815dcf06a4b10d46b0b3fade7e34888bf1432fc08e2e728c374d4353f2139" },
        { "Varr", "SpellShield", "253e4180ba0dddaa9a80356622d85fda62cbe4ee87e7306522d856dfc5a9a683", "882fc4127da50f5ca1ca4c72c2d08b0121650319297c22c5dedf25ad7e9b4977" },
        { "Varr", "Cleanse", "b643e5f37a031b9260b5c54a147a8219ff135c18daf908ecf2057388dfa4d73a", "97956a62e9dcf1f5b2d353c9e69b473677175d0687f9f9538027bd0dbb762d62" },
        { "Varr", "BlindRage", "1c2ac68c2bd248884439f18d1834ee6dd4381b145e3c8d2980e5c2666e9fe837", "b89f7d350d6535363b2d5050bdab48b14f96e19f1dda8b01fbabdf7366a9a802" },
        { "Moss", "Swarm", "8fa8983dc921db5284990de328a0d5d0ca328ee3fb24a51c37a0cd322d27d6a6", "6917ba6c1dc3f2fdaac7b1712b0b92ae96b3d6435f037b8d771e0083ba6d8331" },
        { "Moss", "Hook", "fde1f597beedf6a20b50e9e45b92b6e3e67c036053d9f9cef2dc49aef299fd46", "abc448eb541fc769a5d301893ebc69d3f8e5a1cb91f7f4cb7660f42d3cd70dba" },
        { "Moss", "ShoulderCharge", "7ac9a36acd3741e260c7cdafccde561ad4acc59592e1c96b9f549fab7d2335db", "95cb6c9e2dc0546dbc7c9d6f7644a3ef40bc06863b5cb216ccfbaf517e49096a" },
        { "Moss", "SpellShield", "6d68fa5d94de7c0f1bc970bc5ddc67f8cd13ea7717fcbbffe3d299060a76adf0", "825146359918c043eb19463eb6c37b02b388571320d504264b9ebb88594f6540" },
        { "Moss", "Cleanse", "c9bac9bf18063f591c22157d94e1fb59fe6f78cd35e1763a1276a2c4a2a8755d", "1e40198629317468bb71c86daa883eb805e46d91be9876ff97958dbae4c73438" },
        { "Moss", "BlindRage", "f98f7ed4bab11481494328b948de1095f9f2c4f7189c7f1acfdc3327f6f43f60", "0d6fd7482a3fc361dae615cd84ced0699d1d8eb9a0f709874c53ba8a5388dba5" },
        { "Torven", "Freeze", "fb08510014bdfb719d88726470cd04ff233c7e72ca3e27fb8db717ae26c0c974", "5709d9030b17dba27edd1e13c8266cd1d4d6e7da518ba96cb151d6c2a64684ba" },
        { "Torven", "IceWall", "876d1a91448961c86df1650419b9cde4c8e92f5958eff4749a92a5110ee47e1f", "4949595d99a5cba42debeba6cc32ab7142e9e90c8d4b610d9d526dd7b02c8b25" },
        { "Torven", "Hook", "9de13f738fc7a17ab1368184fca67ec82aed921ff245a2a7bb8fd85a362ff418", "3329bb9b7ab6ba6411cb1f15b22f98de1a73087d1d831d1d5ebae4370296ea07" },
        { "Torven", "ShoulderCharge", "64085107825276862d1fb20f05645cf7e91499a8ee06eb89f376de7a1a5430d3", "570af552c690be26829801214fe6960d96f9c8800561f5497732585d885b81a1" },
        { "Torven", "SpellShield", "cc702368400dc97c89bb65dac11fea0e59d26f9407923f2987e531a6254438a3", "572402d40350c820d5271b26250cdfa9795fa6ac602e8cb3f72270a424c98280" },
        { "Torven", "Cleanse", "a8482d3d558b3401e37df3f537e0c1c737082b8a217ec759ffb338a372e07712", "572402d40350c820d5271b26250cdfa9795fa6ac602e8cb3f72270a424c98280" },
        { "Torven", "BlindRage", "b405a86a46013c04f0091d8a2d802ad058fd27388d693be16caa440cb8e43e65", "b2ed606491a8fe2731b9001b1bbad4fa14bd9f29b1f2d3148589b9cea9e68a43" },
        { "Solvi", "LastStand", "25dcbd5c04432fd1852ed052ed2da5b5a1bc2a04c51aace5c7249d52ce78c3e6", "0c8ec9615ce9278cb45b03efd1caa0cf3917ffd05cb9344aff25ba3e5c8ce78c" },
        { "Solvi", "Hook", "d7e995eed36444b61d33bbd5c0a44cb7c75ca326b40196941cb31b20b1fb43bf", "4dcb8c62fd22bc3b7ec5415bd0c4b1728216eac05aec150fac3af9e3341eecd5" },
        { "Solvi", "ShoulderCharge", "06b82852660a8a6931b3473f480c301b0f5f783f330a6692d5fc732652063065", "1e8e5e4c174e22af94f30af75bbaf6bc53704759d706740a3b7cdc90128b2305" },
        { "Solvi", "SpellShield", "0133c5bab976b7d786daedaef5adc3e9084831f50dc82af04a34e8fe5ed5ad9d", "d0cca96259332a63ebd3c0dadd1af6b1ccfd67258bf9a838763ab3b6d231545f" },
        { "Solvi", "Cleanse", "76f0096c7bf156ad5ec2eb6cbb8df8710324f343cadad54e4b605447069bb3b8", "651c1fe7a010d7fed3c0cdcb47fa3dea25dfce504debfd21bca608b3166626e3" },
        { "Solvi", "BlindRage", "6b133bc4a13e6b39be4f487e42bed7b16a71bfc81027c4c825d473b34f0aea57", "dc17df8033d6e9d8b5a9c2c88a052406a001ec27a98f6ceac60747c871747d4d" },
    };

    [Test]
    public void CastTorsoTracksAndCommittedPosesMatchStudy()
    {
        for (int row = 0; row < Expected.GetLength(0); row++)
        {
            string hero = Expected[row, 0], clip = Expected[row, 1];
            var asset = Resources.Load<TextAsset>("Sculpture/" + hero);
            Assert.That(asset, Is.Not.Null, hero);
            byte[] bytes = asset.bytes;
            Assert.That(Encoding.ASCII.GetString(bytes, 0, 4), Is.EqualTo("CH01"));
            int header = BitConverter.ToInt32(bytes, 4);
            var bank = JsonUtility.FromJson<Bank>(Encoding.UTF8.GetString(bytes, 8, header));
            int data = bytes.Length;
            foreach (var move in bank.moves) data -= 28 * bank.names.Length * (move.n + 1);
            Move selected = null;
            foreach (var move in bank.moves) if (move.name == clip) selected = move;
            Assert.That(selected, Is.Not.Null, hero + "/" + clip);
            int count = bank.names.Length, frames = selected.n + 1;
            int chest = Array.IndexOf(bank.names, "Chest"), neck = Array.IndexOf(bank.names, "Neck");
            Assert.That(chest, Is.GreaterThanOrEqualTo(0));
            Assert.That(neck, Is.GreaterThanOrEqualTo(0));
            int position = data + selected.start, rotation = position + 12 * count * frames;
            using (var track = new MemoryStream())
            using (var mark = new MemoryStream())
            {
                for (int f = 0; f < frames; f++)
                {
                    track.Write(bytes, rotation + 16 * (f * count + chest), 16);
                    track.Write(bytes, rotation + 16 * (f * count + neck), 16);
                }
                mark.Write(bytes, position + 12 * selected.mark * count, 12 * count);
                mark.Write(bytes, rotation + 16 * selected.mark * count, 16 * count);
                Assert.That(Hash(track.ToArray()), Is.EqualTo(Expected[row, 2]), hero + "/" + clip);
                Assert.That(Hash(mark.ToArray()), Is.EqualTo(Expected[row, 3]), hero + "/" + clip);
            }
        }
    }
}
