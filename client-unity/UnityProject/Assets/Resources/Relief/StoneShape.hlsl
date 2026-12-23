#ifndef ROGUEHALLA_STONE_SHAPE_INCLUDED
#define ROGUEHALLA_STONE_SHAPE_INCLUDED

// The lean of quarried and natural stone. The drawn surface and its sun shadow
// must agree, so both passes call this. Offsets are in tiles; feet stay put.
void StoneShape(float family, float2 tile, inout float h, inout float2 shift)
{
    if(family<=3.5) return;
    // One continuous shift at shared edges, including the exposed faces.
    float q=h*(.105*sin(.55*tile.x+.31*tile.y)+.065*sin(.46*tile.x-.79*tile.y));
    if(family>4.5)
    {
        // Sweep only the crowns. Shared points take the same offset,
        // independent of template rotation. Feet remain on the map.
        float rise=smoothstep(.10,1.07,h);
        float2 a=float2(dot(tile,float2(1.71,.61)),dot(tile,float2(-.69,1.37)));
        float2 pulse=sin(a+.46*sin(a.yx*1.62));
        q+=rise*(.133*pulse.x-.078*pulse.y);
        shift.x+=rise*(.081*pulse.y+.042*sin(2.87*a.x));
        // Long, uneven breaks follow the same surface on both sides of a chunk.
        if(family>5.5 && family<7.5)
        {
            float stepEdge=sin(.83*a.x-.55*a.y+.57*pulse.y);
            float crestBreak=.56*pulse.x+.44*stepEdge;
            q+=rise*(.19*crestBreak-.067);
            shift.x+=rise*.062*stepEdge;
        }
    }
    h+=q;
}

#endif
