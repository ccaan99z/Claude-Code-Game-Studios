using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera)), DisallowMultipleComponent]
public sealed class AirbaseCamera04 : MonoBehaviour
{
    public Terrain valley;
    const float HomeDistance = 632f;
    Vector3 home, pivot, origin;
    Quaternion homeRotation;
    float distance, goal, yaw, groundOffset;
    bool pointerReady;

    void Awake()
    {
        home = transform.position;
        homeRotation = transform.rotation;
        origin = valley.transform.position;
        ReturnHome();
        groundOffset = pivot.y - Ground(pivot);
    }

    void ReturnHome()
    {
        transform.SetPositionAndRotation(home, homeRotation);
        pivot = home + transform.forward * HomeDistance;
        yaw = homeRotation.eulerAngles.y;
        distance = goal = HomeDistance;
        pointerReady = false;
    }

    float Ground(Vector3 p) => valley.SampleHeight(p) + origin.y;

    void OnApplicationFocus(bool focused)
    {
        pointerReady = false;
        goal = distance;
    }

    static float Edge(float coordinate, float size) =>
        coordinate < 14 ? -1 : coordinate >= size - 14 ? 1 : 0;

    void LateUpdate()
    {
        if (!Application.isFocused) return;
        var keys = Keyboard.current;
        if (keys != null && keys.spaceKey.isPressed) { ReturnHome(); return; }
        Vector2 move = Vector2.zero;
        float turn = 0, wheel = 0;
        if (keys != null)
        {
            move.x = keys.dKey.ReadValue() - keys.aKey.ReadValue();
            move.y = keys.wKey.ReadValue() - keys.sKey.ReadValue();
            turn = keys.eKey.ReadValue() - keys.qKey.ReadValue();
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 p = mouse.position.ReadValue();
            if (p.x >= 0 && p.y >= 0 && p.x < Screen.width && p.y < Screen.height)
            {
                wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) >= 10) wheel /= 120;
                pointerReady |= mouse.delta.ReadValue().sqrMagnitude > 0;
                if (pointerReady && move == Vector2.zero)
                    move = new Vector2(Edge(p.x, Screen.width), Edge(p.y, Screen.height));
            }
        }
        Step(move, turn, wheel, Mathf.Min(Time.unscaledDeltaTime, .06f));
    }

    internal void Step(Vector2 move, float turn, float wheel, float dt)
    {
        if (move == Vector2.zero && turn == 0 && wheel == 0 && goal == distance) return;
        goal = Mathf.Clamp(goal * Mathf.Exp(-wheel * .16f), 85, 2300);
        float blend = 1 - Mathf.Exp(-10 * dt);
        distance = Mathf.Lerp(distance, goal, blend);
        if (Mathf.Abs(distance - goal) < .01f) distance = goal;
        yaw = Mathf.Repeat(yaw + turn * 75 * dt, 360);
        float pitch = distance < HomeDistance
            ? Mathf.Lerp(26, 42, Mathf.InverseLerp(85, HomeDistance, distance))
            : Mathf.Lerp(42, 68, Mathf.InverseLerp(HomeDistance, 2300, distance));
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 arm = rotation * Vector3.back * distance;
        move = Vector2.ClampMagnitude(move, 1);
        pivot += Quaternion.Euler(0, yaw, 0) * new Vector3(move.x, 0, move.y)
                 * (distance * .85f * dt);

        // Keep both the look target and the camera inside the terrain.
        Vector3 end = origin + valley.terrainData.size;
        pivot.x = Mathf.Clamp(pivot.x, origin.x + Mathf.Max(0,-arm.x), end.x - Mathf.Max(0,arm.x));
        pivot.z = Mathf.Clamp(pivot.z, origin.z + Mathf.Max(0,-arm.z), end.z - Mathf.Max(0,arm.z));
        pivot.y = Ground(pivot) + groundOffset;
        Vector3 eye = pivot + arm;

        // Raise the eye over intervening ridges while retaining the target.
        int samples = Mathf.CeilToInt(distance / 8);
        for (int i = 1; i <= samples; i++)
        {
            float t = (float)i / samples;
            float floor = Ground(pivot + arm * t) + Mathf.Min(18, distance * t * .22f);
            eye.y = Mathf.Max(eye.y, pivot.y + (floor - pivot.y) / t);
        }
        transform.SetPositionAndRotation(eye, Quaternion.LookRotation(pivot - eye));
    }

#if UNITY_EDITOR
    public void CheckPlay()
    {
        void Check(bool ok) { if (!ok) throw new System.Exception("Camera check failed at " + transform.position); }
        Check(Application.isPlaying && Mathf.Abs(transform.eulerAngles.x - 42) < .01f &&
              Mathf.Abs(GetComponent<Camera>().fieldOfView - 31) < .01f);
        ReturnHome();
        Step(Vector2.up, 0, 0, .05f);
        Check(Vector3.Dot(transform.position - home, homeRotation * Vector3.forward) > 10);
        Step(Vector2.zero, 1, 1, .05f);
        Check(distance < HomeDistance && distance > goal && yaw > 351 && transform.eulerAngles.x < 42);
        for (int i = 0; i < 600; i++)
        {
            Step(Vector2.right, i % 100 < 20 ? 1 : 0, i % 100 == 0 ? -50 : i % 100 == 80 ? 50 : 0, .05f);
            Vector3 p = transform.position;
            Check(Mathf.Abs(p.x) <= 2500.01f && Mathf.Abs(p.z) <= 2500.01f && p.y >= Ground(p) + 17.9f);
            if (i == 75) Check(transform.eulerAngles.x >= 67);
        }
        ReturnHome();
        Check(transform.position == home && transform.rotation == homeRotation);
    }
#endif
}
