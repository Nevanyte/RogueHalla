"""One palette for the whole world. Every region has a sun, a shade, land, stone and wood, and three colours for people's things."""
import numpy as np

SHADOW, BONE, LIGHT = '17171D', 'E9DFC9', 'F2B92E'       # near-black, used up, light and life

AIR = dict(frost=('FBDDBE', '3B568A'), holy=('FFF3D0', 'A39A8C'), plague=('E9DD8C', '4A5A4A'), fire=('FFA45C', '38435A'), sentenced=('CBBCEB', '3A3D58'))
# people's things: bone, dark, accent
THINGS = dict(frost=('E6EAEC', '2A3550', 'C0836A'), holy=('EFE7D8', '8A2B34', '279FA4'), plague=('DCCB9A', '33291F', '6BB797'), fire=('D8CDB6', '1C1A1C', 'FF8C32'),
              sentenced=('E4DACA', '24282F', '751E26'))
SNOW, ICE, LAKE, ROCK_F, RIDGE_F = 'E3F1F8', '7CB9E1', '0A8FB5', '4F6E96', '9DB8CF'
SAND, MARBLE, DUNE, WALL_H, SKY = 'E3BE7B', 'F6F2E7', 'C49A5E', 'DDD3C0', '3E6FA8'
GRASS, CLAY, WATER, WETWOOD, LEAF = '557A45', 'B98E68', '024A50', '6B513F', '7CC2A4'
SLATE, ROCK_E, EMBER, BASALT, LAVA, LEATHER = '566472', '2F4058', '6A4636', '3A4252', 'FF8C32', '8A5A38'
WHEAT, PATH, FIELD, WALL_S, ROOF_S = 'A8945C', '7C7F86', '6E6548', '44454F', '5C6070'


INK = dict(frost='141C30', holy='2B2421', plague='0F201D', fire='1D1413', sentenced='14151F')
SUNWARD = dict(frost=(30, 1.50), holy=(45, .86), plague=(41, .92), fire=(27, 1.22), sentenced=(22, 1.45))      # bearing and reach of the shadow
# paint that answers the light of its region: dusk is so violet that grey and brown would both turn lilac
ANSWER = dict(sentenced=(1.08, 1.05, .84))


def srgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]) if isinstance(h, str) else np.asarray(h, float)


def toward(region, c, k):
    """k > 0: into the sun of the region; k < 0: into its shade. Never white, never black."""
    sun, shade = (srgb(h) for h in AIR[region])
    c = srgb(c)
    if k > 0:
        return c + (np.minimum(1, .72 * sun + .10 + .22 * c) - c) * k
    return c + (.62 * shade * c + .34 * shade - c) * -k


def tones(region, base, deep=.8, high=.6, mid=.34):
    """Four steps from the region's shade to its sun, through one colour."""
    return np.stack([toward(region, base, -deep), toward(region, base, -mid), srgb(base), toward(region, base, high)])
