using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float rotationSpeed = 8f;
    public float arrivalDistance = 1f;
    public float signLookDuration = 3f;
    [SerializeField, Min(0.1f)] private float acceleration = 1.8f;
    [SerializeField, Range(0f, 0.75f)] private float cornerRadius = 0.45f;
    [SerializeField, Min(0.1f)] private float turnLookAhead = 0.65f;
    [SerializeField, Min(0.1f)] private float turnResponsiveness = 5f;

    private List<Transform> signsToVisit = new List<Transform>();
    private int currentSignIndex = 0;
    private bool[,] mazeGrid;
    private int gridWidth;
    private int gridHeight;
    private List<Vector2Int> currentPath = new List<Vector2Int>();
    private int currentPathTargetSignIndex = -1;
    private bool isWaitingAtSign = false;
    private float signLookTimer = 0f;
    private Transform currentSignLookTarget;
    private readonly List<Vector3> walkingPath = new List<Vector3>();
    private int walkingPoint;
    private float walkingSpeed;

    private readonly Vector2Int[] directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1)
    };

    public void SetMaze(bool[,] grid, int width, int height)
    {
        mazeGrid = grid;
        gridWidth = width;
        gridHeight = height;
    }

    public void SetSigns(List<Transform> signs)
    {
        signsToVisit = signs ?? new List<Transform>();
        currentSignIndex = 0;
        currentPath.Clear();
        currentPathTargetSignIndex = -1;
        walkingPath.Clear();
        walkingSpeed = 0f;
        isWaitingAtSign = false;
    }

    void Update()
    {
        if (signsToVisit.Count == 0 || currentSignIndex >= signsToVisit.Count)
            return;

        Transform targetSign = signsToVisit[currentSignIndex];
        if (targetSign == null)
        {
            AdvanceToNextSign();
            return;
        }

        if (isWaitingAtSign)
        {
            UpdateSignLook();
            return;
        }

        if (currentPathTargetSignIndex != currentSignIndex)
        {
            Vector2Int startCell = WorldToGrid(transform.position);
            Vector2Int targetCell = WorldToGrid(targetSign.position);
            currentPath = FindPath(startCell, targetCell);
            currentPathTargetSignIndex = currentSignIndex;
            if (currentPath.Count == 0)
            {
                AdvanceToNextSign();
                return;
            }
            BuildWalkingPath();
        }

        if (walkingPoint >= walkingPath.Count)
        {
            BeginSignLook(targetSign);
            return;
        }

        WalkPath();
    }

    private void BuildWalkingPath()
    {
        walkingPath.Clear();
        walkingPoint = 0;
        // Stop one cell before the totem, as the original path follower did.
        int end = Mathf.Max(0, currentPath.Count - 2);
        for (int i = 1; i < end; i++)
        {
            Vector3 previous = GridToWorld(currentPath[i - 1]);
            Vector3 corner = GridToWorld(currentPath[i]);
            Vector3 next = GridToWorld(currentPath[i + 1]);
            Vector3 incoming = (corner - previous).normalized;
            Vector3 outgoing = (next - corner).normalized;
            if (Vector3.Dot(incoming, outgoing) > 0.99f || cornerRadius <= 0f)
            {
                walkingPath.Add(corner);
                continue;
            }

            // A small quadratic arc stays close to the open cell center.
            Vector3 entry = corner - incoming * cornerRadius;
            Vector3 exit = corner + outgoing * cornerRadius;
            walkingPath.Add(entry);
            const int samples = 6;
            for (int sample = 1; sample <= samples; sample++)
            {
                float t = sample / (float)samples;
                walkingPath.Add(Vector3.Lerp(Vector3.Lerp(entry, corner, t),
                    Vector3.Lerp(corner, exit, t), t));
            }
        }
        walkingPath.Add(GridToWorld(currentPath[end]));
    }

    private void WalkPath()
    {
        float remaining = Vector3.Distance(transform.position, walkingPath[walkingPoint]);
        for (int i = walkingPoint + 1; i < walkingPath.Count; i++)
            remaining += Vector3.Distance(walkingPath[i - 1], walkingPath[i]);

        float desiredSpeed = Mathf.Min(Mathf.Max(0f, moveSpeed),
            Mathf.Sqrt(2f * acceleration * remaining));
        walkingSpeed = Mathf.MoveTowards(walkingSpeed, desiredSpeed, acceleration * Time.deltaTime);

        Vector3 lookPoint = PointAhead(turnLookAhead);
        RotateToward(lookPoint - transform.position);

        float travel = walkingSpeed * Time.deltaTime;
        while (walkingPoint < walkingPath.Count)
        {
            Vector3 point = walkingPath[walkingPoint];
            float distance = Vector3.Distance(transform.position, point);
            if (distance > travel)
            {
                transform.position = Vector3.MoveTowards(transform.position, point, travel);
                break;
            }
            transform.position = point;
            travel -= distance;
            walkingPoint++;
        }
        if (walkingPoint >= walkingPath.Count)
            walkingSpeed = 0f;
    }

    private Vector3 PointAhead(float distance)
    {
        Vector3 from = transform.position;
        for (int i = walkingPoint; i < walkingPath.Count; i++)
        {
            Vector3 to = walkingPath[i];
            float length = Vector3.Distance(from, to);
            if (length > distance)
                return Vector3.Lerp(from, to, distance / length);
            distance -= length;
            from = to;
        }
        return from;
    }

    private void RotateToward(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            return;
        Quaternion target = Quaternion.LookRotation(direction);
        Quaternion eased = Quaternion.Slerp(transform.rotation, target,
            1f - Mathf.Exp(-turnResponsiveness * Time.deltaTime));
        transform.rotation = Quaternion.RotateTowards(transform.rotation, eased, rotationSpeed * Time.deltaTime);
    }

    private void BeginSignLook(Transform targetSign)
    {
        isWaitingAtSign = true;
        signLookTimer = signLookDuration;
        currentSignLookTarget = targetSign != null ? targetSign.Find("Text") : null;
        if (currentSignLookTarget == null)
            currentSignLookTarget = targetSign;
        currentPath.Clear();
    }

    private void UpdateSignLook()
    {
        signLookTimer -= Time.deltaTime;

        if (currentSignLookTarget != null)
        {
            Vector3 lookDirection = currentSignLookTarget.position - transform.position;
            lookDirection.y = 0f;

            if (lookDirection.sqrMagnitude > 0.0001f)
            {
                RotateToward(lookDirection);
            }
        }

        if (signLookTimer > 0f)
            return;

        isWaitingAtSign = false;
        AdvanceToNextSign();
    }


    private void AdvanceToNextSign()
    {
        if (signsToVisit.Count == 0)
        {
            currentSignIndex = 0;
            currentPath.Clear();
            return;
        }

        currentSignIndex = (currentSignIndex + 1) % signsToVisit.Count;
        currentPath.Clear();
        currentPathTargetSignIndex = -1;
    }

    private List<Vector2Int> FindPath(Vector2Int start, Vector2Int target)
    {
        if (mazeGrid == null || mazeGrid.GetLength(0) != gridWidth || mazeGrid.GetLength(1) != gridHeight)
            return new List<Vector2Int>();

        if (!IsWalkable(start) || !IsWalkable(target))
            return new List<Vector2Int>();

        if (start == target)
            return new List<Vector2Int> { start };

        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> parents = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        frontier.Enqueue(start);
        visited.Add(start);

        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!IsWalkable(next) || visited.Contains(next))
                    continue;

                visited.Add(next);
                parents[next] = current;

                if (next == target)
                {
                    return ReconstructPath(parents, target);
                }

                frontier.Enqueue(next);
            }
        }

        return new List<Vector2Int>();
    }

    private List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> parents, Vector2Int target)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int current = target;

        while (parents.ContainsKey(current))
        {
            path.Add(current);
            current = parents[current];
        }

        path.Add(current);
        path.Reverse();
        return path;
    }

    private bool IsWalkable(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < gridWidth && cell.y >= 0 && cell.y < gridHeight && mazeGrid[cell.x, cell.y];
    }

    private Vector2Int WorldToGrid(Vector3 worldPosition)
    {
        return new Vector2Int(Mathf.RoundToInt(worldPosition.x / 2f), Mathf.RoundToInt(worldPosition.z / 2f));
    }

    private Vector3 GridToWorld(Vector2Int gridCell)
    {
        return new Vector3(gridCell.x * 2f, 1f, gridCell.y * 2f);
    }
}
