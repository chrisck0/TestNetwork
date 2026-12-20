using UnityEngine;

public struct ViewCastInfo
{
    public bool Hit;
    public Vector3 Point;
    public float Distance;
    public float Angle;

    public ViewCastInfo(bool hit, Vector3 point, float distance, float angle)
    {
        Hit = hit;
        Point = point;
        Distance = distance;
        Angle = angle;
    }
}
