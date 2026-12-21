// The lake vista is registered to world azimuth; both sky and water sample the same western shore.
float3 LakeProjection(float3 direction)
{
    float azimuth=atan2(direction.z,-direction.x);
    float2 uv=float2(.5-azimuth/1.92,.25+asin(clamp(direction.y,-1,1))/.54);
    float sides=1-smoothstep(.374,.50,abs(uv.x-.5));
    float weight=sides*smoothstep(-.15,.04,uv.y)*(1-smoothstep(1.64,2.55,uv.y));
    return float3(clamp(uv,.002,.998),weight);
}