// Match the water, land and canopy fade at every crossing.

half StoryVeil(float3 offset, half haze)
{
    float range=length(offset.xz);
    half veil=smoothstep(13,32,range);
    veil*=1-smoothstep(5,15,offset.y);
    return max(haze,veil*.72h);
}
