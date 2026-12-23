"""The one palette of the world. Everything a building is painted with starts from these values.

Shapes are shaded with their region's shade and lit with its sun, never with black or white.
"""
from paint import rgb

GOLD, BLACK, BONE, RED, TURQUOISE, VIOLET = 'F2B92E', '17171D', 'E9DFC9', '9E1B2B', '0E9C9A', '9860D0'

FROST = dict(sun='FBDDBE', shade='3B568A', snow='E3F1F8', ice='7CB9E1', rock='4F6E96', ridge='9DB8CF', bone='E6EAEC', dark='2A3550', accent='C0836A')
HOLY = dict(sun='FFF3D0', shade='A39A8C', sand='E3BE7B', marble='F6F2E7', wall='DDD3C0', sky='3E6FA8', bone='EFE7D8', dark='8A2B34', accent='279FA4')
PLAGUE = dict(sun='E9DD8C', shade='4A5A4A', grass='557A45', clay='B98E68', wood='6B513F', leaf='7CC2A4', bone='DCCB9A', dark='33291F', accent='6BB797')
FIRE = dict(sun='FFA45C', shade='38435A', slate='566472', rock='2F4058', basalt='3A4252', bone='D8CDB6', dark='1C1A1C', accent='FF8C32', wood='8A5A38')
SENTENCED = dict(sun='CBBCEB', shade='3A3D58', wheat='A8945C', path='7C7F86', wall='44454F', slate='5C6070', bone='E4DACA', dark='24282F', accent='751E26')


def _hex(c):
    return ''.join(f'{int(round(min(1, max(0, x)) * 255)):02x}' for x in c)


def blend(a, b, t):
    return _hex(rgb(a)[0] * (1 - t) + rgb(b)[0] * t)


def tones(c, region, dark=.62, light=.55, steps=5):
    """A ramp from a colour sunk in the region's shade to the same colour in its sun."""
    deep = _hex(rgb(blend(c, region['shade'], dark))[0] * .62)
    mid = blend(deep, c, .55)
    pale = _hex(rgb(blend(c, region['sun'], light))[0] * 1.02)
    return ' '.join([deep, mid, c, blend(c, pale, .55), pale][:steps])
