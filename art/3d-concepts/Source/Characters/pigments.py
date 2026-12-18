"""Original hand-authored pigment stops, shown here as paired RGB ramps.

Each row is a material, the five-hero study's original hex values and the final
hex values. The existing geometry interpolates these stops in linear light.
This is applied on export, before ambient occlusion. The same shader can render
both versions. No texture or post-process is required.
"""

# Work in the original constructions' RGB convention, including their gamma.
# Names describe actual surfaces. Keep the extremes of value for magic and faces.
PALETTES = {
  'Eldra': [
    ('Hair at the crown', '741426 b91819 df3215 fa5a18', '672032 ac2323 dc3520 f95a26'),
    ('Vermilion hair', '9b1722 d12619 f94216 ff8222 ffcb58', '8e1f2b c72923 ef4026 ff7b2e ffc765'),
    ('Loose locks', '9f1b20 e33c18 ff691f ff982e', '92232a d93d26 fc652a ffa24c'),
    ('Amber tips', 'fc671b ffbb38 f75d17 e13714 c2251a ee3b12 ff881c', 'fd6b2c ffb449 f95c25 da3321 b8262b eb4020 ff8c38'),
    ('Hair glints', 'ff7a19 ffb438 ff8a1d', 'ff7e33 ffc65a ff8d35'),
    ('Cinder scarf', '921a2a e43319 ff4920 bb191d f84721 831325', '821932 de2931 fc3b28 b31a2b ef3730 761b32'),
    ('Scarf folds', 'bb1918 f85323 fa6b2b fb8b2a db2a16 ff682b', 'af1e2f f8422d ff6a37 ff853d cf2330 ff5734'),
    ('Scarlet cape', '62132d 95132c ce1d26 f14216 ff8a20', '50213a 8f1e37 c42132 ed3724 ff8331'),
    ('Cape lining', '381e36 65142d 871b34 b3192b ec3e21', '2b2236 551f34 821e37 a92134 e33626'),
    ('Cape folds', '481931 741635 92152b ab1129 fa4722', '352138 68203b 8c1d33 a51b2c f04327'),
    ('Lifted silk', '8c1b2e e03019 fa521d fc7720 ffba35', '7c2037 d8292a f74c27 ff722c ffb944'),
    ('Split tunic', '481d2a 77162b b11927 ec3621 f94e19', '392134 702037 a71d32 e4322c f54529'),
    ('Ink silk', '1e1b2e 332946 453954 29223c 16192c', '161d2d 242e42 344453 1d2838 111b28'),
    ('Stays', '16192d 303049 49405a 202239', '111b2b 203246 354657 142536'),
    ('Steel', '25243a 58566c 807084 31354e', '182a39 455d68 7b7881 27394b'),
    ('Sun brass', 'ad5829 ffda80 fff1bd db9039 ffc361', '9b562b f2ce7c fff2ce d49040 edc376'),
  ],
  'Torven': [
    ('Bear fur', '16101b 261e2b 4a3943 342f41 23adf7', '12161f 1d242d 403a40 233746 30bdf6'),
    ('Rime on fur', '141321 342e3d 394b67 4ad4ff', '101927 263541 295878 57e2fb'),
    ('Inner collar', '181523 312937 423647 252030 231c28 514459 457f9e', '131a23 232f3a 313d4b 1a2634 1d232a 474958 42889e'),
    ('Steel', '1a2443 4c5b80 8ea0c4 333852', '112538 395c70 87afbe 2a3e4e'),
    ('Black iron', '10131e 242e3c 4a5361 182136', '0b1520 172e3b 3e5862 132637'),
    ('Iron fingers', '131626 536175 303647 171827', '0e1a27 486774 263c49 101e2b'),
    ('Azure sash', '102453 274fbc 3688f0 123174', '0e294d 1b5d9e 2e99dc 143f6e'),
    ('Quilted wool', '27304b 303c61 526785 313c59 14192f', '1d3345 28465c 486f80 294355 121f32'),
    ('Worn leather', '371e20 854332 b16c45 623024', '34212a 774239 ae7048 5c322f'),
    ('Snow in hair', '5c657f cdced4 f6f0e4 c7d3de 737c97', '4f677b c1d1da f6f2e5 c0d8e1 677f92'),
    ('Bun and wisps', '737995 e2dbd7 fff7e1 c9d9e9 93a5bf', '657e93 d9dfdf fdf8e8 c3deeb 87aabd'),
    ('Silver beard', '7b7785 d1d1d1 f5f4ee c3ccdf aba5a7 fff7e5 fffcf2 d0dff5', '667988 c5d4da f6f5ec b2d0df 97a9b2 f2f8f2 fffcef c2e4f1'),
  ],
  'Varr': [
    ('Mourning cloth', '171324 251b33 232441 423553 151021', '131825 1e2136 202a40 3b3856 101422'),
    ('Hood', '0c0d1d 2c2146 473761 251c35 100e1c', '0b0f1d 242845 413d63 1e2136 100f1f'),
    ('Turned collar', '221934 584771 372d4e', '1d1e35 564c75 323154'),
    ('Ragged hem', '151120 24162d 4b295a', '101621 1d1e32 412e58'),
    ('Cape facing', '35243d 543454 2b1934', '302840 563756 251f35'),
    ('Iron plate', '110f23 2e2946 484567 1a152b', '0e1423 242e45 434d66 161b2c'),
    ('Shadowed plate', '150f2d 362060 6b3c9a 342052', '12162c 2b2854 614386 2e2652'),
    ('Service sash', '402842 7b3b5a 924353 5b2c40', '42253a 833b49 a04442 602c39'),
    ('Amethyst', '291833 74409c d8a8ff fff7ff', '251940 7242b0 cfabff f3faff'),
    ('Tarnished trim', '65492f 97704d d4a968 a67453', '564739 92724e d9b675 996e55'),
  ],
  'Moss': [
    ('Rain poncho', '0c2733 104133 287859 368562 164f46', '0b2834 104237 1e795e 2a8763 15504c'),
    ('Hood', '143638 2d7356 51a470 3b7854 214342', '11343d 24745e 49a783 2c795d 17454a'),
    ('Willow shoulder', '28554b 599f57 98bd60 477944', '24544f 55a368 a4c963 407d51'),
    ('Collar', '102534 263831 496e3f 749759', '112437 203c37 406e49 719e5a'),
    ('Leaf border', '788048 b3cf69 65834e 719849 80b449', '6f8450 bdd376 609059 6e9955 8abf56'),
    ('Mulberry lining', '211424 3f2343 240e32', '171927 39253f 21182e'),
    ('Undercoat', '161326 472340 532744 2a2033', '121925 41263b 512c43 242336'),
    ('Brass repairs', '6d421e c68946 f3d993 a27c38', '64452c bb8846 efd792 997b41'),
    ('Mask', 'bd814b fff4cd ffe7a5 d28349', 'aa7149 fff4d7 f7e5b7 c28655'),
    ('Mushroom gills', '502431 885735 ffce19 e8de13 ffee54', '472332 855137 ffc525 e5df1b fff564'),
  ],
  'Solvi': [
    ('Turquoise silk', '073952 016f83 0da4a3 0c6468', '07384b 037382 0da9a5 096569'),
    ('Ivory silk', 'c5acaf f5deb7 fff6dc fffff5', 'a4b4c0 e9e2cc fff6e2 fffef4'),
    ('Ivory curls', 'c7a590 e9cead fff2d4 fffff7', 'aba5a7 e4d3bf fff3dc fffdf3'),
    ('Hammered gold', 'ac562c f6b744 fff2a8 d68730', 'a65e30 f2ba45 fff0b1 d69633'),
    ('Sun rays', 'ce5728 ffaa15 fff075 fff8ac', 'c75f2e fcb52b f5e575 fff6c4'),
    ('Opal', '073762 0ea8aa 6ef7eb c9fdfd', '0c415d 0baba0 72f4d8 d0fff0'),
  ],
}

def chart(hero):
    """Build a lookup only for this character. Unlisted colors pass through."""
    rows = PALETTES[hero]
    result = {}
    for material, old, new in rows:
        for u, v in zip(old.split(), new.split(), strict=True):
            if len(bytes.fromhex(u)) != 3 or len(bytes.fromhex(v)) != 3 or u in result:
                raise ValueError((hero, material, u, v))
            result[u] = v
    return result


# A few colors occur in both fabric and faces. Keep the original paint here.
HOLD = frozenset({'Amber eyes', 'eyes', 'Portrait', 'Brows', 'Hands',
                  'Veins', 'Wraiths', 'Flame core'})

def swatch(table, part, code):
    return code if part in HOLD else table.get(code, code)
