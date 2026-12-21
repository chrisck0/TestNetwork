using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class FieldOfView : MonoBehaviour
{
    [SerializeField] private PlayerDetection _detection;
    [SerializeField] private float _viewOuterRadius;
    [Range(0, 360)]
    [SerializeField] private float _viewInnerRadius;
    [SerializeField] private float _viewAngle;
    [SerializeField] private float _detectionDelay;
    [SerializeField] private LayerMask _targetLayerMask;
    [SerializeField] private LayerMask _obstacleLayerMask;
    [SerializeField] private float _meshResolution;
    [SerializeField] private int _edgeResolveIterations;
    [SerializeField] private float _edgeDistanceThreshold;
    [SerializeField] private int _circleVertices;
    [SerializeField] private MeshFilter _viewMeshFilter;
    private WaitForSeconds _waitDetectionDelay;
    private List<Transform> _detectedTargets => _detection.DetectedTargets;
    private List<Transform> _visibleTargets = new();
    private List<Vector3> _viewPoints = new();
    private List<Vector3> _circlePoints = new();
    private List<Vector3> _vertices = new();
    private List<int> _triangles = new();
    private Mesh _viewMesh;

    public float ViewOuterRadius => _viewOuterRadius;
    public float ViewInnerRadius => _viewInnerRadius;
    public float ViewAngle => _viewAngle;
    public LayerMask TargetLayerMask => _targetLayerMask;
    public List<Transform> VisibleTargets => _visibleTargets;

    private void Awake() => CacheComponents();
    private void Start()
    {
        _viewMesh = new Mesh();
        _viewMeshFilter.mesh = _viewMesh;

        StartCoroutine(FindVisibleTargetsRoutine());
    }
    private void LateUpdate() => DrawFieldOfView();

    private IEnumerator FindVisibleTargetsRoutine()
    {
        while(true)
        {
            FindVisibleTargets();
            yield return _waitDetectionDelay;
        }
    }

    private void FindVisibleTargets()
    {
        foreach (Transform target in _visibleTargets)
        {
            if (target.TryGetComponent(out Renderer renderer))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        _visibleTargets.Clear();

        foreach (Transform target in _detectedTargets)
        {
            Vector3 dirToTarget = (target.position - transform.position).normalized;
            float distanceToTarget = Vector3.Distance(transform.position, target.position);

            if (Vector3.Angle(transform.forward, dirToTarget) < _viewAngle / 2)
            {
                if (!Physics.Raycast(transform.position, dirToTarget, distanceToTarget, _obstacleLayerMask))
                {
                    _visibleTargets.Add(target);
                    if (target.TryGetComponent(out Renderer renderer))
                    {
                        renderer.shadowCastingMode = ShadowCastingMode.On;
                    }
                }
            }
            else if (distanceToTarget <= _viewInnerRadius)
            {
                if (!Physics.Raycast(transform.position, dirToTarget, distanceToTarget, _obstacleLayerMask))
                {
                    _visibleTargets.Add(target);
                    if (target.TryGetComponent(out Renderer renderer))
                    {
                        renderer.shadowCastingMode = ShadowCastingMode.On;
                    }
                }
            }
        }
    }

    private void DrawFieldOfView()
    {
        _vertices.Clear();
        _triangles.Clear();

        DrawFieldOfViewSector();
        DrawFieldOfViewCircle();

        _viewMesh.Clear();
        _viewMesh.vertices = _vertices.ToArray();
        _viewMesh.triangles = _triangles.ToArray();
        _viewMesh.RecalculateNormals();
    }

    private void DrawFieldOfViewSector()
    {
        _viewPoints.Clear();

        int stepCount = Mathf.RoundToInt(_viewAngle * _meshResolution);
        float stepAngleSize = _viewAngle / stepCount;
        ViewCastInfo oldViewCast = ViewCast(transform.eulerAngles.y - _viewAngle / 2, _viewOuterRadius);

        for (int i = 0; i < stepCount; i++)
        {
            float angle = transform.eulerAngles.y - _viewAngle / 2 + stepAngleSize * i;
            ViewCastInfo newViewCast = ViewCast(angle, _viewOuterRadius);

            if (i > 0)
            {
                bool edgeDistanceThresholdExceeded = Mathf.Abs(oldViewCast.Distance - newViewCast.Distance) > _edgeDistanceThreshold;
                if (oldViewCast.Hit != newViewCast.Hit || edgeDistanceThresholdExceeded)
                {
                    EdgeInfo edge = FindEdge(oldViewCast, newViewCast, _viewOuterRadius);
                    if (edge.PointA != Vector3.zero)
                        _viewPoints.Add(edge.PointA);
                    if (edge.PointB != Vector3.zero)
                        _viewPoints.Add(edge.PointB);
                }
            }

            _viewPoints.Add(newViewCast.Point);
            oldViewCast = newViewCast;
        }

        int vertexCount = _viewPoints.Count + 1;

        _vertices.Add(Vector3.zero);
        foreach (Vector3 viewPoint in _viewPoints)
        {
            _vertices.Add(transform.InverseTransformPoint(viewPoint));
        }

        for (int i = 0; i < vertexCount - 2; i++)
        {
            _triangles.Add(0);
            _triangles.Add(i + 1);
            _triangles.Add(i + 2);
        }
    }

    private void DrawFieldOfViewCircle()
    {
        int startIndex = _vertices.Count;

        _viewPoints.Clear();

        int stepCount = _circleVertices;
        float stepAngleSize = 360f / stepCount;
        ViewCastInfo oldViewCast = ViewCast(0f, _viewInnerRadius);

        for (int i = 0; i < stepCount; i++)
        {
            float angle = stepAngleSize * i;
            ViewCastInfo newViewCast = ViewCast(angle, _viewInnerRadius);

            if (i > 0)
            {
                bool edgeDistanceThresholdExceeded = Mathf.Abs(oldViewCast.Distance - newViewCast.Distance) > _edgeDistanceThreshold;
                if (oldViewCast.Hit != newViewCast.Hit || edgeDistanceThresholdExceeded)
                {
                    EdgeInfo edge = FindEdge(oldViewCast, newViewCast, _viewInnerRadius);
                    if (edge.PointA != Vector3.zero)
                        _viewPoints.Add(edge.PointA);
                    if (edge.PointB != Vector3.zero)
                        _viewPoints.Add(edge.PointB);
                }
            }

            _viewPoints.Add(newViewCast.Point);
            oldViewCast = newViewCast;
        }

        int vertexCount = _viewPoints.Count + 1;

        _vertices.Add(Vector3.zero);
        foreach (Vector3 viewPoint in _viewPoints)
        {
            _vertices.Add(transform.InverseTransformPoint(viewPoint));
        }

        for (int i = 0; i < vertexCount - 2; i++)
        {
            _triangles.Add(startIndex);
            _triangles.Add(startIndex + i + 1);
            _triangles.Add(startIndex + i + 2);
        }

        _triangles.Add(startIndex);
        _triangles.Add(startIndex + vertexCount - 1);
        _triangles.Add(startIndex + 1);
    }

    private EdgeInfo FindEdge(ViewCastInfo minViewCast, ViewCastInfo maxViewCast, float radius)
    {
        float minAngle = minViewCast.Angle;
        float maxAngle = maxViewCast.Angle;
        Vector3 minPoint = Vector3.zero;
        Vector3 maxPoint = Vector3.zero;

        for (int i = 0; i < _edgeResolveIterations; i++)
        {
            float angle = (minAngle + maxAngle) / 2;
            ViewCastInfo newViewCast = ViewCast(angle, radius);

            bool edgeDistanceThresholdExceeded = Mathf.Abs(minViewCast.Distance - newViewCast.Distance) > _edgeDistanceThreshold;

            if (newViewCast.Hit == minViewCast.Hit && !edgeDistanceThresholdExceeded)
            {
                minAngle = angle;
                minPoint = newViewCast.Point;
            }
            else
            {
                maxAngle = angle;
                maxPoint = newViewCast.Point;
            }
        }

        return new EdgeInfo(minPoint, maxPoint);
    }

    private ViewCastInfo ViewCast(float globalAngle, float radius)
    {
        Vector3 dir = DirFromAngle(globalAngle, true);
        RaycastHit hit;

        if (Physics.Raycast(transform.position, dir, out hit, radius, _obstacleLayerMask))
            return new ViewCastInfo(true, hit.point, hit.distance, globalAngle);
        else
            return new ViewCastInfo(false, transform.position + dir * radius, radius, globalAngle);
    }

    public Vector3 DirFromAngle(float angle, bool isAngleGlobal)
    {
        if (!isAngleGlobal)
            angle += transform.eulerAngles.y;

        return new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));
    }

    private void CacheComponents()
    {
        _waitDetectionDelay = new WaitForSeconds(_detectionDelay);
    }
}
