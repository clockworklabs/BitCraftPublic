void GetStableHexRotation_float(
    float3 WorldPos,
    float SpriteCountF,
    out float Rotation,
    out float SpriteIndex)
{
    float hexRadius = 1.0;

    // Convert world xz to axial q,r
    float q = (sqrt(3.0) / 3.0 * WorldPos.x - 1.0 / 3.0 * WorldPos.z) / hexRadius;
    float r_axial = (2.0 / 3.0 * WorldPos.z) / hexRadius;

    // Convert to cube coordinates
    float xCube = q;
    float zCube = r_axial;
    float yCube = -xCube - zCube;

    // Round cube coordinates
    float rx = round(xCube);
    float ry = round(yCube);
    float rz = round(zCube);

    float dx = abs(rx - xCube);
    float dy = abs(ry - yCube);
    float dz = abs(rz - zCube);

    if (dx > dy && dx > dz)
    {
        rx = -ry - rz;
    }
    else if (dy > dz)
    {
        ry = -rx - rz;
    }
    else
    {
        rz = -rx - ry;
    }

    float3 gridPos = float3(rx, ry, rz);

    // Random 1: Rotation
    float seed1 = dot(gridPos, float3(12.9898, 78.233, 37.719));
    float rand1 = frac(sin(seed1) * 43758.5453);
    float index = floor(rand1 * 6.0);
    Rotation = index * 60.0;

    // Random 2: Sprite Index
    float seed2 = dot(gridPos, float3(93.9898, 42.723, 19.357));
    float rand2 = frac(sin(seed2) * 15731.231);

    int SpriteCount = max(1, (int)floor(SpriteCountF + 0.5));
    SpriteIndex = floor(rand2 * SpriteCount);
}
