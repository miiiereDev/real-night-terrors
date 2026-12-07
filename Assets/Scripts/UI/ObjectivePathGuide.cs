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

        [Header("Waypoint Routes (Ordered Per Objective)")]
        [Tooltip("Ordered sidewalk and crosswalk points for each story stage. Tweak positions under RNT_Guidance/PathWaypoints.")]
        [SerializeField] private ObjectiveRouteStage[] routeStages;

        [Header("Path & Dash Settings (Safe to Tweak)")]
        [Tooltip("Height above the sidewalk/road surface to prevent flickering (0.09 works cleanly on sidewalks and crosswalks).")]
        [SerializeField] private float pathHeightOffset = 0.09f;
        [Tooltip("How fast the dashes scroll forward toward the active objective.")]
        [SerializeField] private float uvScrollSpeed = 1.6f;
        [Tooltip("How many dashes appear per meter along the sidewalk path.")]
        [SerializeField] private float dashTilingPerMeter = 0.55f;
        [Tooltip("Distance at which an upcoming corner waypoint is smoothly trimmed ahead of the player.")]
        [SerializeField] private float waypointSkipDistance = 1.6f;
        [Tooltip("Maximum distance between ground-height sample points so the line hugs raised curbs smoothly.")]
        [SerializeField] private float maxSegmentSubdivisionLength = 2.5f;

        private readonly List<Vector3> rawPoints = new List<Vector3>(16);
        private readonly List<Vector3> activePoints = new List<Vector3>(48);
        private Material pathMaterialInstance;
        private float uvOffset;

        private void Awake()
        {
            // Ensure +Z faces straight UP (+Y) so LineAlignment.TransformZ faces the cameras above
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (pathLine == null)
            {
                pathLine = GetComponent<LineRenderer>();
            }

            if (pathLine != null && pathLine.sharedMaterial != null)
            {
                pathMaterialInstance = new Material(pathLine.sharedMaterial);
                if (pathMaterialInstance.HasProperty("_Cull"))
                {
                    pathMaterialInstance.SetFloat("_Cull", 0f);
                }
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
            rawPoints.Clear();
            activePoints.Clear();

            var validWaypoints = new List<Vector3>(rawWaypoints.Length);
            for (int i = 0; i < rawWaypoints.Length; i++)
            {
                if (rawWaypoints[i] != null)
                {
                    validWaypoints.Add(rawWaypoints[i].position);
                }
            }

            if (validWaypoints.Count == 0)
            {
                return;
            }

            rawPoints.Add(playerPos);

            if (validWaypoints.Count == 1)
            {
                rawPoints.Add(validWaypoints[0]);
                SubdivideAndConformToGround(rawPoints, activePoints);
                return;
            }

            // Find the closest point along the ordered route segments in XZ
            Vector2 pXZ = new Vector2(playerPos.x, playerPos.z);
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
                if (HorizontalDistance(playerPos, validWaypoints[0]) > waypointSkipDistance)
                {
                    rawPoints.Add(validWaypoints[0]);
                }
            }
            else if (HorizontalDistance(playerPos, bestProj) > 0.75f &&
                     HorizontalDistance(bestProj, validWaypoints[nextIndex]) > 0.75f)
            {
                rawPoints.Add(bestProj);
            }

            if (nextIndex < validWaypoints.Count - 1 &&
                HorizontalDistance(playerPos, validWaypoints[nextIndex]) < waypointSkipDistance)
            {
                nextIndex++;
            }

            for (int i = nextIndex; i < validWaypoints.Count; i++)
            {
                rawPoints.Add(validWaypoints[i]);
            }

            SubdivideAndConformToGround(rawPoints, activePoints);
        }

        private void SubdivideAndConformToGround(List<Vector3> source, List<Vector3> dest)
        {
            if (source.Count == 0)
            {
                return;
            }

            float stepLen = Mathf.Max(0.5f, maxSegmentSubdivisionLength);
            dest.Add(ConformPoint(source[0]));

            for (int i = 0; i < source.Count - 1; i++)
            {
                Vector3 a = source[i];
                Vector3 b = source[i + 1];
                float dist = HorizontalDistance(a, b);
                int subdivisions = Mathf.Max(1, Mathf.CeilToInt(dist / stepLen));

                for (int s = 1; s <= subdivisions; s++)
                {
                    float t = (float)s / subdivisions;
                    Vector3 sample = Vector3.Lerp(a, b, t);
                    dest.Add(ConformPoint(sample));
                }
            }
        }

        private Vector3 ConformPoint(Vector3 point)
        {
            float groundY = SampleWalkableGroundY(point);
            return new Vector3(point.x, groundY + pathHeightOffset, point.z);
        }

        private static float SampleWalkableGroundY(Vector3 worldPos)
        {
            Vector3 origin = new Vector3(worldPos.x, 3.0f, worldPos.z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 6.0f, ~0, QueryTriggerInteraction.Ignore);

            float bestY = float.MinValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (col.CompareTag("Player") || col.CompareTag("Stalker") || col.CompareTag("NPC")) continue;
                if (hits[i].point.y > 1.2f) continue;

                if (hits[i].point.y > bestY)
                {
                    bestY = hits[i].point.y;
                }
            }

            return bestY > float.MinValue ? bestY : Mathf.Max(worldPos.y, 0.02f);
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
