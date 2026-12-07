using System;
using System.Collections.Generic;
using RealNightTerrors.Core;
using RealNightTerrors.Player;
using RealNightTerrors.Story;
using UnityEngine;

namespace RealNightTerrors.UI
{
    [Serializable]
    public class ObjectiveRouteStage
    {
        public StoryBeatId beatId;
        public Transform[] waypoints;
    }

    /// <summary>
    /// Renders an animated, sidewalk-following dashed LineRenderer from the player's
    /// current position along the ordered waypoint route to the active story objective.
    /// </summary>
    public class ObjectivePathGuide : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private LineRenderer pathLine;

        [Header("Waypoint Routes")]
        [SerializeField] private ObjectiveRouteStage[] routeStages;

        [Header("Path & Dash Settings")]
        [SerializeField] private float pathHeightOffset = 0.12f;
        [SerializeField] private float uvScrollSpeed = 1.6f;
        [SerializeField] private float dashTilingPerMeter = 0.55f;
        [SerializeField] private float waypointSkipDistance = 1.6f;

        private readonly List<Vector3> activePoints = new List<Vector3>(16);
        private Material pathMaterialInstance;
        private float uvOffset;

        private void Awake()
        {
            if (pathLine == null)
            {
                pathLine = GetComponent<LineRenderer>();
            }

            if (pathLine != null && pathLine.sharedMaterial != null)
            {
                pathMaterialInstance = new Material(pathLine.sharedMaterial);
                pathLine.material = pathMaterialInstance;
            }
        }

        private void Start()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null
                    ? GameManager.Instance
                    : FindFirstObjectByType<GameManager>();
            }

            if (followCamera == null)
            {
                followCamera = gameManager != null && gameManager.FollowCamera != null
                    ? gameManager.FollowCamera
                    : FindFirstObjectByType<FollowCamera>();
            }

            if (playerTransform == null)
            {
                if (gameManager != null && gameManager.PlayerController != null)
                {
                    playerTransform = gameManager.PlayerController.transform;
                }
                else
                {
                    GameObject playerObj = GameObject.FindWithTag("Player");
                    if (playerObj != null) playerTransform = playerObj.transform;
                }
            }

            if (pathLine != null)
            {
                pathLine.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (pathMaterialInstance != null)
            {
                Destroy(pathMaterialInstance);
            }
        }

        private void LateUpdate()
        {
            if (pathLine == null)
            {
                return;
            }

            if (!ShouldDisplayGuidance() || playerTransform == null)
            {
                if (pathLine.enabled)
                {
                    pathLine.enabled = false;
                }
                return;
            }

            StoryBeatId? activeBeat = gameManager.GetActiveObjectiveBeat();
            if (!activeBeat.HasValue)
            {
                pathLine.enabled = false;
                return;
            }

            Transform[] waypoints = FindWaypointsForBeat(activeBeat.Value);
            if (waypoints == null || waypoints.Length == 0)
            {
                pathLine.enabled = false;
                return;
            }

            BuildTrimmedPath(playerTransform.position, waypoints);

            if (activePoints.Count < 2)
            {
                pathLine.enabled = false;
                return;
            }

            pathLine.enabled = true;
            pathLine.textureMode = LineTextureMode.Tile;
            pathLine.textureScale = new Vector2(dashTilingPerMeter, 1f);
            pathLine.positionCount = activePoints.Count;
            for (int i = 0; i < activePoints.Count; i++)
            {
                pathLine.SetPosition(i, activePoints[i]);
            }

            AnimateDashes();
        }

        private bool ShouldDisplayGuidance()
        {
            if (gameManager == null)
            {
                return false;
            }

            GameState state = gameManager.CurrentState;
            bool isWalkingPhase = state == GameState.WalkingSuspicion
                || state == GameState.StreetCrossed
                || state == GameState.SafeWalkHome;

            if (!isWalkingPhase)
            {
                return false;
            }

            if (followCamera != null && followCamera.IsInCutsceneAngle)
            {
                return false;
            }

            if (gameManager.PhoneUIController != null && gameManager.PhoneUIController.IsOpen)
            {
                return false;
            }

            if (gameManager.DialogueSystem != null && gameManager.DialogueSystem.IsActive)
            {
                return false;
            }

            return true;
        }

        private Transform[] FindWaypointsForBeat(StoryBeatId beatId)
        {
            if (routeStages == null)
            {
                return null;
            }

            for (int i = 0; i < routeStages.Length; i++)
            {
                if (routeStages[i] != null && routeStages[i].beatId == beatId)
                {
                    return routeStages[i].waypoints;
                }
            }

            return null;
        }

        private void BuildTrimmedPath(Vector3 playerPos, Transform[] rawWaypoints)
        {
            activePoints.Clear();

            var validWaypoints = new List<Vector3>(rawWaypoints.Length);
            for (int i = 0; i < rawWaypoints.Length; i++)
            {
                if (rawWaypoints[i] != null)
                {
                    validWaypoints.Add(ElevatePoint(rawWaypoints[i].position));
                }
            }

            if (validWaypoints.Count == 0)
            {
                return;
            }

            Vector3 startPoint = ElevatePoint(playerPos);
            activePoints.Add(startPoint);

            if (validWaypoints.Count == 1)
            {
                activePoints.Add(validWaypoints[0]);
                return;
            }

            // Find the closest point along the ordered route segments in XZ
            Vector2 pXZ = new Vector2(startPoint.x, startPoint.z);
            int bestSeg = 0;
            float bestT = 0f;
            float bestDistSqr = float.MaxValue;
            Vector3 bestProj = validWaypoints[0];

            for (int i = 0; i < validWaypoints.Count - 1; i++)
            {
                Vector3 a3 = validWaypoints[i];
                Vector3 b3 = validWaypoints[i + 1];
                Vector2 a = new Vector2(a3.x, a3.z);
                Vector2 b = new Vector2(b3.x, b3.z);
                Vector2 ab = b - a;
                float lenSqr = ab.sqrMagnitude;
                float t = lenSqr > 0.0001f ? Mathf.Clamp01(Vector2.Dot(pXZ - a, ab) / lenSqr) : 0f;
                Vector2 proj = a + ab * t;
                float distSqr = (pXZ - proj).sqrMagnitude;

                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestSeg = i;
                    bestT = t;
                    bestProj = Vector3.Lerp(a3, b3, t);
                }
            }

            int nextIndex = bestSeg + 1;

            if (bestSeg == 0 && bestT <= 0.01f)
            {
                if (HorizontalDistance(startPoint, validWaypoints[0]) > waypointSkipDistance)
                {
                    activePoints.Add(validWaypoints[0]);
                }
            }
            else if (HorizontalDistance(startPoint, bestProj) > 0.75f &&
                     HorizontalDistance(bestProj, validWaypoints[nextIndex]) > 0.75f)
            {
                activePoints.Add(bestProj);
            }

            if (nextIndex < validWaypoints.Count - 1 &&
                HorizontalDistance(startPoint, validWaypoints[nextIndex]) < waypointSkipDistance)
            {
                nextIndex++;
            }

            for (int i = nextIndex; i < validWaypoints.Count; i++)
            {
                activePoints.Add(validWaypoints[i]);
            }
        }

        private Vector3 ElevatePoint(Vector3 point)
        {
            return new Vector3(point.x, Mathf.Max(point.y, 0.02f) + pathHeightOffset, point.z);
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private void AnimateDashes()
        {
            if (pathMaterialInstance == null)
            {
                return;
            }

            uvOffset = Mathf.Repeat(uvOffset - uvScrollSpeed * Time.deltaTime, 1f);
            Vector2 offset = new Vector2(uvOffset, 0f);

            if (pathMaterialInstance.HasProperty("_BaseMap"))
            {
                pathMaterialInstance.SetTextureOffset("_BaseMap", offset);
            }

            if (pathMaterialInstance.HasProperty("_MainTex"))
            {
                pathMaterialInstance.SetTextureOffset("_MainTex", offset);
            }
        }

        private void OnDrawGizmos()
        {
            if (routeStages == null)
            {
                return;
            }

            Gizmos.color = new Color(1.0f, 0.85f, 0.20f, 0.85f);
            for (int s = 0; s < routeStages.Length; s++)
            {
                ObjectiveRouteStage stage = routeStages[s];
                if (stage == null || stage.waypoints == null) continue;

                Transform prev = null;
                for (int w = 0; w < stage.waypoints.Length; w++)
                {
                    Transform wp = stage.waypoints[w];
                    if (wp == null) continue;

                    Vector3 pos = wp.position + Vector3.up * 0.2f;
                    Gizmos.DrawSphere(pos, 0.35f);
                    if (prev != null)
                    {
                        Gizmos.DrawLine(prev.position + Vector3.up * 0.2f, pos);
                    }
                    prev = wp;
                }
            }
        }
    }
}
