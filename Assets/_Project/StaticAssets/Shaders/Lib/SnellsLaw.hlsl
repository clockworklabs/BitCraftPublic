#ifndef SNELLS_LAW_INCLUDED
#define SNELLS_LAW_INCLUDED

void SnellsLaw_float(float3 IncidentRay, float3 Normal, float r, out float3 RefractedRay) {
    //t = hi + (h-n.i - sqrt[ 1 – h^2(1-(-n.i)^2) ] )n
    //r = n1/n2 (n2 = 1.33 for water)
    float3 i = normalize(IncidentRay);
    float3 n = normalize(Normal);
    float cosTheta = -dot(n, i);
    float cosThetaSquared = cosTheta * cosTheta;
    float rSquared = r * r;
    RefractedRay = r * i + (r * cosTheta - sqrt(1 - rSquared*(1 - cosThetaSquared))) * n;
}

#endif