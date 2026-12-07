using System;
using System.Collections.Generic;
using UnityEngine;

// Sits on the scan pyramid: a child of the ship, tip at the pilot's eye.
// The pyramid's Scale is its size in metres: X = far-end width, Y = far-end height, Z = radar range.
public class PlayershipRadar : MonoBehaviour
{
    [Tooltip("For RAYCASTS ONLY! Not lock decisions")]
    [Header("LOS")]
    [SerializeField] private LayerMask ignoreLayer; // Stuff like the player's ship. We do NOT want to lock onto ourselves.
    [SerializeField] private float lostSightGracePeriod = 1f;
    [Header("Filters")]
    [SerializeField] private float speedFilterMinimum = 20f; // m/s a target must be moving while the filter is on
    [Header("Enemy Scanner")]
    [SerializeField] private float pingInterval = 5f;

    private float maxRange;

    public GameObject lockedTarget { get; private set; }
    public bool isLocked { get; private set; }
    public bool speedFilterOn { get; private set; }

    public event Action<GameObject> targetLocked;
    public event Action<GameObject> targetUnlocked;
    public event Action<bool> filterToggled; // Pass in whether or not the filter was turned ON (TRUE) or OFF (FALSE).
    public event Action lockFailure;
    public event Action<GameObject> enemyPinged;

    private readonly HashSet<Collider> collidersInside = new HashSet<Collider>(); // To store all targets in our radar's scan in a super efficient set.
    private float timeOutOfSight;

    // Setup

    private void Start()
    {
        InputBase.Instance.targetSwitch += ToggleLock;
        InputBase.Instance.speedFilterSwitch += ToggleSpeedFilter;
        InvokeRepeating(nameof(PingClosestEnemy), pingInterval, pingInterval);

        maxRange = transform.lossyScale.z;
    }

    // Helpers

    // Keeps track of what's inside the pyramid.
    private void OnTriggerEnter(Collider other) => collidersInside.Add(other);
    private void OnTriggerExit(Collider other) => collidersInside.Remove(other);

    // True if a ray from the eye reaches the target before anything else, within the pyramid's length.
    private bool RayHitsTarget(Vector3 aimPoint, GameObject target)
    {
        bool hitsTarget = false;
        if (Physics.Raycast(transform.position, aimPoint - transform.position, out RaycastHit hit, maxRange, ~ignoreLayer, QueryTriggerInteraction.Ignore))
        {
            CustomLayer hitLayer = hit.collider.GetComponentInParent<CustomLayer>();
            hitsTarget = hitLayer != null && hitLayer.gameObject == target;
        }

        Debug.DrawLine(transform.position, aimPoint, hitsTarget ? Color.green : Color.red); // DELETE ME LATER
        return hitsTarget;
    }

    // Instant check: 7 rays at the target's middle and halfway towards each of its sides. One clear ray is enough.
    private bool HasLineOfSight(GameObject target)
    {
        Bounds box = target.GetComponentInChildren<Collider>().bounds;
        Vector3 c = box.center, half = box.extents / 2f;
        Vector3[] aimPoints =
        {
            c, // Center
            c + new Vector3(half.x, 0, 0), c - new Vector3(half.x, 0, 0), // towards its right / left
            c + new Vector3(0, half.y, 0), c - new Vector3(0, half.y, 0), // top / bottom
            c + new Vector3(0, 0, half.z), c - new Vector3(0, 0, half.z), // front / back
        };

        foreach (Vector3 aimPoint in aimPoints)
            if (RayHitsTarget(aimPoint, target)) return true;
        return false;
    }

    // For the locked target: stays true until every ray has been blocked for longer than the grace period.
    private bool CanSee(GameObject target)
    {
        timeOutOfSight = HasLineOfSight(target) ? 0f : timeOutOfSight + Time.deltaTime;
        return timeOutOfSight <= lostSightGracePeriod;
    }

    // The yes/no check handed to GameManager.ClosestObject.
    private bool IsLockable(Collider candidate)
    {
        CustomLayer customLayer = candidate.GetComponentInParent<CustomLayer>();
        if (customLayer == null || !customLayer.Is(HES_Layers.RadarSensitive)) return false;

        Rigidbody body = candidate.attachedRigidbody; // no Rigidbody = not moving
        float speed = body != null ? body.linearVelocity.magnitude : 0f;
        if (speedFilterOn && speed < speedFilterMinimum) return false;

        return HasLineOfSight(customLayer.gameObject);
    }

    private void Unlock()
    {
        GameObject previousTarget = lockedTarget;
        lockedTarget = null;
        isLocked = false;
        timeOutOfSight = 0f;
        targetUnlocked?.Invoke(previousTarget);
    }

    // Main Functions

    private void Update()
    {
        // Pretty much just auto unlock if there's no longer anything to lock.
        if (isLocked && (lockedTarget == null || !CanSee(lockedTarget))) Unlock();
    }

    private void ToggleLock()
    {
        if (isLocked) { Unlock(); return; }

        Collider closest = GameManager.ClosestObject(transform.position, collidersInside, IsLockable); // Find the closest collider inside our radar cone that meets our layering and filter requirements.
        if (closest == null) { lockFailure?.Invoke(); return; }

        lockedTarget = closest.GetComponentInParent<CustomLayer>().gameObject;
        isLocked = true;
        targetLocked?.Invoke(lockedTarget);
    }

    private void ToggleSpeedFilter() => speedFilterOn = !speedFilterOn;

    private void PingClosestEnemy()
    {
        // No enemies yet. Later: GameManager.ClosestObject(transform.position, collidersInside, IsEnemy),
        // We will use overlap sphere or something like that cuz this needs to be an actual SEARCH, not a precise locking function.
        // then enemyPinged?.Invoke(...) and the "Warning. Armed vessel nearby" voice line.
    }

    // Disassembly

    private void OnDestroy()
    {
        if (InputBase.Instance == null) return;
        InputBase.Instance.targetSwitch -= ToggleLock;
        InputBase.Instance.speedFilterSwitch -= ToggleSpeedFilter;
    }
}
